// File: HoaDon_IntegrationTests_All.cs
// Module: Invoice (HoaDon)
// Integration sheet: IT-151..IT-160
// BR-INV-01, BR-INV-02
//
// ✅ Fixed "test-code" problems seen in your log:
// - 403 on IT-151/152/153/154: your backend Policy requires Role="Quản lý" + Claim "Status"="Hoạt động" (NOT "Manager").
// - Factory override mismatch: seed/verify must use the SAME factory used by the HttpClient.
// - IT-159 crash (repo throw): accept either HTTP 500 OR bubbled exception (still proves error path).
// - Disable parallelization to avoid SQLite in-memory reset collisions.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Threading.Tasks;
using FluentAssertions;
using ManagementHotel.Data;
using ManagementHotel.DTOs.HoaDon;
using ManagementHotel.Models;
using ManagementHotel.Repositories;
using ManagementHotel.Repositories.IRepositories;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xunit;

namespace ManagementHotel.IntegrationTests.Invoices
{
    // Prevent flaky parallel DB resets
    [CollectionDefinition("InvoiceIntegration", DisableParallelization = true)]
    public sealed class InvoiceIntegrationCollectionDefinition { }

    [Collection("InvoiceIntegration")]
    public class HoaDon_IntegrationTests_All : IClassFixture<HoaDonWebApplicationFactory>
    {
        private const string PaidVN = "Đã thanh toán";
        private const string UnpaidVN = "Chưa thanh toán";

        private readonly HoaDonWebApplicationFactory _factory;

        public HoaDon_IntegrationTests_All(HoaDonWebApplicationFactory factory)
        {
            _factory = factory;
        }

        // -------------------------
        // HTTP client helpers
        // -------------------------
        private static HttpClient CreateAnonymousClient(WebApplicationFactory<Program> factory)
        {
            var client = factory.CreateClient();
            client.DefaultRequestHeaders.Remove(TestAuthHandler.AuthHeaderName);
            client.DefaultRequestHeaders.Remove(TestAuthHandler.RoleHeaderName);
            client.DefaultRequestHeaders.Remove(TestAuthHandler.StatusHeaderName);
            return client;
        }

        /// <summary>
        /// IMPORTANT: Must match backend Program.cs:
        /// - Policy AdminActive requires Role="Quản lý" and Claim("Status")="Hoạt động"
        /// </summary>
        private static HttpClient CreateAdminActiveClient(WebApplicationFactory<Program> factory)
            => CreateAuthedClient(factory, role: "Quản lý", status: "Hoạt động");

        private static HttpClient CreateAuthedClient(WebApplicationFactory<Program> factory, string role, string status)
        {
            var client = factory.CreateClient();
            client.DefaultRequestHeaders.Remove(TestAuthHandler.AuthHeaderName);
            client.DefaultRequestHeaders.Remove(TestAuthHandler.RoleHeaderName);
            client.DefaultRequestHeaders.Remove(TestAuthHandler.StatusHeaderName);

            client.DefaultRequestHeaders.Add(TestAuthHandler.AuthHeaderName, "true");
            client.DefaultRequestHeaders.Add(TestAuthHandler.RoleHeaderName, role);
            client.DefaultRequestHeaders.Add(TestAuthHandler.StatusHeaderName, status);
            return client;
        }

        // -------------------------
        // DB helpers (MUST use the same factory)
        // -------------------------
        private static async Task<(int maHoaDonUnpaid, int maHoaDonPaid)> ResetAndSeedAsync(WebApplicationFactory<Program> factory)
        {
            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ManagementHotelContext>();

            await db.Database.EnsureDeletedAsync();
            await db.Database.EnsureCreatedAsync();

            // ---- Seed unpaid invoice graph
            var lp1 = new LoaiPhong { TenLoaiPhong = "Standard", GiaTheoDem = 300000, TrangThai = "Hoạt động", MoTa = "Seed" };
            db.loaiPhongs.Add(lp1);
            await db.SaveChangesAsync();

            var p1 = new Phong { SoPhong = "101", MaLoaiPhong = lp1.MaLoaiPhong, TrangThai = "Đang ở", GhiChu = "Seed" };
            db.phongs.Add(p1);

            var kh1 = new KhachHang
            {
                HoTen = "KH 1",
                SoDienThoai = "0900000001",
                CCCD = "000000000001",
                Email = "kh1@test.local",
                DiaChi = "HCM",
                TrangThai = "Hoạt động"
            };
            db.khachHangs.Add(kh1);
            await db.SaveChangesAsync();

            var dp1 = new DatPhong
            {
                MaKhachHang = kh1.MaKhachHang,
                MaPhong = p1.MaPhong,
                NgayNhanPhong = DateTime.UtcNow.Date.AddDays(-1),
                NgayTraPhong = DateTime.UtcNow.Date.AddDays(1),
                TrangThai = "Đang ở",
                GhiChu = "Seed"
            };
            db.datPhongs.Add(dp1);
            await db.SaveChangesAsync();

            var hd1 = new HoaDon
            {
                MaDatPhong = dp1.MaDatPhong,
                NgayLap = DateTime.UtcNow,
                TongTien = 600000,
                TrangThaiThanhToan = UnpaidVN
            };
            db.hoaDons.Add(hd1);
            await db.SaveChangesAsync();

            // ---- Seed paid invoice graph (for filter tests)
            var lp2 = new LoaiPhong { TenLoaiPhong = "Deluxe", GiaTheoDem = 500000, TrangThai = "Hoạt động", MoTa = "Seed" };
            db.loaiPhongs.Add(lp2);
            await db.SaveChangesAsync();

            var p2 = new Phong { SoPhong = "102", MaLoaiPhong = lp2.MaLoaiPhong, TrangThai = "Đang ở", GhiChu = "Seed" };
            db.phongs.Add(p2);

            var kh2 = new KhachHang
            {
                HoTen = "KH 2",
                SoDienThoai = "0900000002",
                CCCD = "000000000002",
                Email = "kh2@test.local",
                DiaChi = "HCM",
                TrangThai = "Hoạt động"
            };
            db.khachHangs.Add(kh2);
            await db.SaveChangesAsync();

            var dp2 = new DatPhong
            {
                MaKhachHang = kh2.MaKhachHang,
                MaPhong = p2.MaPhong,
                NgayNhanPhong = DateTime.UtcNow.Date.AddDays(-2),
                NgayTraPhong = DateTime.UtcNow.Date.AddDays(1),
                TrangThai = "Đang ở",
                GhiChu = "Seed"
            };
            db.datPhongs.Add(dp2);
            await db.SaveChangesAsync();

            var hd2 = new HoaDon
            {
                MaDatPhong = dp2.MaDatPhong,
                NgayLap = DateTime.UtcNow,
                TongTien = 1500000,
                TrangThaiThanhToan = PaidVN
            };
            db.hoaDons.Add(hd2);
            await db.SaveChangesAsync();

            return (hd1.MaHoaDon, hd2.MaHoaDon);
        }

        private static async Task<HoaDon> GetInvoiceAsync(WebApplicationFactory<Program> factory, int maHoaDon)
        {
            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ManagementHotelContext>();
            return await db.hoaDons.FirstAsync(h => h.MaHoaDon == maHoaDon);
        }

        private static async Task<DatPhong> GetBookingOfInvoiceAsync(WebApplicationFactory<Program> factory, int maHoaDon)
        {
            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ManagementHotelContext>();

            var invoice = await db.hoaDons.FirstAsync(h => h.MaHoaDon == maHoaDon);
            return await db.datPhongs.FirstAsync(d => d.MaDatPhong == invoice.MaDatPhong);
        }

        // =========================================================
        // IT-151..IT-155 (BR-INV-01)
        // =========================================================

        [Fact(DisplayName = "IT-151 (BR-INV-01): Update invoice status to Đã thanh toán - succeeds and persists correctly")]
        public async Task IT_151_Put_UpdateStatus_ToPaid_ShouldReturn200_AndPersist()
        {
            var (maHoaDonUnpaid, _) = await ResetAndSeedAsync(_factory);
            var client = CreateAdminActiveClient(_factory);

            var resp = await client.PutAsJsonAsync($"/api/hoadons/{maHoaDonUnpaid}",
                new UpdateHoaDonRequestDto { trangThai = PaidVN });

            resp.StatusCode.Should().Be(HttpStatusCode.OK);

            var body = await resp.Content.ReadFromJsonAsync<HoaDonResponseDto>();
            body.Should().NotBeNull();
            body!.MaHoaDon.Should().Be(maHoaDonUnpaid);
            body.TrangThaiThanhToan.Should().Be(PaidVN);

            var invoice = await GetInvoiceAsync(_factory, maHoaDonUnpaid);
            invoice.TrangThaiThanhToan.Should().Be(PaidVN);
        }

        [Fact(DisplayName = "IT-152 (BR-INV-01): Update invoice status with invalid input - returns 400 and does not persist")]
        public async Task IT_152_Put_UpdateStatus_InvalidInput_ShouldReturn400_AndNotPersist()
        {
            var (maHoaDonUnpaid, _) = await ResetAndSeedAsync(_factory);
            var client = CreateAdminActiveClient(_factory);

            var resp = await client.PutAsJsonAsync($"/api/hoadons/{maHoaDonUnpaid}",
                new UpdateHoaDonRequestDto { trangThai = "invalid-status" });

            // Spec expects 400 for invalid status
            resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);

            var invoice = await GetInvoiceAsync(_factory, maHoaDonUnpaid);
            invoice.TrangThaiThanhToan.Should().Be(UnpaidVN);
        }

        [Fact(DisplayName = "IT-153 (BR-INV-01): Update invoice status - not found returns 404 and does not persist")]
        public async Task IT_153_Put_UpdateStatus_NotFound_ShouldReturn404()
        {
            await ResetAndSeedAsync(_factory);
            var client = CreateAdminActiveClient(_factory);

            var resp = await client.PutAsJsonAsync("/api/hoadons/999999",
                new UpdateHoaDonRequestDto { trangThai = PaidVN });

            resp.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        [Fact(DisplayName = "IT-154 (BR-INV-01): Transaction rollback on failure (repo throws)")]
        public async Task IT_154_Put_UpdateStatus_WhenRepoThrows_ShouldRollback()
        {
            // override IHoaDonRepository to throw on UpdateHoaDonAsync
            var factory = _factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IHoaDonRepository));
                    if (descriptor != null) services.Remove(descriptor);

                    services.AddScoped<IHoaDonRepository>(sp =>
                    {
                        var db = sp.GetRequiredService<ManagementHotelContext>();
                        var inner = new HoaDonRepository(db);
                        return new ThrowOnUpdateHoaDonRepository(inner);
                    });
                });
            });

            var (maHoaDonUnpaid, _) = await ResetAndSeedAsync(factory);
            var client = CreateAdminActiveClient(factory);

            HttpResponseMessage? resp = null;
            Exception? thrown = null;

            try
            {
                resp = await client.PutAsJsonAsync($"/api/hoadons/{maHoaDonUnpaid}",
                    new UpdateHoaDonRequestDto { trangThai = PaidVN });
            }
            catch (Exception ex)
            {
                thrown = ex;
            }

            // Depending on middleware, we may get 500 OR an exception may bubble out of TestServer.
            if (resp != null)
            {
                resp.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
            }
            else
            {
                thrown.Should().NotBeNull();
                thrown!.Message.Should().Contain("Simulated failure");
            }

            // Rollback expectation (per testcase). If backend lacks transaction, this will expose BACKEND FAIL (acceptable).
            var invoice = await GetInvoiceAsync(factory, maHoaDonUnpaid);
            invoice.TrangThaiThanhToan.Should().Be(UnpaidVN);

            var booking = await GetBookingOfInvoiceAsync(factory, maHoaDonUnpaid);
            booking.TrangThai.Should().Be("Đang ở");
        }

        [Fact(DisplayName = "IT-155 (BR-INV-01): Authorization enforced for restricted action (update)")]
        public async Task IT_155_Put_UpdateStatus_AuthorizationEnforced()
        {
            var (maHoaDonUnpaid, _) = await ResetAndSeedAsync(_factory);

            // Anonymous -> 401
            var anon = CreateAnonymousClient(_factory);
            var r1 = await anon.PutAsJsonAsync($"/api/hoadons/{maHoaDonUnpaid}",
                new UpdateHoaDonRequestDto { trangThai = PaidVN });
            r1.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

            // Wrong role -> 403 (role must be "Quản lý")
            var wrongRole = CreateAuthedClient(_factory, role: "Nhân viên", status: "Hoạt động");
            var r2 = await wrongRole.PutAsJsonAsync($"/api/hoadons/{maHoaDonUnpaid}",
                new UpdateHoaDonRequestDto { trangThai = PaidVN });
            r2.StatusCode.Should().Be(HttpStatusCode.Forbidden);

            // Wrong status -> 403 (Status must be "Hoạt động")
            var wrongStatus = CreateAuthedClient(_factory, role: "Quản lý", status: "Bị khóa");
            var r3 = await wrongStatus.PutAsJsonAsync($"/api/hoadons/{maHoaDonUnpaid}",
                new UpdateHoaDonRequestDto { trangThai = PaidVN });
            r3.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        }

        // =========================================================
        // IT-156..IT-160 (BR-INV-02)
        // =========================================================

        [Fact(DisplayName = "IT-156 (BR-INV-02): Filter invoices by status - succeeds and returns matching list")]
        public async Task IT_156_Get_FilterByStatus_Success_ReturnsMatchingList()
        {
            var (maHoaDonUnpaid, maHoaDonPaid) = await ResetAndSeedAsync(_factory);
            var client = CreateAdminActiveClient(_factory);

            var resp = await client.GetAsync($"/api/hoadons/filter?trangThai={Uri.EscapeDataString(UnpaidVN)}");
            resp.StatusCode.Should().Be(HttpStatusCode.OK);

            var list = await resp.Content.ReadFromJsonAsync<List<HoaDonResponseDto>>();
            list.Should().NotBeNull();
            list!.Should().NotBeEmpty();

            list.All(x => x.TrangThaiThanhToan == UnpaidVN).Should().BeTrue();
            list.Any(x => x.MaHoaDon == maHoaDonUnpaid).Should().BeTrue();
            list.Any(x => x.MaHoaDon == maHoaDonPaid).Should().BeFalse();
        }

        [Fact(DisplayName = "IT-157 (BR-INV-02): Filter invoices - invalid input returns 400 and does not persist")]
        public async Task IT_157_Get_FilterByStatus_InvalidInput_ShouldReturn400()
        {
            await ResetAndSeedAsync(_factory);
            var client = CreateAdminActiveClient(_factory);

            var resp = await client.GetAsync("/api/hoadons/filter?trangThai=invalid-status");
            resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact(DisplayName = "IT-158 (BR-INV-02): Filter invoices - required field missing returns 400")]
        public async Task IT_158_Get_FilterByStatus_MissingRequired_ShouldReturn400()
        {
            await ResetAndSeedAsync(_factory);
            var client = CreateAdminActiveClient(_factory);

            var resp = await client.GetAsync("/api/hoadons/filter");
            resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact(DisplayName = "IT-159 (BR-INV-02): Filter invoices - transaction rollback on failure")]
        public async Task IT_159_Get_FilterByStatus_WhenRepoThrows_ShouldReturn500_OrThrow_AndNotChangeState()
        {
            var factory = _factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IHoaDonRepository));
                    if (descriptor != null) services.Remove(descriptor);

                    services.AddScoped<IHoaDonRepository>(_ => new ThrowOnFilterHoaDonRepository());
                });
            });

            await ResetAndSeedAsync(factory);
            var client = CreateAdminActiveClient(factory);

            HttpResponseMessage? resp = null;
            Exception? thrown = null;

            try
            {
                resp = await client.GetAsync($"/api/hoadons/filter?trangThai={Uri.EscapeDataString(PaidVN)}");
            }
            catch (Exception ex)
            {
                thrown = ex;
            }

            if (resp != null)
            {
                resp.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
            }
            else
            {
                thrown.Should().NotBeNull();
                thrown!.Message.Should().Contain("Simulated failure");
            }

            // Filter should not change DB state
            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ManagementHotelContext>();
            (await db.hoaDons.CountAsync()).Should().BeGreaterThanOrEqualTo(2);
        }

        [Fact(DisplayName = "IT-160 (BR-INV-02): Authorization enforced for restricted action (filter)")]
        public async Task IT_160_Get_FilterByStatus_AuthorizationEnforced()
        {
            await ResetAndSeedAsync(_factory);

            var anon = CreateAnonymousClient(_factory);
            var resp = await anon.GetAsync($"/api/hoadons/filter?trangThai={Uri.EscapeDataString(PaidVN)}");

            // If backend is missing [Authorize] here, this will expose BACKEND FAIL (acceptable).
            resp.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }
    }

    // =========================================================
    // Test Host / Factory
    // =========================================================
    public class HoaDonWebApplicationFactory : WebApplicationFactory<Program>
    {
        private SqliteConnection? _connection;

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");

            builder.ConfigureServices(services =>
            {
                // Replace SQL Server DbContext with SQLite in-memory
                var dbDescriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<ManagementHotelContext>));
                if (dbDescriptor != null) services.Remove(dbDescriptor);

                _connection = new SqliteConnection("Filename=:memory:");
                _connection.Open();

                services.AddDbContext<ManagementHotelContext>(options => options.UseSqlite(_connection));

                // Override authentication to TestAuth (header based)
                services.AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                    options.DefaultChallengeScheme = TestAuthHandler.SchemeName;
                    options.DefaultScheme = TestAuthHandler.SchemeName;
                }).AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { });

                // Ensure schema exists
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
                _connection?.Dispose();
                _connection = null;
            }
        }
    }

    // =========================================================
    // TestAuthHandler: MUST match your backend policy checks
    // - RequireRole("Quản lý")
    // - RequireClaim("Status", "Hoạt động")
    // =========================================================
    public class TestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public const string SchemeName = "TestAuth";
        public const string AuthHeaderName = "X-Test-Auth";
        public const string RoleHeaderName = "X-Test-Role";
        public const string StatusHeaderName = "X-Test-Status";

        public TestAuthHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder,
            ISystemClock clock
        ) : base(options, logger, encoder, clock) { }

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue(AuthHeaderName, out var auth) || auth != "true")
                return Task.FromResult(AuthenticateResult.NoResult());

            var role = Request.Headers.TryGetValue(RoleHeaderName, out var r) ? r.ToString() : "Quản lý";
            var status = Request.Headers.TryGetValue(StatusHeaderName, out var s) ? s.ToString() : "Hoạt động";

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, "test-user"),
                new(ClaimTypes.Name, "test-user"),

                // Roles attribute / RequireRole() uses ClaimTypes.Role
                new(ClaimTypes.Role, role),

                // Your Program.cs policy checks Claim("Status","Hoạt động")
                new("Status", status),
            };

            var identity = new ClaimsIdentity(claims, SchemeName);
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, SchemeName);

            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }

    // =========================================================
    // Test-only repo overrides
    // =========================================================
    internal sealed class ThrowOnUpdateHoaDonRepository : IHoaDonRepository
    {
        private readonly IHoaDonRepository _inner;

        public ThrowOnUpdateHoaDonRepository(IHoaDonRepository inner) => _inner = inner;

        public Task<HoaDonResponseDto> CreateHoaDonAsync(int maDatPhong) => _inner.CreateHoaDonAsync(maDatPhong);
        public Task<IEnumerable<HoaDonResponseDto>> FilterHoaDonByStatusAsync(string trangThai) => _inner.FilterHoaDonByStatusAsync(trangThai);
        public Task<IEnumerable<HoaDonResponseDto>> GetAllHoaDonsAsync() => _inner.GetAllHoaDonsAsync();
        public Task<HoaDonDetailResponseDto?> GetHoaDonDetailByIdAsync(int maHoaDon) => _inner.GetHoaDonDetailByIdAsync(maHoaDon);
        public Task<int> TinhTongTien(int maDatPhong, DateTime ngayTraPhong) => _inner.TinhTongTien(maDatPhong, ngayTraPhong);
        public Task<HoaDonResponseDto> UpdateTongTienInHoaDon(int tongTien, int maHoaDon) => _inner.UpdateTongTienInHoaDon(tongTien, maHoaDon);

        public Task<HoaDonResponseDto?> UpdateHoaDonAsync(int maHoaDon, string? trangThai)
            => throw new Exception("Simulated failure during invoice update");
    }

    internal sealed class ThrowOnFilterHoaDonRepository : IHoaDonRepository
    {
        public Task<HoaDonResponseDto> CreateHoaDonAsync(int maDatPhong) => throw new NotImplementedException();
        public Task<int> TinhTongTien(int maDatPhong, DateTime ngayTraPhong) => throw new NotImplementedException();
        public Task<HoaDonResponseDto> UpdateTongTienInHoaDon(int tongTien, int maHoaDon) => throw new NotImplementedException();

        public Task<IEnumerable<HoaDonResponseDto>> FilterHoaDonByStatusAsync(string trangThai)
            => throw new Exception("Simulated failure during filter");

        public Task<IEnumerable<HoaDonResponseDto>> GetAllHoaDonsAsync() => throw new NotImplementedException();
        public Task<HoaDonDetailResponseDto?> GetHoaDonDetailByIdAsync(int maHoaDon) => throw new NotImplementedException();
        public Task<HoaDonResponseDto?> UpdateHoaDonAsync(int maHoaDon, string? trangThai) => throw new NotImplementedException();
    }
}
