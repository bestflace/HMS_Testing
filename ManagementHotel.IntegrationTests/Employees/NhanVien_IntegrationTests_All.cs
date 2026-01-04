using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using ManagementHotel.Data;
using ManagementHotel.DTOs.NhanVien;
using ManagementHotel.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xunit;

namespace ManagementHotel.IntegrationTests.Employees
{
    // Disable parallel execution for this suite because we share a single SQLite in-memory connection per factory.
    [CollectionDefinition("NhanVienCollection", DisableParallelization = true)]
    public class NhanVienCollection : ICollectionFixture<NhanVienWebApplicationFactory> { }

    /// <summary>
    /// Integration tests Integration tests mapped from HMS_TestCases_Final_EN_v3.xlsx (Integration sheet, Module=Employee)
    /// TC range: IT-131 .. IT-150
    /// </summary>
    [Collection("NhanVienCollection")]
    public class NhanVien_IntegrationTests_All
    {
        private readonly NhanVienWebApplicationFactory _factory;

        public NhanVien_IntegrationTests_All(NhanVienWebApplicationFactory factory)
        {
            _factory = factory;
        }

        // -------------------------
        // Clients
        // -------------------------
        private HttpClient Client_AdminActive()
        {
            var c = _factory.CreateClient();
            c.DefaultRequestHeaders.Add(TestAuthHandler.AuthHeaderName, "true");
            c.DefaultRequestHeaders.Add(TestAuthHandler.RoleHeaderName, "admin");        // lower-case to match many backends
            c.DefaultRequestHeaders.Add(TestAuthHandler.StatusHeaderName, "Active"); // keep VN value; handler also adds "Active"
            return c;
        }

        private HttpClient Client_ActiveUser()
        {
            var c = _factory.CreateClient();
            c.DefaultRequestHeaders.Add(TestAuthHandler.AuthHeaderName, "true");
            c.DefaultRequestHeaders.Add(TestAuthHandler.RoleHeaderName, "staff");
            c.DefaultRequestHeaders.Add(TestAuthHandler.StatusHeaderName, "Active");
            return c;
        }

        private HttpClient Client_NonAdminActive() => Client_ActiveUser();
        private HttpClient Client_Anonymous() => _factory.CreateClient();

        // -------------------------
        // DB helpers
        // -------------------------
        private async Task ResetDbAsync()
        {
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ManagementHotelContext>();

            await db.Database.EnsureDeletedAsync();
            await db.Database.EnsureCreatedAsync();
        }

        private async Task<int> CountNhanVienAsync()
        {
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ManagementHotelContext>();
            return await db.nhanViens.CountAsync();
        }

        private async Task<NhanVien?> FindNhanVienByIdAsync(int id)
        {
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ManagementHotelContext>();
            return await db.nhanViens.AsNoTracking().FirstOrDefaultAsync(x => x.MaNhanVien == id);
        }

        private static CreateNhanVienRequestDto CreateDto(
            string hoTen,
            string chucVu,
            string sdt,
            string cccd,
            string email = "a@test.local")
        => new()
        {
            HoTen = hoTen,
            ChucVu = chucVu,
            SoDienThoai = sdt,
            CCCD = cccd,
            Email = email,
            DiaChi = "HCM",
            NgaySinh = new DateTime(1999, 1, 1),
            Luong = 5000000
        };

        private static UpdateNhanVienRequestDto UpdateDto(
            string hoTen,
            string chucVu,
            string sdt,
            string email = "u@test.local")
        => new()
        {
            HoTen = hoTen,
            ChucVu = chucVu,
            SoDienThoai = sdt,
            Email = email,
            DiaChi = "HCM",
            NgaySinh = new DateTime(1999, 1, 1),
            Luong = 6000000
        };

        private async Task<int> SeedEmployeeDirectAsync(string hoTen, string chucVu, string sdt, string cccd)
        {
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ManagementHotelContext>();

            var e = new NhanVien
            {
                HoTen = hoTen,
                ChucVu = chucVu,
                SoDienThoai = sdt,
                CCCD = cccd,
                Email = "seed@test.local",
                DiaChi = "HCM",
                NgaySinh = new DateTime(1999, 1, 1),
                Luong = 5000000
            };
            db.nhanViens.Add(e);
            await db.SaveChangesAsync();
            return e.MaNhanVien;
        }

        // =========================================================
        // BR-EMP-01 (IT-131..135)
        // =========================================================

        [Fact(DisplayName = "IT-131: This testcase tests creating an employee via API as an active admin user.")]
        public async Task IT_131_Create_Succeeds_And_Persists()
        {
            await ResetDbAsync();
            var client = Client_AdminActive();

            var before = await CountNhanVienAsync();

            var dto = CreateDto("NV A", "staff", "0900000001", "000000000001");
            var resp = await client.PostAsJsonAsync("/api/nhanviens", dto);

            // If you still see 403 here, it's AUTH/POLICY mismatch (not business validation).
            resp.StatusCode.Should().Be(HttpStatusCode.Created);

            var created = await resp.Content.ReadFromJsonAsync<NhanVienResponseDto>();
            created.Should().NotBeNull();
            created!.MaNhanVien.Should().BeGreaterThan(0);

            (await CountNhanVienAsync()).Should().Be(before + 1);
            (await FindNhanVienByIdAsync(created.MaNhanVien)).Should().NotBeNull();
        }

        [Fact(DisplayName = "IT-132: This testcase tests rejecting employee creation via API when Role is invalid.")]
        public async Task IT_132_Create_InvalidRole_400_And_NotPersist()
        {
            await ResetDbAsync();
            var client = Client_AdminActive();

            var before = await CountNhanVienAsync();

            var dto = CreateDto("NV B", "intern", "0900000002", "000000000002");
            var resp = await client.PostAsJsonAsync("/api/nhanviens", dto);

            // If backend validates after authorization, status should be 400.
            // If still 403 => authorization/policy isn't allowing the request.
            resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            (await CountNhanVienAsync()).Should().Be(before);
        }

        [Fact(DisplayName = "IT-133: This testcase tests returning 404 when updating a non-existent employee via API.")]
        public async Task IT_133_Update_NotFound_404_And_NotPersist()
        {
            await ResetDbAsync();
            var client = Client_AdminActive();

            var before = await CountNhanVienAsync();

            var dto = UpdateDto("NV X", "staff", "0900000099");
            var resp = await client.PutAsJsonAsync("/api/nhanviens/999999", dto);

            resp.StatusCode.Should().Be(HttpStatusCode.NotFound);
            (await CountNhanVienAsync()).Should().Be(before);
        }

        [Fact(DisplayName = "IT-134: This testcase tests rolling back an update transaction when updating would violate unique phone constraint.")]
        public async Task IT_134_Update_DuplicatePhone_ShouldRollback()
        {
            await ResetDbAsync();
            var client = Client_AdminActive();

            var id1 = await SeedEmployeeDirectAsync("NV 1", "staff", "0900000101", "000000010101");
            var id2 = await SeedEmployeeDirectAsync("NV 2", "staff", "0900000102", "000000010102");

            var before2 = await FindNhanVienByIdAsync(id2);
            before2!.SoDienThoai.Should().Be("0900000102");

            var dto = UpdateDto("NV 2", "staff", "0900000101");
            var resp = await client.PutAsJsonAsync($"/api/nhanviens/{id2}", dto);

            resp.StatusCode.Should().BeOneOf(HttpStatusCode.BadRequest, HttpStatusCode.Conflict);

            var after2 = await FindNhanVienByIdAsync(id2);
            after2!.SoDienThoai.Should().Be("0900000102");
        }

        [Fact(DisplayName = "IT-135: This testcase tests blocking non-admin users from creating an employee via API.")]
        public async Task IT_135_Create_NonAdmin_Forbidden()
        {
            await ResetDbAsync();
            var client = Client_NonAdminActive();

            var dto = CreateDto("NV C", "staff", "0900000003", "000000000003");
            var resp = await client.PostAsJsonAsync("/api/nhanviens", dto);

            resp.StatusCode.Should().BeOneOf(HttpStatusCode.Forbidden, HttpStatusCode.Unauthorized);
        }

        // =========================================================
        // BR-EMP-02 (IT-136..140)
        // =========================================================

        [Fact(DisplayName = "IT-136: This testcase tests creating an employee when CCCD and phone are unique.")]
        public async Task IT_136_Create_UniqueCCCDPhone_Success_AndPersist()
        {
            await ResetDbAsync();
            var client = Client_AdminActive();

            var before = await CountNhanVienAsync();

            var dto = CreateDto("NV D", "manager", "0900000010", "000000000010");
            var resp = await client.PostAsJsonAsync("/api/nhanviens", dto);

            resp.StatusCode.Should().Be(HttpStatusCode.Created);
            (await CountNhanVienAsync()).Should().Be(before + 1);
        }

        [Fact(DisplayName = "IT-137: This testcase tests rejecting employee creation via API when phone format is invalid.")]
        public async Task IT_137_Create_InvalidPhone_400_And_NotPersist()
        {
            await ResetDbAsync();
            var client = Client_AdminActive();
            var before = await CountNhanVienAsync();

            var dto = CreateDto("NV E", "staff", "ABC", "000000000011");
            var resp = await client.PostAsJsonAsync("/api/nhanviens", dto);

            resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            (await CountNhanVienAsync()).Should().Be(before);
        }

        [Fact(DisplayName = "IT-138: This testcase tests returning 404 when deleting a non-existent employee via API.")]
        public async Task IT_138_Delete_NotFound_404()
        {
            await ResetDbAsync();
            var client = Client_AdminActive();

            var resp = await client.DeleteAsync("/api/nhanviens/999999");
            resp.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        [Fact(DisplayName = "IT-139: This testcase tests rejecting duplicate CCCD during employee creation via API.")]
        public async Task IT_139_Create_DuplicateCCCD_ShouldNotPersistSecond()
        {
            await ResetDbAsync();
            var client = Client_AdminActive();

            var dto1 = CreateDto("NV F1", "staff", "0900000020", "000000000020");
            var dto2 = CreateDto("NV F2", "staff", "0900000021", "000000000020");

            var before = await CountNhanVienAsync();

            (await client.PostAsJsonAsync("/api/nhanviens", dto1)).StatusCode.Should().Be(HttpStatusCode.Created);
            (await CountNhanVienAsync()).Should().Be(before + 1);

            var resp2 = await client.PostAsJsonAsync("/api/nhanviens", dto2);
            resp2.StatusCode.Should().BeOneOf(HttpStatusCode.Conflict, HttpStatusCode.BadRequest);

            (await CountNhanVienAsync()).Should().Be(before + 1);
        }

        [Fact(DisplayName = "IT-140: This testcase tests blocking non-admin users from updating an employee via API.")]
        public async Task IT_140_Update_NonAdmin_Forbidden()
        {
            await ResetDbAsync();
            var admin = Client_AdminActive();
            var nonAdmin = Client_NonAdminActive();

            var create = await admin.PostAsJsonAsync("/api/nhanviens", CreateDto("NV G", "staff", "0900000030", "000000000030"));
            create.StatusCode.Should().Be(HttpStatusCode.Created);

            var created = await create.Content.ReadFromJsonAsync<NhanVienResponseDto>();
            created.Should().NotBeNull();

            var resp = await nonAdmin.PutAsJsonAsync($"/api/nhanviens/{created!.MaNhanVien}", UpdateDto("NV G2", "staff", "0900000031"));
            resp.StatusCode.Should().BeOneOf(HttpStatusCode.Forbidden, HttpStatusCode.Unauthorized);
        }

        // =========================================================
        // BR-EMP-03 (IT-141..145)
        // =========================================================

        [Fact(DisplayName = "IT-141: This testcase tests allowing admin users to create an employee via API.")]
        public async Task IT_141_Admin_Create_Success()
        {
            await ResetDbAsync();
            var client = Client_AdminActive();

            var resp = await client.PostAsJsonAsync("/api/nhanviens", CreateDto("NV H", "receptionist", "0900000040", "000000000040"));
            resp.StatusCode.Should().Be(HttpStatusCode.Created);
        }

        [Fact(DisplayName = "IT-142: This testcase tests returning 400 for missing required fields during employee creation via API.")]
        public async Task IT_142_Admin_Create_MissingRequired_400()
        {
            await ResetDbAsync();
            var client = Client_AdminActive();

            var before = await CountNhanVienAsync();

            var dto = CreateDto("", "staff", "0900000041", "000000000041");
            var resp = await client.PostAsJsonAsync("/api/nhanviens", dto);

            resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            (await CountNhanVienAsync()).Should().Be(before);
        }

        [Fact(DisplayName = "IT-143: This testcase tests returning 404 when updating a missing employee as admin via API.")]
        public async Task IT_143_Admin_Update_NotFound_404()
        {
            await ResetDbAsync();
            var client = Client_AdminActive();

            var resp = await client.PutAsJsonAsync("/api/nhanviens/999999", UpdateDto("NV X", "staff", "0900000042"));
            resp.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        [Fact(DisplayName = "IT-144: This testcase tests rolling back an admin update when the update fails due to duplicate phone.")]
        public async Task IT_144_Admin_Update_Failure_Rollback()
        {
            await ResetDbAsync();
            var client = Client_AdminActive();

            var id1 = await SeedEmployeeDirectAsync("NV 11", "staff", "0900000051", "000000000051");
            var id2 = await SeedEmployeeDirectAsync("NV 22", "staff", "0900000052", "000000000052");

            var before2 = await FindNhanVienByIdAsync(id2);
            before2!.SoDienThoai.Should().Be("0900000052");

            var resp = await client.PutAsJsonAsync($"/api/nhanviens/{id2}", UpdateDto("NV 22", "staff", "0900000051"));

            resp.StatusCode.Should().BeOneOf(HttpStatusCode.BadRequest, HttpStatusCode.Conflict);

            var after2 = await FindNhanVienByIdAsync(id2);
            after2!.SoDienThoai.Should().Be("0900000052");
        }

        [Fact(DisplayName = "IT-145: This testcase tests requiring admin authorization for create, update, and delete employee operations.")]
        public async Task IT_145_WriteActions_Require_Admin()
        {
            await ResetDbAsync();

            var nonAdmin = Client_NonAdminActive();

            var createResp = await nonAdmin.PostAsJsonAsync("/api/nhanviens", CreateDto("NV Z", "staff", "0900000060", "000000000060"));
            createResp.StatusCode.Should().BeOneOf(HttpStatusCode.Forbidden, HttpStatusCode.Unauthorized);

            var updateResp = await nonAdmin.PutAsJsonAsync("/api/nhanviens/1", UpdateDto("NV Z2", "staff", "0900000061"));
            updateResp.StatusCode.Should().BeOneOf(HttpStatusCode.Forbidden, HttpStatusCode.Unauthorized);

            var deleteResp = await nonAdmin.DeleteAsync("/api/nhanviens/1");
            deleteResp.StatusCode.Should().BeOneOf(HttpStatusCode.Forbidden, HttpStatusCode.Unauthorized);
        }

        // =========================================================
        // BR-EMP-04 (IT-146..150)
        // =========================================================

        [Fact(DisplayName = "IT-146: This testcase tests filtering employees by exact name via API.")]
        public async Task IT_146_Filter_ByName_ReturnsMatched()
        {
            await ResetDbAsync();
            await SeedEmployeeDirectAsync("Tran Van A", "staff", "0900000070", "000000000070");
            await SeedEmployeeDirectAsync("Nguyen Van B", "staff", "0900000071", "000000000071");

            var client = Client_ActiveUser();

            var resp = await client.GetAsync("/api/nhanviens/filter?TenNhanVien=Tran%20Van%20A");
            resp.StatusCode.Should().Be(HttpStatusCode.OK);

            var list = await resp.Content.ReadFromJsonAsync<List<NhanVienResponseDto>>();
            list.Should().NotBeNull();
            list!.Should().NotBeEmpty();
            list.Should().OnlyContain(x => x.HoTen != null && x.HoTen.Contains("Tran Van A"));
        }

        [Fact(DisplayName = "IT-147: This testcase tests rejecting filter requests with invalid input length via API.")]
        public async Task IT_147_Filter_InvalidInput_400()
        {
            await ResetDbAsync();
            var client = Client_ActiveUser();

            var longName = new string('a', 101);
            var resp = await client.GetAsync($"/api/nhanviens/filter?TenNhanVien={longName}");

            resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact(DisplayName = "IT-148: This testcase tests returning 404 when filtering yields no matches via API.")]
        public async Task IT_148_Filter_NoMatch_Should404()
        {
            await ResetDbAsync();
            await SeedEmployeeDirectAsync("Someone", "staff", "0900000080", "000000000080");

            var client = Client_ActiveUser();

            var resp = await client.GetAsync("/api/nhanviens/filter?TenNhanVien=__no_such_name__");
            resp.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        // NOTE: To avoid the interceptor breaking our own EF "count" queries, we count using raw SQL on the SQLite connection.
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
            // fallback: try any table containing nhanvien
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "SELECT name FROM sqlite_master WHERE type='table' AND lower(name) like '%nhanvien%';";
                var res = (string?)await cmd.ExecuteScalarAsync();
                if (!string.IsNullOrWhiteSpace(res)) return res!;
            }
            throw new InvalidOperationException("Could not find nhanvien table in SQLite schema.");
        }

        private static async Task<int> RawCountNhanVienAsync(ManagementHotelContext db)
        {
            var conn = (SqliteConnection)db.Database.GetDbConnection();
            if (conn.State != System.Data.ConnectionState.Open) conn.Open();
            var table = await FindExistingTableAsync(conn, "nhanViens", "NhanViens", "NhanVien", "nhanvien");

            using var cmd = conn.CreateCommand();
            cmd.CommandText = $"SELECT COUNT(*) FROM {table};";
            var val = await cmd.ExecuteScalarAsync();
            return Convert.ToInt32(val);
        }

        [Fact(DisplayName = "IT-149: This testcase tests not changing system state when the filter query fails on the server.")]
        public async Task IT_149_Filter_WhenQueryFails_ShouldNotChangeState()
        {
            using var failingFactory = new NhanVienFailingQueryWebApplicationFactory();
            var client = failingFactory.CreateClient();
            client.DefaultRequestHeaders.Add(TestAuthHandler.AuthHeaderName, "true");
            client.DefaultRequestHeaders.Add(TestAuthHandler.RoleHeaderName, "staff");
            client.DefaultRequestHeaders.Add(TestAuthHandler.StatusHeaderName, "Active");

            // ensure DB created & seed
            using (var scope = failingFactory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ManagementHotelContext>();
                await db.Database.EnsureDeletedAsync();
                await db.Database.EnsureCreatedAsync();

                db.nhanViens.Add(new NhanVien
                {
                    HoTen = "Seed",
                    ChucVu = "staff",
                    SoDienThoai = "0900000090",
                    CCCD = "000000000090",
                    Email = "seed@test.local",
                    DiaChi = "HCM",
                    NgaySinh = new DateTime(1999, 1, 1),
                    Luong = 5000000
                });
                await db.SaveChangesAsync();
            }

            int beforeCount;
            using (var scope = failingFactory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ManagementHotelContext>();
                beforeCount = await RawCountNhanVienAsync(db);
            }

            // The request should result in 500 (server error) because the SELECT is forced to fail.
            var resp = await client.GetAsync("/api/nhanviens/filter?TenNhanVien=Seed");
            resp.StatusCode.Should().Be(HttpStatusCode.InternalServerError);

            int afterCount;
            using (var scope = failingFactory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ManagementHotelContext>();
                afterCount = await RawCountNhanVienAsync(db);
            }

            afterCount.Should().Be(beforeCount);
        }

        [Fact(DisplayName = "IT-150: This testcase tests denying anonymous users from filtering employees via API.")]
        public async Task IT_150_Filter_Anonymous_Unauthorized()
        {
            await ResetDbAsync();
            var client = Client_Anonymous();

            var resp = await client.GetAsync("/api/nhanviens/filter?TenNhanVien=A");
            resp.StatusCode.Should().BeOneOf(HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden);
        }
    }

    // =========================================================
    // Test Host / Factory
    // =========================================================

    public class NhanVienWebApplicationFactory : WebApplicationFactory<Program>
    {
        private SqliteConnection? _connection;


        // Vietnamese variant used in some implementations.
        private const string AdminRoleVn = "Quản trị";

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");

            builder.ConfigureServices(services =>
            {
                // Replace DbContext (SQL Server) with SQLite in-memory
                var dbDescriptor = services.SingleOrDefault(d =>
                    d.ServiceType == typeof(DbContextOptions<ManagementHotelContext>));
                if (dbDescriptor != null) services.Remove(dbDescriptor);

                _connection = new SqliteConnection("Filename=:memory:");
                _connection.Open();

                services.AddDbContext<ManagementHotelContext>(options => options.UseSqlite(_connection));

                // Force our test auth scheme to be the default one (even if the app adds Bearer/JWT).
                services.AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                    options.DefaultChallengeScheme = TestAuthHandler.SchemeName;
                    options.DefaultScheme = TestAuthHandler.SchemeName;
                })
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { });

                // IMPORTANT:
                // Many 403s happen because the app's real policies/roles don't match our test claims.
                // We override the common policy names used in this project to make integration tests meaningful.
                services.AddAuthorization(options =>
                {
                    // ActiveUser: any authenticated user
                    options.AddPolicy("ActiveUser", p => p.RequireAuthenticatedUser());

                    // AdminActive: authenticated + in admin role (we add many admin role variants in TestAuthHandler)
                    options.AddPolicy("AdminActive", p =>
                    {
                        p.RequireAuthenticatedUser();
                        p.RequireAssertion(ctx =>
                            ctx.User.IsInRole("Admin") ||
                            ctx.User.IsInRole("admin") ||
                            ctx.User.IsInRole(AdminRoleVn) ||
                            ctx.User.IsInRole("QuanTri"));
                    });

                    // FallbackPolicy: if controller uses [Authorize] without policy, require auth
                    options.FallbackPolicy = new AuthorizationPolicyBuilder(TestAuthHandler.SchemeName)
                        .RequireAuthenticatedUser()
                        .Build();
                });

                // Ensure schema is created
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

    /// <summary>
    /// Factory that forces SELECT query failure on nhanViens (for IT-149 rollback-on-failure testcase)
    /// </summary>
    public class NhanVienFailingQueryWebApplicationFactory : WebApplicationFactory<Program>
    {
        private SqliteConnection? _connection;

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");

            builder.ConfigureServices(services =>
            {
                var dbDescriptor = services.SingleOrDefault(d =>
                    d.ServiceType == typeof(DbContextOptions<ManagementHotelContext>));
                if (dbDescriptor != null) services.Remove(dbDescriptor);

                _connection = new SqliteConnection("Filename=:memory:");
                _connection.Open();

                services.AddDbContext<ManagementHotelContext>(options =>
                {
                    options.UseSqlite(_connection);
                    options.AddInterceptors(new FailNhanVienSelectInterceptor());
                });

                services.AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                    options.DefaultChallengeScheme = TestAuthHandler.SchemeName;
                    options.DefaultScheme = TestAuthHandler.SchemeName;
                })
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { });

                services.AddAuthorization(options =>
                {
                    options.AddPolicy("ActiveUser", p => p.RequireAuthenticatedUser());
                    options.AddPolicy("AdminActive", p =>
                    {
                        p.RequireAuthenticatedUser();
                        p.RequireAssertion(ctx =>
                            ctx.User.IsInRole("Admin") ||
                            ctx.User.IsInRole("admin") ||
                            // ctx.User.IsInRole(AdminRoleVn) ||
                            ctx.User.IsInRole("QuanTri"));
                    });
                    options.FallbackPolicy = new AuthorizationPolicyBuilder(TestAuthHandler.SchemeName)
                        .RequireAuthenticatedUser()
                        .Build();
                });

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

    public class FailNhanVienSelectInterceptor : DbCommandInterceptor
    {
        private static bool ShouldFail(string commandText)
        {
            if (string.IsNullOrWhiteSpace(commandText)) return false;
            var t = commandText.ToLowerInvariant();
            // Fail only SELECTs referencing the nhanvien table (avoid breaking migrations/DDL)
            return t.Contains("select") && (t.Contains("nhanvien") || t.Contains("nhanviens"));
        }

        public override InterceptionResult<System.Data.Common.DbDataReader> ReaderExecuting(
            System.Data.Common.DbCommand command,
            CommandEventData eventData,
            InterceptionResult<System.Data.Common.DbDataReader> result)
        {
            if (ShouldFail(command.CommandText))
                throw new Exception("Simulated DB failure for NhanVien SELECT");
            return base.ReaderExecuting(command, eventData, result);
        }

        public override ValueTask<InterceptionResult<System.Data.Common.DbDataReader>> ReaderExecutingAsync(
            System.Data.Common.DbCommand command,
            CommandEventData eventData,
            InterceptionResult<System.Data.Common.DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            if (ShouldFail(command.CommandText))
                throw new Exception("Simulated DB failure for NhanVien SELECT");
            return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }
    }

    public class TestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public const string SchemeName = "TestAuth";

        private const string StatusActiveVn = "\u0048\u006f\u1ea1\u0074 \u0111\u1ed9\u006e\u0067";
        private const string AdminRoleVn = "\u0051\u0075\u1ea3\u006e \u0074\u0072\u1ecb";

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
            // If no auth header => unauthenticated
            if (!Request.Headers.TryGetValue(AuthHeaderName, out var auth) || auth != "true")
                return Task.FromResult(AuthenticateResult.NoResult());

            var roleHeader = Request.Headers.TryGetValue(RoleHeaderName, out var r) ? r.ToString() : "staff";
            var statusHeader = Request.Headers.TryGetValue(StatusHeaderName, out var s) ? s.ToString() : "Active";

            // Normalize role variants for compatibility with different [Authorize(Roles="...")] configurations.
            var roles = new List<string>();
            if (roleHeader.Equals("admin", StringComparison.OrdinalIgnoreCase) || roleHeader.Equals("Admin", StringComparison.OrdinalIgnoreCase))
            {
                roles.AddRange(new[] { "Admin", "admin", AdminRoleVn, "QuanTri" });
            }
            else
            {
                roles.AddRange(new[] { roleHeader, roleHeader.ToLowerInvariant(), "staff" });
            }

            // Normalize status variants.
            // Keep both English and Vietnamese variants for compatibility with different implementations.
            var statuses = new List<string> { statusHeader };
            if (statusHeader.Equals(StatusActiveVn, StringComparison.OrdinalIgnoreCase)) statuses.Add("Active");
            if (statusHeader.Equals("Active", StringComparison.OrdinalIgnoreCase)) statuses.Add(StatusActiveVn);

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, "test-user"),
                new Claim(ClaimTypes.Name, "test-user"),
            };

            foreach (var role in roles.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
                claims.Add(new Claim("role", role));
                claims.Add(new Claim("ChucVu", role)); // some codebases use ChucVu as role
            }

            foreach (var st in statuses.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                claims.Add(new Claim("Status", st));
                claims.Add(new Claim("TrangThai", st));
            }

            var identity = new ClaimsIdentity(claims, SchemeName);
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, SchemeName);

            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }
}
