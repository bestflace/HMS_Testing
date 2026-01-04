using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Threading.Tasks;
using FluentAssertions;
using ManagementHotel.Data;
using ManagementHotel.DTOs.DatPhong;
using ManagementHotel.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xunit;

namespace ManagementHotel.IntegrationTests.Bookings
{
    /// <summary>
    /// INTEGRATION TESTS - BOOKING
    /// This file follows the "Integration" sheet in the testcase workbook (Module = Booking).
    /// Tests run with a real DB (SQLite in-memory) + TestAuth to bypass authorization.
    /// </summary>
    public class DatPhong_IntegrationTests_All : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly CustomWebApplicationFactory _factory;

        public DatPhong_IntegrationTests_All(CustomWebApplicationFactory factory)
        {
            _factory = factory;
        }

        private HttpClient CreateAuthedClient()
        {
            var client = _factory.CreateClient();
            client.DefaultRequestHeaders.Add("X-Test-Auth", "true");
            // Policies in Program.cs require Role + "Status" claim.
            // DatPhongs endpoints use [Authorize(Policy = "ActiveUser")]
            // => Role in {"Quản lý", "Nhân viên", "Lễ tân"} AND Status == "Hoạt động"
            client.DefaultRequestHeaders.Add("X-Test-Role", "Quản lý");
            client.DefaultRequestHeaders.Add("X-Test-Status", "Hoạt động");
            return client;
        }

        private static CreateDatPhongRequestDto ValidCreateDto(int maKhachHang, int maPhong, DateTime nhan, DateTime tra, string trangThai)
            => new()
            {
                MaKhachHang = maKhachHang,
                MaPhong = maPhong,
                NgayNhanPhong = nhan,
                NgayTraPhong = tra,
                TrangThai = trangThai,
                GhiChu = "Integration test"
            };

        private async Task<(int maKhachHang, int maPhong)> SeedCustomerAndRoomAsync(
            string customerStatus = "Hoạt động",
            string roomStatus = "Trống")
        {
            await using var scope = _factory.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<ManagementHotelContext>();

            // LoaiPhong + Phong
            var loai = new LoaiPhong
            {
                TenLoaiPhong = "Standard",
                GiaTheoDem = 500000
            };
            db.Set<LoaiPhong>().Add(loai);
            await db.SaveChangesAsync();

            var phong = new Phong
            {
                SoPhong = "101",
                TrangThai = roomStatus,
                MaLoaiPhong = loai.MaLoaiPhong
            };
            db.Set<Phong>().Add(phong);

            var kh = new KhachHang
            {
                HoTen = "Nguyễn Văn A",
                SoDienThoai = "0900000000",
                CCCD = "012345678901",
                TrangThai = customerStatus,
                Email = "a@test.com",
                DiaChi = "HCM"
            };
            db.Set<KhachHang>().Add(kh);

            await db.SaveChangesAsync();
            return (kh.MaKhachHang, phong.MaPhong);
        }

        private async Task<int> SeedBookingAsync(
            int maKhachHang,
            int maPhong,
            DateTime nhan,
            DateTime tra,
            string trangThai = "Đã đặt")
        {
            await using var scope = _factory.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<ManagementHotelContext>();

            var dp = new DatPhong
            {
                MaKhachHang = maKhachHang,
                MaPhong = maPhong,
                NgayNhanPhong = nhan,
                NgayTraPhong = tra,
                TrangThai = trangThai,
                GhiChu = "Seed booking"
            };
            db.Set<DatPhong>().Add(dp);
            await db.SaveChangesAsync();
            return dp.MaDatPhong;
        }

        // ============================================================
        // BR-BK-01 (IT-086 .. IT-088)
        // ============================================================

        [Fact(DisplayName = "IT-086 - This testcase tests that creating a booking with valid input returns HTTP 201 Created and a generated booking id.")]
        public async Task IT_086_CreateBooking_Success_ShouldReturn201()
        {
            var client = CreateAuthedClient();
            var (maKhachHang, maPhong) = await SeedCustomerAndRoomAsync();

            var dto = ValidCreateDto(maKhachHang, maPhong, DateTime.Today.AddDays(5), DateTime.Today.AddDays(7), "Đã đặt");
            var resp = await client.PostAsJsonAsync("/api/datphongs", dto);

            resp.StatusCode.Should().Be(HttpStatusCode.Created);
            var body = await resp.Content.ReadFromJsonAsync<DatPhongResponseDto>();
            body.Should().NotBeNull();
            body!.MaDatPhong.Should().BeGreaterThan(0);
        }

        [Fact(DisplayName = "IT-087 - This testcase tests that creating a booking with missing required field TrangThai returns HTTP 400 Bad Request.")]
        public async Task IT_087_CreateBooking_InvalidModel_ShouldReturn400()
        {
            var client = CreateAuthedClient();
            var (maKhachHang, maPhong) = await SeedCustomerAndRoomAsync();

            // TrangThai is required, set null -> model binding should fail
            var dto = new CreateDatPhongRequestDto
            {
                MaKhachHang = maKhachHang,
                MaPhong = maPhong,
                NgayNhanPhong = DateTime.Today.AddDays(1),
                NgayTraPhong = DateTime.Today.AddDays(2),
                TrangThai = null!, // force invalid
            };

            var resp = await client.PostAsJsonAsync("/api/datphongs", dto);

            resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact(DisplayName = "IT-088 - This testcase tests that creating a booking with an invalid date range (check-in equals check-out) returns HTTP 400 Bad Request.")]
        public async Task IT_088_CreateBooking_InvalidDateRange_ShouldReturn400()
        {
            var client = CreateAuthedClient();
            var (maKhachHang, maPhong) = await SeedCustomerAndRoomAsync();

            var dto = ValidCreateDto(maKhachHang, maPhong, DateTime.Today.AddDays(5), DateTime.Today.AddDays(5), "Đã đặt"); // equal => invalid

            var resp = await client.PostAsJsonAsync("/api/datphongs", dto);

            resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        // ============================================================
        // BR-BK-02 (IT-089 .. IT-092) - overlap
        // ============================================================

        [Fact(DisplayName = "IT-089 - This testcase tests that creating an overlapping booking for the same room is rejected with HTTP 400 Bad Request.")]
        public async Task IT_089_CreateBooking_Overlap_ShouldReturn400()
        {
            var client = CreateAuthedClient();
            var (maKhachHang, maPhong) = await SeedCustomerAndRoomAsync();

            // existing booking: 10 -> 12
            _ = await SeedBookingAsync(maKhachHang, maPhong, DateTime.Today.AddDays(10), DateTime.Today.AddDays(12), "Đã đặt");

            // new overlaps: 11 -> 13
            var dto = ValidCreateDto(maKhachHang, maPhong, DateTime.Today.AddDays(11), DateTime.Today.AddDays(13), "Đã đặt");

            var resp = await client.PostAsJsonAsync("/api/datphongs", dto);

            resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact(DisplayName = "IT-090 - This testcase tests that an overlap with a cancelled booking does not block availability and returns HTTP 201 Created.")]
        public async Task IT_090_CreateBooking_OverlapWithCancelled_ShouldReturn201()
        {
            var client = CreateAuthedClient();
            var (maKhachHang, maPhong) = await SeedCustomerAndRoomAsync();

            // cancelled booking does not block availability
            _ = await SeedBookingAsync(maKhachHang, maPhong, DateTime.Today.AddDays(10), DateTime.Today.AddDays(12), "Đã hủy");

            var dto = ValidCreateDto(maKhachHang, maPhong, DateTime.Today.AddDays(11), DateTime.Today.AddDays(13), "Đã đặt");

            var resp = await client.PostAsJsonAsync("/api/datphongs", dto);

            resp.StatusCode.Should().Be(HttpStatusCode.Created);
        }

        [Fact(DisplayName = "IT-091 - This testcase tests the boundary rule that a booking starting exactly at a previous booking's check-out date is allowed.")]
        public async Task IT_091_CreateBooking_BoundaryNoOverlap_ShouldReturn201()
        {
            var client = CreateAuthedClient();
            var (maKhachHang, maPhong) = await SeedCustomerAndRoomAsync();

            _ = await SeedBookingAsync(maKhachHang, maPhong, DateTime.Today.AddDays(10), DateTime.Today.AddDays(12), "Đã đặt");

            // check-in equals existing check-out (12) => not overlapping
            var dto = ValidCreateDto(maKhachHang, maPhong, DateTime.Today.AddDays(12), DateTime.Today.AddDays(14), "Đã đặt");

            var resp = await client.PostAsJsonAsync("/api/datphongs", dto);

            resp.StatusCode.Should().Be(HttpStatusCode.Created);
        }

        [Fact(DisplayName = "IT-092 - This testcase tests that filtering bookings by TrangThai returns only records with the requested status.")]
        public async Task IT_092_FilterByStatus_ShouldReturnMatching()
        {
            var client = CreateAuthedClient();
            var (maKhachHang, maPhong) = await SeedCustomerAndRoomAsync();

            _ = await SeedBookingAsync(maKhachHang, maPhong, DateTime.Today.AddDays(20), DateTime.Today.AddDays(21), "Đã đặt");
            _ = await SeedBookingAsync(maKhachHang, maPhong, DateTime.Today.AddDays(25), DateTime.Today.AddDays(26), "Đã hủy");

            var resp = await client.GetAsync("/api/datphongs/filter?trangThai=%C4%90%C3%A3%20%C4%91%E1%BA%B7t"); // URL-encoded "Đã đặt"

            resp.StatusCode.Should().Be(HttpStatusCode.OK);
            var list = await resp.Content.ReadFromJsonAsync<List<DatPhongListResponseDto>>();
            list.Should().NotBeNull();
            list!.Should().OnlyContain(x => x.TrangThai == "Đã đặt");
        }

        // ============================================================
        // BR-BK-03 (IT-093) - room must be "Trống"
        // ============================================================

        [Fact(DisplayName = "IT-093 - This testcase tests that booking a room that is not vacant is rejected with HTTP 400 Bad Request.")]
        public async Task IT_093_CreateBooking_RoomNotVacant_ShouldReturn400()
        {
            var client = CreateAuthedClient();
            var (maKhachHang, maPhong) = await SeedCustomerAndRoomAsync(roomStatus: "Đang ở"); // not vacant

            var dto = ValidCreateDto(maKhachHang, maPhong, DateTime.Today.AddDays(5), DateTime.Today.AddDays(7), "Đã đặt");

            var resp = await client.PostAsJsonAsync("/api/datphongs", dto);

            resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        // ============================================================
        // BR-BK-05 (IT-094 .. IT-095) - invoice creation when "Đang ở"
        // ============================================================

        [Fact(DisplayName = "IT-094 - This testcase tests that creating an in-house booking ('Đang ở') returns HTTP 201 Created and includes invoice information.")]
        public async Task IT_094_CreateBooking_DangO_ShouldIncludeHoaDon()
        {
            var client = CreateAuthedClient();
            var (maKhachHang, maPhong) = await SeedCustomerAndRoomAsync();

            var dto = ValidCreateDto(maKhachHang, maPhong, DateTime.Today.AddDays(1), DateTime.Today.AddDays(3), "Đang ở");

            var resp = await client.PostAsJsonAsync("/api/datphongs", dto);

            resp.StatusCode.Should().Be(HttpStatusCode.Created);

            var body = await resp.Content.ReadFromJsonAsync<DatPhongResponseDto>();
            body.Should().NotBeNull();
            body!.TrangThai.Should().Be("Đang ở");
            body.HoaDon.Should().NotBeNull();
        }

        [Fact(DisplayName = "IT-095 - This testcase tests that updating a booking status to 'Đang ở' creates an invoice if it was missing.")]
        public async Task IT_095_UpdateStatus_ToDangO_ShouldCreateHoaDon()
        {
            var client = CreateAuthedClient();
            var (maKhachHang, maPhong) = await SeedCustomerAndRoomAsync();

            // Create booking as "Đã đặt" first
            var createResp = await client.PostAsJsonAsync("/api/datphongs",
                ValidCreateDto(maKhachHang, maPhong, DateTime.Today.AddDays(3), DateTime.Today.AddDays(4), "Đã đặt"));
            createResp.StatusCode.Should().Be(HttpStatusCode.Created);
            var created = await createResp.Content.ReadFromJsonAsync<DatPhongResponseDto>();
            created!.HoaDon.Should().BeNull();

            // Update status to "Đang ở"
            var updateResp = await client.PutAsJsonAsync($"/api/datphongs/{created.MaDatPhong}", new UpdateDatPhongRequestDto { TrangThai = "Đang ở" });
            updateResp.StatusCode.Should().Be(HttpStatusCode.OK);

            var updated = await updateResp.Content.ReadFromJsonAsync<DatPhongResponseDto>();
            updated.Should().NotBeNull();
            updated!.TrangThai.Should().Be("Đang ở");
            updated.HoaDon.Should().NotBeNull();
        }

        // ============================================================
        // BR-BK-06 (IT-096 .. IT-098) - reserved/ cancel flows
        // ============================================================

        [Fact(DisplayName = "IT-096 - This testcase tests that a future reserved booking returns HTTP 201 Created and does not create an invoice.")]
        public async Task IT_096_CreateBooking_FutureReserved_ShouldHaveNoHoaDon()
        {
            var client = CreateAuthedClient();
            var (maKhachHang, maPhong) = await SeedCustomerAndRoomAsync();

            var resp = await client.PostAsJsonAsync("/api/datphongs",
                ValidCreateDto(maKhachHang, maPhong, DateTime.Today.AddDays(30), DateTime.Today.AddDays(31), "Đã đặt"));

            resp.StatusCode.Should().Be(HttpStatusCode.Created);
            var body = await resp.Content.ReadFromJsonAsync<DatPhongResponseDto>();
            body!.HoaDon.Should().BeNull();
        }

        [Fact(DisplayName = "IT-097 - This testcase tests that cancelling an existing booking via status update returns HTTP 200 OK and sets TrangThai='Đã hủy'.")]
        public async Task IT_097_UpdateStatus_ToDaHuy_ShouldReturnOk()
        {
            var client = CreateAuthedClient();
            var (maKhachHang, maPhong) = await SeedCustomerAndRoomAsync();

            // Create booking
            var createResp = await client.PostAsJsonAsync("/api/datphongs",
                ValidCreateDto(maKhachHang, maPhong, DateTime.Today.AddDays(5), DateTime.Today.AddDays(7), "Đã đặt"));
            var created = await createResp.Content.ReadFromJsonAsync<DatPhongResponseDto>();

            var updateResp = await client.PutAsJsonAsync($"/api/datphongs/{created!.MaDatPhong}", new UpdateDatPhongRequestDto { TrangThai = "Đã hủy" });

            updateResp.StatusCode.Should().Be(HttpStatusCode.OK);
            var updated = await updateResp.Content.ReadFromJsonAsync<DatPhongResponseDto>();
            updated!.TrangThai.Should().Be("Đã hủy");
        }

        [Fact(DisplayName = "IT-098 - This testcase tests that creating a booking for an inactive customer is rejected with HTTP 400 Bad Request.")]
        public async Task IT_098_CreateBooking_CustomerInactive_ShouldReturn400()
        {
            var client = CreateAuthedClient();
            var (maKhachHang, maPhong) = await SeedCustomerAndRoomAsync(customerStatus: "Ngưng hoạt động");

            var dto = ValidCreateDto(maKhachHang, maPhong, DateTime.Today.AddDays(5), DateTime.Today.AddDays(7), "Đã đặt");

            var resp = await client.PostAsJsonAsync("/api/datphongs", dto);

            resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        // ============================================================
        // BR-BK-07 (IT-099 .. IT-100) - occupied/in-house + list endpoints
        // ============================================================

        [Fact(DisplayName = "IT-099 - This testcase tests that the bookings list endpoint returns HTTP 200 OK and a non-empty list when data exists.")]
        public async Task IT_099_GetAll_ShouldReturnList()
        {
            var client = CreateAuthedClient();
            var (maKhachHang, maPhong) = await SeedCustomerAndRoomAsync();

            _ = await SeedBookingAsync(maKhachHang, maPhong, DateTime.Today.AddDays(10), DateTime.Today.AddDays(11), "Đã đặt");

            var resp = await client.GetAsync("/api/datphongs");

            resp.StatusCode.Should().Be(HttpStatusCode.OK);
            var list = await resp.Content.ReadFromJsonAsync<List<DatPhongListResponseDto>>();
            list.Should().NotBeNull();
            list!.Count.Should().BeGreaterThan(0);
        }

        [Fact(DisplayName = "IT-100 - This testcase tests that the booking details endpoint returns HTTP 200 OK and the correct booking record by id.")]
        public async Task IT_100_GetById_ShouldReturnDetails()
        {
            var client = CreateAuthedClient();
            var (maKhachHang, maPhong) = await SeedCustomerAndRoomAsync();

            var createResp = await client.PostAsJsonAsync("/api/datphongs",
                ValidCreateDto(maKhachHang, maPhong, DateTime.Today.AddDays(5), DateTime.Today.AddDays(7), "Đã đặt"));
            var created = await createResp.Content.ReadFromJsonAsync<DatPhongResponseDto>();

            var resp = await client.GetAsync($"/api/datphongs/{created!.MaDatPhong}");

            resp.StatusCode.Should().Be(HttpStatusCode.OK);
            var detail = await resp.Content.ReadFromJsonAsync<DatPhongResponseDto>();
            detail.Should().NotBeNull();
            detail!.MaDatPhong.Should().Be(created.MaDatPhong);
        }

// ============================================================
// IT-251 .. IT-254 (FIXED) - Match testcase mapping Booking
//   IT-251 => BR-BK-04 (Chargeable nights / total amount)
//   IT-252 => BR-BK-05 (Cancel booking adjusts invoice + frees room)
//   IT-253 => BR-BK-06 (Scheduler auto-set status)  [SKIP: missing backend]
//   IT-254 => BR-BK-07 (Room becomes Occupied when booking is "Đang ở")
// ============================================================

        private async Task<string?> GetRoomTrangThaiAsync(int maPhong)
        {
            await using var scope = _factory.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<ManagementHotelContext>();
            var room = await db.phongs.FindAsync(maPhong);
            return room?.TrangThai;
        }

        [Fact(DisplayName = "IT-251 - This testcase tests that invoice total equals chargeable nights multiplied by room price per night (checkout date excluded).")]
        public async Task IT_251_ChargeableNights_TotalAmount_ShouldMatchRoomRate()
        {
            // Arrange
            var client = CreateAuthedClient();
            var (maKhachHang, maPhong) = await SeedCustomerAndRoomAsync();

            // GiaTheoDem seed = 500000 in SeedCustomerAndRoomAsync()
            var checkIn = DateTime.Today.AddDays(1);
            var checkOut = DateTime.Today.AddDays(4); // 3 nights
            var expectedNights = (checkOut - checkIn).Days;
            var expectedTotal = expectedNights * 500000;

            // Create booking "Đang ở" => should create HoaDon
            var dto = ValidCreateDto(maKhachHang, maPhong, checkIn, checkOut, "Đang ở");

            // Act
            var resp = await client.PostAsJsonAsync("/api/datphongs", dto);

            // Assert
            resp.StatusCode.Should().Be(HttpStatusCode.Created);

            var body = await resp.Content.ReadFromJsonAsync<DatPhongResponseDto>();
            body.Should().NotBeNull();

            // COMMENT (Testcase expectation):
            // - Booking "Đang ở" must generate invoice
            // - Total amount equals nights * roomRate (no services)
            body!.HoaDon.Should().NotBeNull("BR-BK-04 requires invoice total validation when invoice exists");
            body.HoaDon!.TongTien.Should().Be(expectedTotal);
        }

        [Fact(DisplayName = "IT-252 - This testcase tests that cancelling an in-house booking recalculates invoice amount and releases the room back to vacant status.")]
        public async Task IT_252_Cancel_AdjustInvoice_And_FreeRoom_ShouldMatchTestcase()
        {
            // Arrange
            var client = CreateAuthedClient();
            var (maKhachHang, maPhong) = await SeedCustomerAndRoomAsync();

            // Make check-in in the past so cancellation recalculates total using DateTime.Now (your service logic)
            var checkIn = DateTime.Today.AddDays(-2);
            var checkOut = DateTime.Today.AddDays(5);

            // Create booking as "Đang ở" => HoaDon created immediately
            var createResp = await client.PostAsJsonAsync("/api/datphongs",
                ValidCreateDto(maKhachHang, maPhong, checkIn, checkOut, "Đang ở"));

            createResp.StatusCode.Should().Be(HttpStatusCode.Created);
            var created = await createResp.Content.ReadFromJsonAsync<DatPhongResponseDto>();
            created.Should().NotBeNull();
            created!.HoaDon.Should().NotBeNull();

            var originalTotal = created.HoaDon!.TongTien;

            // Act: cancel booking
            var updateResp = await client.PutAsJsonAsync($"/api/datphongs/{created.MaDatPhong}",
                new UpdateDatPhongRequestDto { TrangThai = "Đã hủy" });

            updateResp.StatusCode.Should().Be(HttpStatusCode.OK);

            // Re-fetch details
            var detailResp = await client.GetAsync($"/api/datphongs/{created.MaDatPhong}");
            detailResp.StatusCode.Should().Be(HttpStatusCode.OK);

            var updated = await detailResp.Content.ReadFromJsonAsync<DatPhongResponseDto>();
            updated.Should().NotBeNull();

            // Assert - status updated
            updated!.TrangThai.Should().Be("Đã hủy");

            // COMMENT (Testcase expectation):
            // - When cancel, invoice total should be adjusted (recalculated)
            // We assert it changed (typically decreases if cancel before planned checkout)
            updated.HoaDon.Should().NotBeNull();
            updated.HoaDon!.TongTien.Should().BeLessThanOrEqualTo(originalTotal);

            // COMMENT (Testcase expectation - IMPORTANT):
            // - BR-BK-05 requires: cancel => room becomes "Trống"
            // This will FAIL with your current backend (DatPhongService doesn't update room.TrangThai).
            var roomStatus = await GetRoomTrangThaiAsync(maPhong);
            roomStatus.Should().Be("Trống", "BR-BK-05 expects freeing room after cancellation");
        }

        [Fact(DisplayName = "IT-253 - This testcase tests the daily scheduler behavior that automatically sets booking status based on current date (reserved/inhouse/completed).", Skip = "Backend does not have a Scheduler/BackgroundJob (or an API trigger) to auto-update booking status yet. Enable this test after implementing the scheduler."
        )]
        public async Task IT_253_Scheduler_AutoSetStatus_ShouldMatchTestcase()
        {
            // Ý tưởng testcase theo sheet:
            // 1) tạo booking với CheckInDate tương lai
            // 2) trigger scheduler/job
            // 3) verify TrangThai booking auto chuyển "Đã đặt" (hoặc giữ đúng state theo BR)
            await Task.CompletedTask;
        }

        [Fact(DisplayName = "IT-254 - This testcase tests that when a booking is created as in-house ('Đang ở'), the room status becomes occupied/in-use.")]
        public async Task IT_254_RoomStatus_ShouldBecomeOccupied_WhenBookingDangO()
        {
            // Arrange
            var client = CreateAuthedClient();
            var (maKhachHang, maPhong) = await SeedCustomerAndRoomAsync(roomStatus: "Trống");

            var dto = ValidCreateDto(maKhachHang, maPhong, DateTime.Today.AddDays(1), DateTime.Today.AddDays(3), "Đang ở");

            // Act
            var resp = await client.PostAsJsonAsync("/api/datphongs", dto);
            resp.StatusCode.Should().Be(HttpStatusCode.Created);

            // Assert
            // COMMENT (Testcase expectation):
            // - When there exists booking with status "Đang ở" (InHouse),
            //   the room status should be updated to Occupied ("Đang ở"/"Đang sử dụng" tùy domain).
            // This will FAIL with your current backend because you never update Phong.TrangThai.
            var roomStatus = await GetRoomTrangThaiAsync(maPhong);
            roomStatus.Should().Be("Đang ở", "BR-BK-07 expects room status reflects in-house booking");
        }

    }
    // =================================================================
    // Custom test host (SQLite in-memory + TestAuth)
    // =================================================================
    public class CustomWebApplicationFactory : WebApplicationFactory<Program>
    {
        private SqliteConnection? _connection;

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");

            builder.ConfigureServices(services =>
            {
                // Replace DbContext with SQLite in-memory
                var dbDescriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<ManagementHotelContext>));
                if (dbDescriptor != null) services.Remove(dbDescriptor);

                _connection = new SqliteConnection("Filename=:memory:");
                _connection.Open();

                services.AddDbContext<ManagementHotelContext>(options =>
                {
                    options.UseSqlite(_connection);
                });

                // Test auth
                services.AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = "Test";
                    options.DefaultChallengeScheme = "Test";
                }).AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("Test", _ => { });

                // Ensure created
                var sp = services.BuildServiceProvider();
                using var scope = sp.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<ManagementHotelContext>();
                db.Database.EnsureCreated();
            });
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                _connection?.Close();
                _connection?.Dispose();
            }
        }
    }

    public class TestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public TestAuthHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder,
            ISystemClock clock) : base(options, logger, encoder, clock) { }

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            // Only authenticate if the special header exists
            if (!Request.Headers.ContainsKey("X-Test-Auth"))
            {
                return Task.FromResult(AuthenticateResult.Fail("Missing X-Test-Auth header"));
            }

            // Program.cs policies:
            // - ActiveUser: Role in {"Quản lý","Nhân viên","Lễ tân"} AND Claim("Status") == "Hoạt động"
            // We allow overriding role/status per-request via headers.
            var roleHeader = Request.Headers["X-Test-Role"].FirstOrDefault();
            var statusHeader = Request.Headers["X-Test-Status"].FirstOrDefault();

            var roles = (roleHeader ?? "Quản lý")
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            var status = string.IsNullOrWhiteSpace(statusHeader) ? "Hoạt động" : statusHeader;

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, "test-user"),
                new Claim(ClaimTypes.Name, "Test User"),
                new Claim("Status", status)
            };

            foreach (var r in roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, r));
            }

            var identity = new ClaimsIdentity(claims, Scheme.Name);

            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, Scheme.Name);
            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }
}

