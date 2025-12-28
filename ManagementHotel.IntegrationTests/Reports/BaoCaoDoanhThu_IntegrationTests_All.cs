using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Threading.Tasks;
using FluentAssertions;
using ManagementHotel.Data;
using ManagementHotel.DTOs.BaoCaoDoanhThu;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xunit;

namespace ManagementHotel.IntegrationTests.Reports
{
    /// <summary>
    /// Integration tests for Revenue Report (Monthly).
    /// Endpoint:
    ///   GET /api/baocaodoanhthus/monthly
    /// Authorization (per codebase): [Authorize(Policy = "AdminActive")]
    ///
    /// IMPORTANT:
    /// This file intentionally DOES NOT reference entity properties like LoaiPhong.TenPhong, DatPhong.NgayDat...
    /// because model property names may differ across student implementations.
    /// Instead, it seeds data using SQLite schema introspection (PRAGMA table_info) + raw SQL.
    /// This fixes CS0117 compile errors like:
    ///   'LoaiPhong' does not contain a definition for 'SoLuongNguoiToiDa'
    /// </summary>
    public class BaoCaoDoanhThu_IntegrationTests_All : IClassFixture<BaoCaoDoanhThu_IntegrationTests_All.TestWebAppFactory>
    {
        private readonly TestWebAppFactory _factory;

        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
        {
            PropertyNameCaseInsensitive = true
        };

        public BaoCaoDoanhThu_IntegrationTests_All(TestWebAppFactory factory)
        {
            _factory = factory;
        }

        // -------------------------
        // Clients
        // -------------------------
        private HttpClient CreateClientAsAdminActive()
        {
            var client = _factory.CreateClient();
            client.DefaultRequestHeaders.Add(TestAuthHandler.AuthHeaderName, "true");
            client.DefaultRequestHeaders.Add(TestAuthHandler.RoleHeaderName, "Quản lý");
            client.DefaultRequestHeaders.Add(TestAuthHandler.StatusHeaderName, "Hoạt động");
            return client;
        }

        private HttpClient CreateClientAsUserActive()
        {
            var client = _factory.CreateClient();
            client.DefaultRequestHeaders.Add(TestAuthHandler.AuthHeaderName, "true");
            client.DefaultRequestHeaders.Add(TestAuthHandler.RoleHeaderName, "User");
            client.DefaultRequestHeaders.Add(TestAuthHandler.StatusHeaderName, "Hoạt động");
            return client;
        }

        // -------------------------
        // DB helper
        // -------------------------
        private async Task ResetAndSeedAsync(params HoaDonSeed[] seeds)
        {
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ManagementHotelContext>();

            await db.Database.EnsureDeletedAsync();
            await db.Database.EnsureCreatedAsync();

            // Robust baseline seeding (no compile-time dependence on entity property names)
            await DatabaseSeeder.SeedBaselineAsync(db);

            foreach (var s in seeds)
                await DatabaseSeeder.InsertHoaDonAsync(db, s.NgayLap, s.TongTien, s.TrangThaiThanhToan);
        }

        // -------------------------
        // TESTCASES (BR-RPT-01)
        // -------------------------

        [Fact(DisplayName = "IT-201 - Monthly report includes ONLY paid invoices")]
        public async Task IT_201_GetMonthly_ShouldIncludeOnlyPaidInvoices()
        {
            await ResetAndSeedAsync(
                new HoaDonSeed(new DateTime(2025, 01, 10), 100, "Đã thanh toán"),
                new HoaDonSeed(new DateTime(2025, 01, 12), 200, "Chưa thanh toán"),
                new HoaDonSeed(new DateTime(2025, 01, 20), 300, "Đã thanh toán")
            );

            using var client = CreateClientAsAdminActive();

            var res = await client.GetAsync("/api/baocaodoanhthus/monthly");

            res.StatusCode.Should().Be(HttpStatusCode.OK);

            var body = await res.Content.ReadAsStringAsync();
            var data = JsonSerializer.Deserialize<List<BaoCaoDoanhThuResponseDto>>(body, JsonOptions);

            data.Should().NotBeNull();
            data!.Should().HaveCount(1);
            data[0].Nam.Should().Be(2025);
            data[0].Thang.Should().Be(1);
            data[0].DoanhThu.Should().Be(400); // 100 + 300
        }

        [Fact(DisplayName = "IT-202 - Monthly report groups by Year/Month and sums revenue")]
        public async Task IT_202_GetMonthly_ShouldGroupAndSumByMonth()
        {
            await ResetAndSeedAsync(
                new HoaDonSeed(new DateTime(2024, 12, 01), 1000, "Đã thanh toán"),
                new HoaDonSeed(new DateTime(2024, 12, 15), 1500, "Đã thanh toán"),
                new HoaDonSeed(new DateTime(2025, 01, 02), 2000, "Đã thanh toán")
            );

            using var client = CreateClientAsAdminActive();

            var res = await client.GetAsync("/api/baocaodoanhthus/monthly");
            res.StatusCode.Should().Be(HttpStatusCode.OK);

            var body = await res.Content.ReadAsStringAsync();
            var data = JsonSerializer.Deserialize<List<BaoCaoDoanhThuResponseDto>>(body, JsonOptions);

            data.Should().NotBeNull();
            data!.Should().HaveCount(2);

            var dec = data.Single(x => x.Nam == 2024 && x.Thang == 12);
            dec.DoanhThu.Should().Be(2500);

            var jan = data.Single(x => x.Nam == 2025 && x.Thang == 1);
            jan.DoanhThu.Should().Be(2000);
        }

        [Fact(DisplayName = "IT-203 - Monthly report is ordered by Year then Month")]
        public async Task IT_203_GetMonthly_ShouldBeOrderedByYearThenMonth()
        {
            await ResetAndSeedAsync(
                new HoaDonSeed(new DateTime(2025, 03, 05), 300, "Đã thanh toán"),
                new HoaDonSeed(new DateTime(2024, 11, 01), 110, "Đã thanh toán"),
                new HoaDonSeed(new DateTime(2024, 12, 01), 120, "Đã thanh toán"),
                new HoaDonSeed(new DateTime(2025, 01, 01), 100, "Đã thanh toán")
            );

            using var client = CreateClientAsAdminActive();

            var res = await client.GetAsync("/api/baocaodoanhthus/monthly");
            res.StatusCode.Should().Be(HttpStatusCode.OK);

            var body = await res.Content.ReadAsStringAsync();
            var data = JsonSerializer.Deserialize<List<BaoCaoDoanhThuResponseDto>>(body, JsonOptions);

            data.Should().NotBeNull();
            data!.Select(x => (x.Nam, x.Thang)).Should().ContainInOrder(
                (2024, 11),
                (2024, 12),
                (2025, 1),
                (2025, 3)
            );
        }

        [Fact(DisplayName = "IT-204 - Monthly report returns empty list when there is no paid invoice")]
        public async Task IT_204_GetMonthly_WhenNoPaidInvoice_ShouldReturnEmpty()
        {
            await ResetAndSeedAsync(
                new HoaDonSeed(new DateTime(2025, 01, 10), 100, "Chưa thanh toán"),
                new HoaDonSeed(new DateTime(2025, 01, 12), 200, "Chưa thanh toán")
            );

            using var client = CreateClientAsAdminActive();

            var res = await client.GetAsync("/api/baocaodoanhthus/monthly");
            res.StatusCode.Should().Be(HttpStatusCode.OK);

            var body = await res.Content.ReadAsStringAsync();
            var data = JsonSerializer.Deserialize<List<BaoCaoDoanhThuResponseDto>>(body, JsonOptions);

            data.Should().NotBeNull();
            data!.Should().BeEmpty();
        }

        [Fact(DisplayName = "IT-205 - Authorization: requires AdminActive (401 when unauthenticated, 403 when not admin)")]
        public async Task IT_205_GetMonthly_Authorization_ShouldEnforceAdminActive()
        {
            await ResetAndSeedAsync(new HoaDonSeed(new DateTime(2025, 01, 10), 100, "Đã thanh toán"));

            // 401: unauthenticated
            using (var client = _factory.CreateClient())
            {
                var res = await client.GetAsync("/api/baocaodoanhthus/monthly");
                res.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
            }

            // 403: authenticated but not admin (policy AdminActive)
            using (var client = CreateClientAsUserActive())
            {
                var res = await client.GetAsync("/api/baocaodoanhthus/monthly");
                res.StatusCode.Should().Be(HttpStatusCode.Forbidden);
            }
        }

        // -------------------------
        // Placeholders (Excel IT-206..IT-215)
        // -------------------------
        [Fact(DisplayName = "IT-206 - BR-RPT-02 | HappyPath", Skip = "BR-RPT-02 (range report) chưa có endpoint trong code hiện tại")]
        public Task IT_206_BR_RPT_02_HappyPath() => Task.CompletedTask;

        [Fact(DisplayName = "IT-207 - BR-RPT-02 | InvalidInput", Skip = "BR-RPT-02 (range report) chưa có endpoint trong code hiện tại")]
        public Task IT_207_BR_RPT_02_InvalidInput() => Task.CompletedTask;

        [Fact(DisplayName = "IT-208 - BR-RPT-02 | NotFound", Skip = "BR-RPT-02 (range report) chưa có endpoint trong code hiện tại")]
        public Task IT_208_BR_RPT_02_NotFound() => Task.CompletedTask;

        [Fact(DisplayName = "IT-209 - BR-RPT-02 | RollbackOnFailure", Skip = "BR-RPT-02 (range report) chưa có endpoint trong code hiện tại")]
        public Task IT_209_BR_RPT_02_RollbackOnFailure() => Task.CompletedTask;

        [Fact(DisplayName = "IT-210 - BR-RPT-02 | Authorization", Skip = "BR-RPT-02 (range report) chưa có endpoint trong code hiện tại")]
        public Task IT_210_BR_RPT_02_Authorization() => Task.CompletedTask;

        [Fact(DisplayName = "IT-211 - BR-RPT-03 | HappyPath", Skip = "BR-RPT-03 (receptionist view/export) chưa có endpoint trong code hiện tại")]
        public Task IT_211_BR_RPT_03_HappyPath() => Task.CompletedTask;

        [Fact(DisplayName = "IT-212 - BR-RPT-03 | InvalidInput", Skip = "BR-RPT-03 (receptionist view/export) chưa có endpoint trong code hiện tại")]
        public Task IT_212_BR_RPT_03_InvalidInput() => Task.CompletedTask;

        [Fact(DisplayName = "IT-213 - BR-RPT-03 | NotFound", Skip = "BR-RPT-03 (receptionist view/export) chưa có endpoint trong code hiện tại")]
        public Task IT_213_BR_RPT_03_NotFound() => Task.CompletedTask;

        [Fact(DisplayName = "IT-214 - BR-RPT-03 | RollbackOnFailure", Skip = "BR-RPT-03 (receptionist view/export) chưa có endpoint trong code hiện tại")]
        public Task IT_214_BR_RPT_03_RollbackOnFailure() => Task.CompletedTask;

        [Fact(DisplayName = "IT-215 - BR-RPT-03 | Authorization", Skip = "BR-RPT-03 (receptionist view/export) chưa có endpoint trong code hiện tại")]
        public Task IT_215_BR_RPT_03_Authorization() => Task.CompletedTask;

        // -------------------------
        // Test infrastructure
        // -------------------------
        public record HoaDonSeed(DateTime NgayLap, int TongTien, string TrangThaiThanhToan);

        public class TestWebAppFactory : WebApplicationFactory<Program>
        {
            private DbConnection? _connection;

            protected override void ConfigureWebHost(IWebHostBuilder builder)
            {
                builder.UseEnvironment("Testing");

                builder.ConfigureServices(services =>
                {
                    // Replace DbContext with SQLite in-memory
                    var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<ManagementHotelContext>));
                    if (descriptor != null) services.Remove(descriptor);

                    _connection = new SqliteConnection("DataSource=:memory:");
                    _connection.Open();

                    services.AddDbContext<ManagementHotelContext>(opts => opts.UseSqlite(_connection));

                    // Replace authentication with test scheme
                    services.AddAuthentication(options =>
                        {
                            options.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                            options.DefaultChallengeScheme = TestAuthHandler.SchemeName;
                            options.DefaultScheme = TestAuthHandler.SchemeName;
                        })
                        .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { });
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

        public static class DatabaseSeeder
        {
            public static async Task SeedBaselineAsync(ManagementHotelContext db)
            {
                // This seeder is "schema-adaptive": it finds tables/columns at runtime and inserts minimal rows.
                // Goal: create at least 1 DatPhong row and any required parents so HoaDon insert won't violate constraints.
                await db.Database.OpenConnectionAsync();

                // On SQLite, ensure FK checks are ON (if schema uses them). If your model doesn't use FK, it's harmless.
                await ExecAsync(db, "PRAGMA foreign_keys = ON;");

                var tables = (await QueryStringListAsync(db, "SELECT name FROM sqlite_master WHERE type='table' AND name NOT LIKE 'sqlite_%';"))
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                string? Find(string keyword) => tables.FirstOrDefault(t => t.Equals(keyword, StringComparison.OrdinalIgnoreCase))
                                             ?? tables.FirstOrDefault(t => t.Contains(keyword, StringComparison.OrdinalIgnoreCase));

                var nhanVien = Find("NhanVien");
                var taiKhoan = Find("TaiKhoan");
                var khachHang = Find("KhachHang");
                var loaiPhong = Find("LoaiPhong");
                var phong = Find("Phong");
                var datPhong = Find("DatPhong");

                if (nhanVien != null)
                {
                    await InsertMinimalAsync(db, nhanVien, new Dictionary<string, object?>
                    {
                        ["MaNhanVien"] = 1,
                        ["HoTen"] = "Admin",
                        ["NgaySinh"] = new DateTime(1990, 1, 1),
                        ["CCCD"] = "000000000001",
                        ["ChucVu"] = "Admin",
                        ["SoDienThoai"] = "0900000000",
                        ["Email"] = "admin@test.local",
                        ["Luong"] = 1000,
                        ["DiaChi"] = "HCM",
                        ["TrangThai"] = "Hoạt động"
                    });
                }

                if (taiKhoan != null)
                {
                    await InsertMinimalAsync(db, taiKhoan, new Dictionary<string, object?>
                    {
                        ["MaTaiKhoan"] = 1,
                        ["TenDangNhap"] = "admin",
                        ["MatKhau"] = "hash",
                        ["VaiTro"] = "Admin",
                        ["TrangThai"] = "Hoạt động",
                        ["MaNhanVien"] = 1
                    });
                }

                if (khachHang != null)
                {
                    await InsertMinimalAsync(db, khachHang, new Dictionary<string, object?>
                    {
                        ["MaKhachHang"] = 1,
                        ["HoTen"] = "Khach A",
                        ["SoDienThoai"] = "0911111111",
                        ["TrangThai"] = "Hoạt động",
                        ["CCCD"] = "111111111111",
                        ["Email"] = "khach@test.local",
                        ["DiaChi"] = "HCM"
                    });
                }

                if (loaiPhong != null)
                {
                    await InsertMinimalAsync(db, loaiPhong, new Dictionary<string, object?>
                    {
                        ["MaLoaiPhong"] = 1,
                        ["TenLoaiPhong"] = "Standard",
                        ["GiaTheoDem"] = 500,
                        // Some schemas use SoLuongNguoiToiDa / SoNguoiToiDa / SoLuongNguoiToiDa...
                        ["SoLuongNguoiToiDa"] = 2,
                        ["SoNguoiToiDa"] = 2
                    });
                }

                if (phong != null)
                {
                    await InsertMinimalAsync(db, phong, new Dictionary<string, object?>
                    {
                        ["MaPhong"] = 1,
                        ["TenPhong"] = "P101",
                        ["TrangThai"] = "Trống",
                        ["MaLoaiPhong"] = 1
                    });
                }

                if (datPhong != null)
                {
                    await InsertMinimalAsync(db, datPhong, new Dictionary<string, object?>
                    {
                        ["MaDatPhong"] = 1,
                        ["NgayDat"] = new DateTime(2025, 1, 1),
                        ["NgayNhanPhong"] = new DateTime(2025, 1, 1),
                        ["NgayTraPhong"] = new DateTime(2025, 1, 2),
                        ["SoLuongNguoi"] = 1,
                        ["TrangThaiDatPhong"] = "Đã đặt",
                        ["MaKhachHang"] = 1,
                        ["MaPhong"] = 1
                    });
                }
            }

            public static async Task InsertHoaDonAsync(ManagementHotelContext db, DateTime ngayLap, int tongTien, string trangThaiThanhToan)
            {
                var tables = (await QueryStringListAsync(db, "SELECT name FROM sqlite_master WHERE type='table' AND name NOT LIKE 'sqlite_%';"))
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                var hoaDon = tables.FirstOrDefault(t => t.Equals("HoaDon", StringComparison.OrdinalIgnoreCase))
                          ?? tables.FirstOrDefault(t => t.Contains("HoaDon", StringComparison.OrdinalIgnoreCase));

                if (hoaDon == null)
                    throw new InvalidOperationException("Không tìm thấy bảng HoaDon trong SQLite schema sau EnsureCreated().");

                await InsertMinimalAsync(db, hoaDon, new Dictionary<string, object?>
                {
                    // Most schemas have FK to booking:
                    ["MaDatPhong"] = 1,
                    ["NgayLap"] = ngayLap,
                    ["TongTien"] = tongTien,
                    ["TrangThaiThanhToan"] = trangThaiThanhToan
                });
            }

            // -------------------------
            // Low-level helpers (schema introspection + adaptive insert)
            // -------------------------

            private sealed record ColumnInfo(string Name, string Type, int NotNull, string? DefaultValue, int Pk);

            private static async Task<List<ColumnInfo>> GetColumnsAsync(ManagementHotelContext db, string table)
            {
                var list = new List<ColumnInfo>();
                var cmd = db.Database.GetDbConnection().CreateCommand();
                cmd.CommandText = $"PRAGMA table_info([{table}]);";
                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    // PRAGMA table_info returns: cid, name, type, notnull, dflt_value, pk
                    list.Add(new ColumnInfo(
                        reader.GetString(1),
                        reader.IsDBNull(2) ? "" : reader.GetString(2),
                        reader.GetInt32(3),
                        reader.IsDBNull(4) ? null : reader.GetString(4),
                        reader.GetInt32(5)
                    ));
                }
                return list;
            }

            private static async Task InsertMinimalAsync(ManagementHotelContext db, string table, Dictionary<string, object?> preferred)
            {
                var cols = await GetColumnsAsync(db, table);
                if (cols.Count == 0) return;

                // Normalize available columns
                var colSet = cols.Select(c => c.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);

                // Start with preferred values that exist in table
                var values = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
                foreach (var kv in preferred)
                    if (colSet.Contains(kv.Key))
                        values[kv.Key] = kv.Value;

                // Fill required columns (NOT NULL, no default) with generic values if missing
                foreach (var c in cols.Where(c => c.NotNull == 1 && c.DefaultValue == null))
                {
                    if (values.ContainsKey(c.Name)) continue;

                    values[c.Name] = GuessValue(c);
                }

                // If nothing to insert, bail
                if (values.Count == 0) return;

                var columns = values.Keys.ToList();

                // Build parameters
                using var cmd = db.Database.GetDbConnection().CreateCommand();
                var paramNames = new List<string>();
                for (int i = 0; i < columns.Count; i++)
                {
                    var p = cmd.CreateParameter();
                    p.ParameterName = $"@p{i}";
                    p.Value = values[columns[i]] ?? DBNull.Value;
                    cmd.Parameters.Add(p);
                    paramNames.Add(p.ParameterName);
                }

                cmd.CommandText = $"INSERT OR IGNORE INTO [{table}] ({string.Join(", ", columns.Select(c => $"[{c}]"))}) VALUES ({string.Join(", ", paramNames)});";
                await cmd.ExecuteNonQueryAsync();
            }

            private static object GuessValue(ColumnInfo c)
            {
                var name = c.Name ?? "";
                var type = (c.Type ?? "").ToUpperInvariant();

                // Date-like columns
                if (name.Contains("Ngay", StringComparison.OrdinalIgnoreCase) || type.Contains("DATE") || type.Contains("TIME"))
                    return new DateTime(2025, 1, 1);

                // Common status fields
                if (name.Contains("TrangThai", StringComparison.OrdinalIgnoreCase))
                    return "Hoạt động";

                // Common role fields
                if (name.Contains("VaiTro", StringComparison.OrdinalIgnoreCase) || name.Contains("ChucVu", StringComparison.OrdinalIgnoreCase))
                    return "Admin";

                // Integer-ish
                if (type.Contains("INT"))
                    return 1;

                // Real/decimal
                if (type.Contains("REAL") || type.Contains("DEC") || type.Contains("NUM"))
                    return 0;

                // Text
                return "seed";
            }

            private static async Task ExecAsync(ManagementHotelContext db, string sql)
            {
                using var cmd = db.Database.GetDbConnection().CreateCommand();
                cmd.CommandText = sql;
                await cmd.ExecuteNonQueryAsync();
            }

            private static async Task<List<string>> QueryStringListAsync(ManagementHotelContext db, string sql)
            {
                var result = new List<string>();
                using var cmd = db.Database.GetDbConnection().CreateCommand();
                cmd.CommandText = sql;
                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                    result.Add(reader.GetString(0));
                return result;
            }
        }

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
                Microsoft.AspNetCore.Authentication.ISystemClock clock)
                : base(options, logger, encoder, clock) { }

            protected override Task<AuthenticateResult> HandleAuthenticateAsync()
            {
                if (!Request.Headers.TryGetValue(AuthHeaderName, out var authVal) || authVal != "true")
                    return Task.FromResult(AuthenticateResult.NoResult());

                var role = Request.Headers.TryGetValue(RoleHeaderName, out var rv) ? rv.ToString() : "User";
                var status = Request.Headers.TryGetValue(StatusHeaderName, out var sv) ? sv.ToString() : "Hoạt động";

                // Provide multiple claim keys to match typical policy implementations
                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.Name, "test-user"),
                    new Claim(ClaimTypes.NameIdentifier, "test-user"),
                    new Claim(ClaimTypes.Role, role),

                    new Claim("VaiTro", role),
                    new Claim("Role", role),

                    new Claim("TrangThai", status),
                    new Claim("Status", status)
                };

                var identity = new ClaimsIdentity(claims, SchemeName);
                var principal = new ClaimsPrincipal(identity);
                var ticket = new AuthenticationTicket(principal, SchemeName);

                return Task.FromResult(AuthenticateResult.Success(ticket));
            }
        }
    }
}
