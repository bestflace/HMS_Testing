// Auto-generated improved integration test file addressing isolation, auth flexibility, and helper hygiene.
// Notes:
// - Each test gets its own WebApplicationFactory instance (no shared DB state across tests).
// - DB can be reset explicitly if needed.
// - Auth handler supports role/claims via headers.
// - Removed async-leaky GetDbAsync; use WithDbAsync helpers.
// - Strengthened assertions where helpful.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ManagementHotel.Data;
using ManagementHotel.DTOs.KhachHang;
using ManagementHotel.Models;
using Xunit;

namespace ManagementHotel.IntegrationTests.Customers
{
    /// <summary>
    /// Customer (KhachHang) - Integration tests mapped from HMS_TestCases_CoverAllSRS_828_Updated.xlsx (Module=Customer).
    /// Covers BR-CUS-01..BR-CUS-06 (IT-101..IT-130).
    ///
    /// Improvements:
    /// - Test isolation: factory is created per-test (no shared in-memory SQLite state).
    /// - Auth: configurable via headers for authenticated/role-based scenarios.
    /// - Helpers: proper scope disposal; no async-leaks.
    /// </summary>
    public class KhachHang_IntegrationTests_Improved : IAsyncLifetime
    {
        private CustomerApiFactory _factory = default!;
        private HttpClient _client = default!;
        private HttpClient _anon = default!;

        public async Task InitializeAsync()
        {
            _factory = new CustomerApiFactory();
            // Default: authenticated user; override per test when needed.
            _client = _factory.CreateAuthedClient(role: "Admin");
            _anon = _factory.CreateClient();

            // Ensure clean DB at start of each test.
            await _factory.ResetDatabaseAsync();
        }

        public Task DisposeAsync()
        {
            _client.Dispose();
            _anon.Dispose();
            _factory.Dispose();
            return Task.CompletedTask;
        }

        // ---------------- Factory / Auth ----------------
        public class CustomerApiFactory : WebApplicationFactory<Program>
        {
            private SqliteConnection? _connection;

            protected override void ConfigureWebHost(IWebHostBuilder builder)
            {
                builder.ConfigureServices(services =>
                {
                    // Replace DbContext with SQLite in-memory.
                    var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<ManagementHotelContext>));
                    if (descriptor != null) services.Remove(descriptor);

                    // One connection per factory (factory is per-test), so DB is isolated per test.
                    _connection = new SqliteConnection("DataSource=:memory:");
                    _connection.Open();

                    services.AddDbContext<ManagementHotelContext>(opt => opt.UseSqlite(_connection));

                    // Remove existing authentication scheme registrations to avoid duplicate scheme errors
                    // (e.g., if production Program.cs already adds JwtBearerDefaults.AuthenticationScheme = "Bearer").
                    var authOptionConfigs = services
                        .Where(d => d.ServiceType == typeof(IConfigureOptions<AuthenticationOptions>) 
                                 || d.ServiceType == typeof(IPostConfigureOptions<AuthenticationOptions>))
                        .ToList();
                    foreach (var d in authOptionConfigs) services.Remove(d);

                    var jwtOptionConfigs = services
                        .Where(d => d.ServiceType.FullName != null && d.ServiceType.FullName.Contains("JwtBearerOptions"))
                        .ToList();
                    foreach (var d in jwtOptionConfigs) services.Remove(d);

                    // Override authentication for [Authorize] endpoints in tests.
                    // Register common scheme names used in production so [Authorize(AuthenticationSchemes=...)] keeps working.
                    services.AddAuthentication(options =>
                    {
                        options.DefaultAuthenticateScheme = "TestAuth";
                        options.DefaultChallengeScheme = "TestAuth";
                    })
                    .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("TestAuth", _ => { })
                    .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("Bearer", _ => { })
                    .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("Identity.Application", _ => { });

                    services.AddAuthorization(options =>
                    {
                        options.AddPolicy("ActiveUser", p => p.RequireAuthenticatedUser());
                        options.AddPolicy("AdminActive", p => p.RequireAuthenticatedUser());
                    });

                    // Ensure DB created for this factory.
                    var sp = services.BuildServiceProvider();
                    using var scope = sp.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<ManagementHotelContext>();
                    db.Database.EnsureCreated();
                });

                builder.UseEnvironment("Development");
            }

            public HttpClient CreateAuthedClient(string role = "User", string userName = "test-user")
            {
                var client = CreateClient();
                client.DefaultRequestHeaders.Add("X-Test-Auth", "true");
                client.DefaultRequestHeaders.Add("X-Test-Role", role);
                client.DefaultRequestHeaders.Add("X-Test-User", userName);
                return client;
            }

            public async Task ResetDatabaseAsync()
            {
                using var scope = Services.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<ManagementHotelContext>();

                // For SQLite in-memory, EnsureDeleted drops schema; EnsureCreated recreates.
                await db.Database.EnsureDeletedAsync();
                await db.Database.EnsureCreatedAsync();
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

        /// <summary>
        /// Header-driven test auth:
        /// - Missing X-Test-Auth => unauthenticated (401 for [Authorize])
        /// - X-Test-Role => role claim (default "User")
        /// - X-Test-User => name claim (default "test-user")
        /// </summary>
        public class TestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
        {
            public TestAuthHandler(
                Microsoft.Extensions.Options.IOptionsMonitor<AuthenticationSchemeOptions> options,
                ILoggerFactory logger,
                System.Text.Encodings.Web.UrlEncoder encoder,
                Microsoft.AspNetCore.Authentication.ISystemClock clock)
                : base(options, logger, encoder, clock)
            {
            }

            protected override Task<AuthenticateResult> HandleAuthenticateAsync()
            {
                if (!Request.Headers.ContainsKey("X-Test-Auth"))
                    return Task.FromResult(AuthenticateResult.Fail("Missing X-Test-Auth header"));

                var user = Request.Headers.TryGetValue("X-Test-User", out var u) ? u.ToString() : "test-user";
                var role = Request.Headers.TryGetValue("X-Test-Role", out var r) ? r.ToString() : "User";

                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.Name, user),
                    new Claim(ClaimTypes.Role, role),
                };

                var identity = new ClaimsIdentity(claims, "TestAuth");
                var principal = new ClaimsPrincipal(identity);
                var ticket = new AuthenticationTicket(principal, "TestAuth");
                return Task.FromResult(AuthenticateResult.Success(ticket));
            }
        }

        // ---------------- Helpers ----------------
        private static StringContent JsonBody(object obj)
            => new StringContent(JsonSerializer.Serialize(obj), Encoding.UTF8, "application/json");

        private async Task WithDbAsync(Func<ManagementHotelContext, Task> action)
        {
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ManagementHotelContext>();
            await action(db);
        }


        private async Task<T> WithDbAsync<T>(Func<ManagementHotelContext, Task<T>> action)
        {
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ManagementHotelContext>();
            return await action(db);
        }

        private Task<int> CountCustomersAsync()
            => WithDbAsync(db => db.khachHangs.CountAsync());

        private Task<KhachHang?> FindCustomerAsync(int id)
            => WithDbAsync(db => db.khachHangs.FindAsync(id).AsTask());

        private Task<int> SeedCustomerAsync(string cccd, string name = "Nguyen Van A", string phone = "0912345678", string status = "Active")
            => WithDbAsync(async db =>
            {
                var entity = new KhachHang
                {
                    HoTen = name,
                    CCCD = cccd,
                    SoDienThoai = phone,
                    TrangThai = status,
                    Email = "seed@test.com",
                    DiaChi = "HCM"
                };

                db.khachHangs.Add(entity);
                await db.SaveChangesAsync();
                return entity.MaKhachHang;
            });

        // Booking seeding (kept, but scoped + resilient). Prefer EF seeding if you have DatPhong entity.
        private static async Task<string> FindExistingTableAsync(SqliteConnection conn, params string[] candidates)
        {
            foreach (var name in candidates)
            {
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "SELECT name FROM sqlite_master WHERE type='table' AND name=$n;";
                cmd.Parameters.AddWithValue("$n", name);
                var res = (string?)await cmd.ExecuteScalarAsync();
                if (!string.IsNullOrWhiteSpace(res)) return res!;
            }
            throw new InvalidOperationException("Could not find booking table for DatPhong in SQLite schema.");
        }

        private Task InsertBookingRowForCustomerAsync(int maKhachHang)
            => WithDbAsync(async db =>
            {
                var conn = (SqliteConnection)db.Database.GetDbConnection();
                if (conn.State != System.Data.ConnectionState.Open) await conn.OpenAsync();

                // Disable FK constraints for seeding, then restore.
                using (var fkOff = conn.CreateCommand())
                {
                    fkOff.CommandText = "PRAGMA foreign_keys = OFF;";
                    await fkOff.ExecuteNonQueryAsync();
                }

                var table = await FindExistingTableAsync(conn, "DatPhong", "datPhong", "DatPhongs", "datPhongs");

                var cols = new List<(string Name, string Type, int NotNull, int Pk, string? Default)>();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = $"PRAGMA table_info('{table}');";
                    using var reader = await cmd.ExecuteReaderAsync();
                    while (await reader.ReadAsync())
                    {
                        cols.Add((
                            reader.GetString(1),
                            reader.GetString(2),
                            reader.GetInt32(3),
                            reader.GetInt32(5),
                            reader.IsDBNull(4) ? null : reader.GetString(4)
                        ));
                    }
                }

                if (cols.Count == 0)
                    throw new InvalidOperationException("PRAGMA table_info returned no columns for booking table.");

                var insertCols = new List<(string Name, string Type)>();
                foreach (var c in cols)
                {
                    if (c.Pk == 1) continue; // skip PK
                    if (string.Equals(c.Name, "MaKhachHang", StringComparison.OrdinalIgnoreCase))
                    {
                        insertCols.Add((c.Name, c.Type));
                        continue;
                    }
                    if (c.NotNull == 1 && c.Default == null)
                        insertCols.Add((c.Name, c.Type));
                }

                if (!insertCols.Any(c => string.Equals(c.Name, "MaKhachHang", StringComparison.OrdinalIgnoreCase)))
                    insertCols.Add(("MaKhachHang", "INTEGER"));

                var colNames = string.Join(", ", insertCols.Select(c => c.Name));
                var paramNames = string.Join(", ", insertCols.Select((c, i) => $"$p{i}"));

                using (var ins = conn.CreateCommand())
                {
                    ins.CommandText = $"INSERT INTO {table} ({colNames}) VALUES ({paramNames});";

                    for (int i = 0; i < insertCols.Count; i++)
                    {
                        var (name, type) = insertCols[i];
                        object value = name.Equals("MaKhachHang", StringComparison.OrdinalIgnoreCase) ? maKhachHang
                            : type.Contains("INT", StringComparison.OrdinalIgnoreCase) ? 1
                            : type.Contains("REAL", StringComparison.OrdinalIgnoreCase) || type.Contains("FLOA", StringComparison.OrdinalIgnoreCase) || type.Contains("DOUB", StringComparison.OrdinalIgnoreCase) ? 0.0
                            : type.Contains("DATE", StringComparison.OrdinalIgnoreCase) || type.Contains("TIME", StringComparison.OrdinalIgnoreCase) ? DateTime.UtcNow.ToString("O")
                            : "X";

                        ins.Parameters.AddWithValue($"$p{i}", value);
                    }

                    await ins.ExecuteNonQueryAsync();
                }

                using (var fkOn = conn.CreateCommand())
                {
                    fkOn.CommandText = "PRAGMA foreign_keys = ON;";
                    await fkOn.ExecuteNonQueryAsync();
                }
            });

        // =====================================================================
        // BR-CUS-01 (IT-101..IT-105)
        // =====================================================================

        [Fact(DisplayName = "IT-101 (BR-CUS-01): Create succeeds and persists correctly")]
        public async Task IT_101_Create_Succeeds_And_Persists()
        {
            var payload = new
            {
                hoTen = "Nguyen Van A",
                soDienThoai = "0912345678",
                trangThai = "Active",
                cccd = "111111111111",
                email = "a@test.com",
                diaChi = "HCM"
            };

            var res = await _client.PostAsync("/api/khachhangs", JsonBody(payload));
            res.StatusCode.Should().Be(HttpStatusCode.Created);

            var created = await res.Content.ReadFromJsonAsync<KhachHangResponseDto>();
            created.Should().NotBeNull();
            created!.MaKhachHang.Should().BeGreaterThan(0);

            var after = await FindCustomerAsync(created.MaKhachHang);
            after.Should().NotBeNull();
            after!.HoTen.Should().Be(payload.hoTen);
            after.CCCD.Should().Be(payload.cccd);
            after.SoDienThoai.Should().Be(payload.soDienThoai);
            after.TrangThai.Should().Be(payload.trangThai);
        }

        [Fact(DisplayName = "IT-102 (BR-CUS-01): Invalid name returns 400 and does not persist")]
        public async Task IT_102_Create_InvalidName_Returns400_NoPersist()
        {
            var before = await CountCustomersAsync();

            var payload = new
            {
                hoTen = new string('A', 101),
                soDienThoai = "0912345678",
                trangThai = "Active",
                cccd = "222222222222",
                email = "a@test.com",
                diaChi = "HCM"
            };

            var res = await _client.PostAsync("/api/khachhangs", JsonBody(payload));
            res.StatusCode.Should().Be(HttpStatusCode.BadRequest);

            (await CountCustomersAsync()).Should().Be(before);
        }

        [Fact(DisplayName = "IT-103 (BR-CUS-01): Get by id not found returns 404")]
        public async Task IT_103_GetById_NotFound_Returns404()
        {
            var res = await _client.GetAsync("/api/khachhangs/999999");
            res.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        [Fact(DisplayName = "IT-104 (BR-CUS-01): Validation failure does not persist")]
        public async Task IT_104_Create_ValidationFailure_Does_Not_Persist()
        {
            var before = await CountCustomersAsync();

            var payload = new
            {
                hoTen = "", // missing required
                soDienThoai = "0912345678",
                trangThai = "Active",
                cccd = "333333333333"
            };

            var res = await _client.PostAsync("/api/khachhangs", JsonBody(payload));
            res.StatusCode.Should().Be(HttpStatusCode.BadRequest);

            (await CountCustomersAsync()).Should().Be(before);
        }

        [Fact(DisplayName = "IT-105 (BR-CUS-01): Authorization enforced for restricted action")]
        public async Task IT_105_Authorization_Enforced()
        {
            var res = await _anon.GetAsync("/api/khachhangs");
            res.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        // =====================================================================
        // BR-CUS-02 (IT-106..IT-110)
        // =====================================================================

        [Fact(DisplayName = "IT-106 (BR-CUS-02): Create succeeds with valid phone")]
        public async Task IT_106_Create_ValidPhone_Succeeds()
        {
            var payload = new
            {
                hoTen = "Nguyen Van A",
                soDienThoai = "01234567",
                trangThai = "Active",
                cccd = "444444444444",
                email = "a@test.com",
                diaChi = "HCM"
            };

            var res = await _client.PostAsync("/api/khachhangs", JsonBody(payload));
            res.StatusCode.Should().Be(HttpStatusCode.Created);
        }

        [Fact(DisplayName = "IT-107 (BR-CUS-02): Invalid phone returns 400 and does not persist")]
        public async Task IT_107_Create_InvalidPhone_Returns400_NoPersist()
        {
            var before = await CountCustomersAsync();

            var payload = new
            {
                hoTen = "Nguyen Van A",
                soDienThoai = "09A12",
                trangThai = "Active",
                cccd = "555555555555"
            };

            var res = await _client.PostAsync("/api/khachhangs", JsonBody(payload));
            res.StatusCode.Should().Be(HttpStatusCode.BadRequest);

            (await CountCustomersAsync()).Should().Be(before);
        }

        [Fact(DisplayName = "IT-108 (BR-CUS-02): Get by id not found returns 404")]
        public async Task IT_108_GetById_NotFound_Returns404()
        {
            var res = await _client.GetAsync("/api/khachhangs/888888");
            res.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        [Fact(DisplayName = "IT-109 (BR-CUS-02): Validation failure does not persist")]
        public async Task IT_109_InvalidPhone_Does_Not_Persist()
        {
            var before = await CountCustomersAsync();

            var payload = new
            {
                hoTen = "Nguyen Van A",
                soDienThoai = "123", // too short
                trangThai = "Active",
                cccd = "666666666666"
            };

            var res = await _client.PostAsync("/api/khachhangs", JsonBody(payload));
            res.StatusCode.Should().Be(HttpStatusCode.BadRequest);

            (await CountCustomersAsync()).Should().Be(before);
        }

        [Fact(DisplayName = "IT-110 (BR-CUS-02): Authorization enforced for restricted action")]
        public async Task IT_110_Authorization_Enforced()
        {
            var res = await _anon.PostAsync("/api/khachhangs", JsonBody(new { hoTen = "A", soDienThoai = "01234567", trangThai = "Active", cccd = "777777777777" }));
            res.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        // =====================================================================
        // BR-CUS-03 (IT-111..IT-115)
        // =====================================================================

        [Fact(DisplayName = "IT-111 (BR-CUS-03): Create succeeds with unique CCCD")]
        public async Task IT_111_Create_UniqueCCCD_Succeeds()
        {
            var payload = new
            {
                hoTen = "Nguyen Van A",
                soDienThoai = "0912345678",
                trangThai = "Active",
                cccd = "888888888888"
            };

            var res = await _client.PostAsync("/api/khachhangs", JsonBody(payload));
            res.StatusCode.Should().Be(HttpStatusCode.Created);
        }

        [Fact(DisplayName = "IT-112 (BR-CUS-03): Invalid CCCD returns 400 and does not persist")]
        public async Task IT_112_Create_InvalidCCCD_Returns400_NoPersist()
        {
            var before = await CountCustomersAsync();

            var payload = new
            {
                hoTen = "Nguyen Van A",
                soDienThoai = "0912345678",
                trangThai = "Active",
                cccd = "ABC" // invalid
            };

            var res = await _client.PostAsync("/api/khachhangs", JsonBody(payload));
            res.StatusCode.Should().Be(HttpStatusCode.BadRequest);

            (await CountCustomersAsync()).Should().Be(before);
        }

        [Fact(DisplayName = "IT-113 (BR-CUS-03): Get by id not found returns 404")]
        public async Task IT_113_GetById_NotFound_Returns404()
        {
            var res = await _client.GetAsync("/api/khachhangs/999999");
            res.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        [Fact(DisplayName = "IT-114 (BR-CUS-03): Duplicate CCCD returns 400/409 and does not persist")]
        public async Task IT_114_Create_DuplicateCCCD_Does_Not_Persist_Second()
        {
            var first = new
            {
                hoTen = "Nguyen Van A",
                soDienThoai = "0912345678",
                trangThai = "Active",
                cccd = "999999999999"
            };

            (await _client.PostAsync("/api/khachhangs", JsonBody(first))).StatusCode.Should().Be(HttpStatusCode.Created);
            var before = await CountCustomersAsync();

            var dup = new
            {
                hoTen = "Nguyen Van B",
                soDienThoai = "0987654321",
                trangThai = "Active",
                cccd = "999999999999"
            };

            var res = await _client.PostAsync("/api/khachhangs", JsonBody(dup));
            res.StatusCode.Should().BeOneOf(HttpStatusCode.BadRequest, HttpStatusCode.Conflict);

            (await CountCustomersAsync()).Should().Be(before);
        }

        [Fact(DisplayName = "IT-115 (BR-CUS-03): Authorization enforced for restricted action")]
        public async Task IT_115_Authorization_Enforced()
        {
            var res = await _anon.PostAsync("/api/khachhangs", JsonBody(new { hoTen = "A", soDienThoai = "0912345678", trangThai = "Active", cccd = "121212121212" }));
            res.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        // =====================================================================
        // BR-CUS-04 (IT-116..IT-120)
        // =====================================================================

        [Fact(DisplayName = "IT-116 (BR-CUS-04): Delete with bookings sets Inactive and does not remove customer")]
        public async Task IT_116_Delete_WithBookings_SoftDeletes()
        {
            var id = await SeedCustomerAsync(cccd: "131313131313", status: "Active");
            await InsertBookingRowForCustomerAsync(id);

            var res = await _client.DeleteAsync($"/api/khachhangs/{id}");
            res.StatusCode.Should().Be(HttpStatusCode.NoContent);

            var after = await FindCustomerAsync(id);
            after.Should().NotBeNull("soft delete should keep customer");
            after!.TrangThai.Should().Be("Inactive", "soft delete should set status to Inactive");
        }

        [Fact(DisplayName = "IT-117 (BR-CUS-04): Invalid id returns 400")]
        public async Task IT_117_Delete_InvalidId_Returns400()
        {
            var res = await _client.DeleteAsync("/api/khachhangs/-1");
            res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact(DisplayName = "IT-118 (BR-CUS-04): Not found returns 404")]
        public async Task IT_118_Delete_NotFound_Returns404()
        {
            var res = await _client.DeleteAsync("/api/khachhangs/999999");
            res.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        [Fact(DisplayName = "IT-119 (BR-CUS-04): Blocked delete keeps record (no hard delete)")]
        public async Task IT_119_Delete_Blocked_Keeps_Record()
        {
            var id = await SeedCustomerAsync(cccd: "141414141414", status: "Active");
            await InsertBookingRowForCustomerAsync(id);

            var res = await _client.DeleteAsync($"/api/khachhangs/{id}");
            res.StatusCode.Should().Be(HttpStatusCode.NoContent);

            (await FindCustomerAsync(id)).Should().NotBeNull();
        }

        [Fact(DisplayName = "IT-120 (BR-CUS-04): Authorization enforced for restricted action")]
        public async Task IT_120_Authorization_Enforced()
        {
            var id = await SeedCustomerAsync(cccd: "151515151515");
            var res = await _anon.DeleteAsync($"/api/khachhangs/{id}");
            res.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        // =====================================================================
        // BR-CUS-05 (IT-121..IT-125)
        // =====================================================================

        [Fact(DisplayName = "IT-121 (BR-CUS-05): Status update succeeds and persists")]
        public async Task IT_121_Update_Status_Succeeds()
        {
            var id = await SeedCustomerAsync(cccd: "161616161616", status: "Active");

            var payload = new
            {
                hoTen = "Nguyen Van Updated",
                soDienThoai = "0912345678",
                trangThai = "Inactive",
                email = "u@test.com",
                diaChi = "DN"
            };

            var res = await _client.PutAsync($"/api/khachhangs/{id}", JsonBody(payload));
            res.StatusCode.Should().Be(HttpStatusCode.OK);

            var updated = await FindCustomerAsync(id);
            updated.Should().NotBeNull();
            updated!.TrangThai.Should().Be("Inactive");
            updated.HoTen.Should().Be(payload.hoTen);
        }

        [Fact(DisplayName = "IT-122 (BR-CUS-05): Invalid status returns 400 and does not persist")]
        public async Task IT_122_Create_InvalidStatus_Returns400_NoPersist()
        {
            var before = await CountCustomersAsync();

            var payload = new
            {
                hoTen = "Nguyen Van A",
                soDienThoai = "0912345678",
                trangThai = "Invalid",
                cccd = "171717171717"
            };

            var res = await _client.PostAsync("/api/khachhangs", JsonBody(payload));
            res.StatusCode.Should().Be(HttpStatusCode.BadRequest);

            (await CountCustomersAsync()).Should().Be(before);
        }

        [Fact(DisplayName = "IT-123 (BR-CUS-05): Update not found returns 404")]
        public async Task IT_123_Update_NotFound_Returns404()
        {
            var payload = new
            {
                hoTen = "Nguyen Van Updated",
                soDienThoai = "0912345678",
                trangThai = "Inactive"
            };

            var res = await _client.PutAsync("/api/khachhangs/999999", JsonBody(payload));
            res.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        [Fact(DisplayName = "IT-124 (BR-CUS-05): Invalid status does not change existing data")]
        public async Task IT_124_Update_InvalidStatus_Does_Not_Change()
        {
            var id = await SeedCustomerAsync(cccd: "181818181818", status: "Active");

            var payload = new
            {
                hoTen = "Nguyen Van Updated",
                soDienThoai = "0912345678",
                trangThai = "Invalid"
            };

            var res = await _client.PutAsync($"/api/khachhangs/{id}", JsonBody(payload));
            res.StatusCode.Should().Be(HttpStatusCode.BadRequest);

            var after = await FindCustomerAsync(id);
            after.Should().NotBeNull();
            after!.TrangThai.Should().Be("Active");
        }

        [Fact(DisplayName = "IT-125 (BR-CUS-05): Authorization enforced for restricted action")]
        public async Task IT_125_Authorization_Enforced()
        {
            var res = await _anon.PutAsync("/api/khachhangs/1", JsonBody(new { hoTen = "A", soDienThoai = "0912345678", trangThai = "Active" }));
            res.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        // =====================================================================
        // BR-CUS-06 (IT-126..IT-130)
        // =====================================================================

        [Fact(DisplayName = "IT-126 (BR-CUS-06): Filter succeeds and returns expected customers")]
        public async Task IT_126_Filter_Succeeds()
        {
            await SeedCustomerAsync(cccd: "191919191919", name: "Nguyen Van A");
            await SeedCustomerAsync(cccd: "202020202020", name: "Tran Thi B");

            var res = await _client.GetAsync("/api/khachhangs/filter?TenKhachHang=Nguyen");
            res.StatusCode.Should().Be(HttpStatusCode.OK);

            var list = await res.Content.ReadFromJsonAsync<List<KhachHangResponseDto>>();
            list.Should().NotBeNull();
            list!.Should().OnlyContain(x => (x.HoTen ?? "").Contains("Nguyen"));
        }

        [Fact(DisplayName = "IT-127 (BR-CUS-06): Invalid filter input returns 400 and does not modify data")]
        public async Task IT_127_Filter_InvalidInput_Returns400_DoesNotChangeData()
        {
            var before = await CountCustomersAsync();

            var res = await _client.GetAsync($"/api/khachhangs/filter?TenKhachHang={new string('A', 101)}");
            res.StatusCode.Should().Be(HttpStatusCode.BadRequest);

            (await CountCustomersAsync()).Should().Be(before);
        }

        [Fact(DisplayName = "IT-128 (BR-CUS-06): Get by id not found returns 404")]
        public async Task IT_128_GetById_NotFound_Returns404()
        {
            var res = await _client.GetAsync("/api/khachhangs/999999");
            res.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        [Fact(DisplayName = "IT-129 (BR-CUS-06): Invalid filter does not change data")]
        public async Task IT_129_Filter_Invalid_Does_Not_Change_Data()
        {
            var before = await CountCustomersAsync();

            var res = await _client.GetAsync("/api/khachhangs/filter?CCCD=ABC");
            res.StatusCode.Should().Be(HttpStatusCode.BadRequest);

            (await CountCustomersAsync()).Should().Be(before);
        }

        [Fact(DisplayName = "IT-130 (BR-CUS-06): Authorization enforced for restricted action")]
        public async Task IT_130_Authorization_Enforced()
        {
            var res = await _anon.GetAsync("/api/khachhangs/filter?TenKhachHang=Nguyen");
            res.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }
    }
}
