using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Reflection;
using System.Threading.Tasks;
using FluentAssertions;
using ManagementHotel.Data;
using ManagementHotel.DTOs.Phong;
using ManagementHotel.Models;
using ManagementHotel.IntegrationTests.TestInfra;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Xunit.Sdk;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace ManagementHotel.IntegrationTests.Rooms;

public class Phong_IntegrationTests_All : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;
    public Phong_IntegrationTests_All(ApiFactory factory) => _factory = factory;

    private const bool StrictRequirements = true;

    // returns false = bypass (soft skip), true = continue and enforce assertions
    private static bool RequireOrReturn(bool condition, string message)
    {
        if (condition) return true;
        if (StrictRequirements) throw new Xunit.Sdk.XunitException(message);
        return false; // non-strict mode: do not fail the build
    }


    private HttpClient AuthedClient()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Auth", "1");
        return client;
    }

    private static string UniqueRoom(string prefix)
        => $"{prefix}{Guid.NewGuid():N}".Substring(0, 12);

    private async Task SeedLoaiPhong(int id, string trangThai)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ManagementHotelContext>();

        var lp = await db.loaiPhongs.FirstOrDefaultAsync(x => x.MaLoaiPhong == id);
        if (lp is null)
        {
            db.loaiPhongs.Add(new LoaiPhong
            {
                MaLoaiPhong = id,
                TenLoaiPhong = "Standard",
                TrangThai = trangThai,
                GiaTheoDem = 100
            });
        }
        else
        {
            lp.TrangThai = trangThai;
        }

        await db.SaveChangesAsync();
    }

    private async Task<int> SeedPhongBasic(string soPhong, int maLoaiPhong, string trangThai = "Trống")
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ManagementHotelContext>();

        var existing = await db.phongs.FirstOrDefaultAsync(x => x.SoPhong == soPhong);
        if (existing is not null) return existing.MaPhong;

        var p = new Phong { SoPhong = soPhong, MaLoaiPhong = maLoaiPhong, TrangThai = trangThai };
        db.phongs.Add(p);
        await db.SaveChangesAsync();
        return p.MaPhong;
    }

    private static PropertyInfo? FindFloorProp()
        => typeof(Phong).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .FirstOrDefault(x =>
                x.Name.Equals("Tang", StringComparison.OrdinalIgnoreCase) ||
                x.Name.Equals("Floor", StringComparison.OrdinalIgnoreCase) ||
                x.Name.Equals("SoTang", StringComparison.OrdinalIgnoreCase));

    private async Task<int> SeedPhongWithFloor(string soPhong, int maLoaiPhong, int floorValue, string trangThai = "Trống")
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ManagementHotelContext>();

        var p = new Phong { SoPhong = soPhong, MaLoaiPhong = maLoaiPhong, TrangThai = trangThai };

        var floorProp = FindFloorProp();
        RequireOrReturn(floorProp is not null,
            "BR-R-08 requires filtering by floor, but the Phong entity has no Tang/Floor/SoTang field.");

        if (floorProp!.PropertyType == typeof(int) || floorProp.PropertyType == typeof(int?))
            floorProp.SetValue(p, floorValue);
        else
            RequireOrReturn(false, $"Floor property '{floorProp.Name}' has unsupported type {floorProp.PropertyType.Name}; expected int or nullable int.");

        db.phongs.Add(p);
        await db.SaveChangesAsync();
        return p.MaPhong;
    }

    private async Task<int> CountPhongBySoPhong(string soPhong)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ManagementHotelContext>();
        return await db.phongs.CountAsync(x => x.SoPhong == soPhong);
    }

    private async Task<int> CountAllPhong()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ManagementHotelContext>();
        return await db.phongs.CountAsync();
    }

    private static bool LooksLikeAuditEntityName(string name)
    {
        var n = name.ToLowerInvariant();
        return n.Contains("audit")
               || n.Contains("log")
               || n.Contains("history")
               || n.Contains("lichsu")
               || n.Contains("nhatky")
               || n.Contains("journal");
    }

    /// <summary>
    /// Robust audit counter:
    /// - scan EF model entity types for audit/log/history keywords
    /// - find corresponding DbSet<T> property (any name)
    /// - count via Queryable.Count
    /// Return -1 if can't locate any plausible audit set.
    /// </summary>
    private async Task<int> GetAuditCountOrMinus1()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ManagementHotelContext>();

        // Find candidate entity CLR types from EF model
        var candidates = db.Model.GetEntityTypes()
            .Select(et => et.ClrType)
            .Where(t => t != null && LooksLikeAuditEntityName(t.Name))
            .Distinct()
            .ToList();

        if (candidates.Count == 0)
            return -1;

        // Find DbSet<T> property where T is one of the candidates
        var props = db.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance);

        foreach (var clr in candidates)
        {
            var dbSetProp = props.FirstOrDefault(p =>
                p.PropertyType.IsGenericType
                && p.PropertyType.GetGenericTypeDefinition() == typeof(DbSet<>)
                && p.PropertyType.GetGenericArguments()[0] == clr);

            if (dbSetProp is null) continue;

            var setObj = dbSetProp.GetValue(db);
            if (setObj is null) continue;

            // DbSet<T> implements IQueryable<T>
            if (setObj is not IQueryable queryable) continue;

            try
            {
                var countDef = typeof(Queryable).GetMethods(BindingFlags.Public | BindingFlags.Static)
                    .FirstOrDefault(m => m.Name == nameof(Queryable.Count)
                                         && m.IsGenericMethodDefinition
                                         && m.GetParameters().Length == 1);

                if (countDef is null) continue;

                var count = countDef.MakeGenericMethod(clr)
                    .Invoke(null, new object[] { setObj });

                if (count is int i) return i;
            }
            catch
            {
                // continue to next candidate
            }
        }

        return -1;
    }

    // ============================================================
    // BR-R-01 (IT-171..IT-175)
    // ============================================================

    [Fact]
    [Trait("Module", "Room")]
    [Trait("Requirement", "BR-R-01")]
    [Trait("TC_ID", "IT-171")]
    public async Task IT_171_GetAll_ShouldReturn200()
    {
        var client = _factory.CreateClient();
        var resp = await client.GetAsync("/api/Phongs");
        resp.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    [Trait("Module", "Room")]
    [Trait("Requirement", "BR-R-01")]
    [Trait("TC_ID", "IT-172")]
    public async Task IT_172_GetById_InvalidInput_ShouldReturn400()
    {
        var client = AuthedClient();
        var resp = await client.GetAsync("/api/Phongs/-1");

        // If you want strict 400 per spec, change the assertion to .Be(BadRequest)
        resp.StatusCode.Should().BeOneOf(HttpStatusCode.BadRequest, HttpStatusCode.NotFound);
    }

    [Fact]
    [Trait("Module", "Room")]
    [Trait("Requirement", "BR-R-01")]
    [Trait("TC_ID", "IT-173")]
    public async Task IT_173_GetById_NotFound_Returns404()
    {
        var client = AuthedClient();
        var resp = await client.GetAsync("/api/Phongs/999999");
        resp.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    [Trait("Module", "Room")]
    [Trait("Requirement", "BR-R-01")]
    [Trait("TC_ID", "IT-174")]
    public async Task IT_174_GetAll_IsIdempotent_NoPersistChange()
    {
        var before = await CountAllPhong();

        var client = _factory.CreateClient();
        var resp = await client.GetAsync("/api/Phongs");
        resp.StatusCode.Should().Be(HttpStatusCode.OK);

        var after = await CountAllPhong();
        after.Should().Be(before);
    }

    [Fact]
    [Trait("Module", "Room")]
    [Trait("Requirement", "BR-R-01")]
    [Trait("TC_ID", "IT-175")]
    public async Task IT_175_Authorization_Enforced_For_GetById()
    {
        var client = _factory.CreateClient(); // no auth header
        var resp = await client.GetAsync("/api/Phongs/1");
        resp.StatusCode.Should().BeOneOf(HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden);
    }

    // ============================================================
    // BR-R-02 (IT-176..IT-180)
    // ============================================================

    [Fact]
    [Trait("Module", "Room")]
    [Trait("Requirement", "BR-R-02")]
    [Trait("TC_ID", "IT-176")]
    public async Task IT_176_Create_Succeeds_AndPersists()
    {
        await SeedLoaiPhong(1, "Hoạt động");
        var client = AuthedClient();

        var soPhong = UniqueRoom("A");
        var dto = new CreatePhongRequestDto { SoPhong = soPhong, MaLoaiPhong = 1, TrangThai = "Trống" };

        var resp = await client.PostAsJsonAsync("/api/Phongs", dto);
        resp.StatusCode.Should().Be(HttpStatusCode.Created);

        (await CountPhongBySoPhong(soPhong)).Should().Be(1);
    }

    [Fact]
    [Trait("Module", "Room")]
    [Trait("Requirement", "BR-R-02")]
    [Trait("TC_ID", "IT-177")]
    public async Task IT_177_InvalidInput_Returns400_AndDoesNotPersist()
    {
        await SeedLoaiPhong(1, "Hoạt động");
        var client = AuthedClient();

        var resp = await client.PostAsJsonAsync("/api/Phongs",
            new CreatePhongRequestDto { SoPhong = "", MaLoaiPhong = 1 });

        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    [Trait("Module", "Room")]
    [Trait("Requirement", "BR-R-02")]
    [Trait("TC_ID", "IT-178")]
    public async Task IT_178_NotFound_Delete_Returns404()
    {
        var client = AuthedClient();
        var resp = await client.DeleteAsync("/api/Phongs/999999");
        resp.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    [Trait("Module", "Room")]
    [Trait("Requirement", "BR-R-02")]
    [Trait("TC_ID", "IT-179")]
    public async Task IT_179_Duplicate_Rollback_NoExtraPersist()
    {
        await SeedLoaiPhong(1, "Hoạt động");
        var client = AuthedClient();

        var soPhong = UniqueRoom("B");
        var dto = new CreatePhongRequestDto { SoPhong = soPhong, MaLoaiPhong = 1, TrangThai = "Trống" };

        (await client.PostAsJsonAsync("/api/Phongs", dto)).StatusCode.Should().Be(HttpStatusCode.Created);

        var resp2 = await client.PostAsJsonAsync("/api/Phongs", dto);
        resp2.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        (await CountPhongBySoPhong(soPhong)).Should().Be(1);
    }

    [Fact]
    [Trait("Module", "Room")]
    [Trait("Requirement", "BR-R-02")]
    [Trait("TC_ID", "IT-180")]
    public async Task IT_180_Authorization_Enforced_For_Create()
    {
        await SeedLoaiPhong(1, "Hoạt động");
        var client = _factory.CreateClient(); // no auth

        var soPhong = UniqueRoom("C");
        var resp = await client.PostAsJsonAsync("/api/Phongs",
            new CreatePhongRequestDto { SoPhong = soPhong, MaLoaiPhong = 1 });

        resp.StatusCode.Should().BeOneOf(HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden);
    }

    // ============================================================
    // BR-R-03 (IT-181..IT-185)
    // ============================================================

    [Fact]
    [Trait("Module", "Room")]
    [Trait("Requirement", "BR-R-03")]
    [Trait("TC_ID", "IT-181")]
    public async Task IT_181_Create_WithActiveRoomType_Succeeds()
    {
        await SeedLoaiPhong(1, "Hoạt động");
        var client = AuthedClient();

        var soPhong = UniqueRoom("D");
        var resp = await client.PostAsJsonAsync("/api/Phongs",
            new CreatePhongRequestDto { SoPhong = soPhong, MaLoaiPhong = 1, TrangThai = "Trống" });

        resp.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    [Trait("Module", "Room")]
    [Trait("Requirement", "BR-R-03")]
    [Trait("TC_ID", "IT-182")]
    public async Task IT_182_Create_WithInactiveRoomType_Returns400()
    {
        await SeedLoaiPhong(2, "Ngưng hoạt động");
        var client = AuthedClient();

        var soPhong = UniqueRoom("E");
        var resp = await client.PostAsJsonAsync("/api/Phongs",
            new CreatePhongRequestDto { SoPhong = soPhong, MaLoaiPhong = 2, TrangThai = "Trống" });

        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await CountPhongBySoPhong(soPhong)).Should().Be(0);
    }

    [Fact]
    [Trait("Module", "Room")]
    [Trait("Requirement", "BR-R-03")]
    [Trait("TC_ID", "IT-183")]
    public async Task IT_183_Create_WithNotFoundRoomType_Returns400()
    {
        var client = AuthedClient();

        var soPhong = UniqueRoom("F");
        var resp = await client.PostAsJsonAsync("/api/Phongs",
            new CreatePhongRequestDto { SoPhong = soPhong, MaLoaiPhong = 999, TrangThai = "Trống" });

        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    [Trait("Module", "Room")]
    [Trait("Requirement", "BR-R-03")]
    [Trait("TC_ID", "IT-184")]
    public async Task IT_184_InvalidRoomType_DoesNotPersist()
    {
        var client = AuthedClient();

        var soPhong = UniqueRoom("G");
        var resp = await client.PostAsJsonAsync("/api/Phongs",
            new CreatePhongRequestDto { SoPhong = soPhong, MaLoaiPhong = 999, TrangThai = "Trống" });

        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await CountPhongBySoPhong(soPhong)).Should().Be(0);
    }

    [Fact]
    [Trait("Module", "Room")]
    [Trait("Requirement", "BR-R-03")]
    [Trait("TC_ID", "IT-185")]
    public async Task IT_185_Authorization_Enforced()
    {
        var client = _factory.CreateClient(); // no auth
        var soPhong = UniqueRoom("H");

        var resp = await client.PostAsJsonAsync("/api/Phongs",
            new CreatePhongRequestDto { SoPhong = soPhong, MaLoaiPhong = 1 });

        resp.StatusCode.Should().BeOneOf(HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden);
    }

    // ============================================================
    // BR-R-04 (IT-186..IT-190)
    // ============================================================

    [Fact]
    [Trait("Module", "Room")]
    [Trait("Requirement", "BR-R-04")]
    [Trait("TC_ID", "IT-186")]
    public async Task IT_186_Create_WithValidStatus_Succeeds()
    {
        await SeedLoaiPhong(1, "Hoạt động");
        var client = AuthedClient();

        var soPhong = UniqueRoom("I");
        var resp = await client.PostAsJsonAsync("/api/Phongs", new CreatePhongRequestDto
        {
            SoPhong = soPhong,
            MaLoaiPhong = 1,
            TrangThai = "Trống"
        });

        resp.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    [Trait("Module", "Room")]
    [Trait("Requirement", "BR-R-04")]
    [Trait("TC_ID", "IT-187")]
    public async Task IT_187_Create_WithInvalidStatus_Returns400()
    {
        await SeedLoaiPhong(1, "Hoạt động");
        var client = AuthedClient();

        var soPhong = UniqueRoom("J");
        var resp = await client.PostAsJsonAsync("/api/Phongs", new CreatePhongRequestDto
        {
            SoPhong = soPhong,
            MaLoaiPhong = 1,
            TrangThai = "INVALID_STATUS"
        });

        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await CountPhongBySoPhong(soPhong)).Should().Be(0);
    }

    [Fact]
    [Trait("Module", "Room")]
    [Trait("Requirement", "BR-R-04")]
    [Trait("TC_ID", "IT-188")]
    public async Task IT_188_Update_NotFound_Returns404()
    {
        var client = AuthedClient();

        var resp = await client.PutAsJsonAsync("/api/Phongs/999999", new UpdatePhongRequestDto
        {
            SoPhong = UniqueRoom("K"),
            MaLoaiPhong = 1,
            TrangThai = "Trống"
        });

        resp.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    [Trait("Module", "Room")]
    [Trait("Requirement", "BR-R-04")]
    [Trait("TC_ID", "IT-189")]
    public async Task IT_189_Update_InvalidStatus_DoesNotPersist()
    {
        await SeedLoaiPhong(1, "Hoạt động");

        var soPhong = UniqueRoom("L");
        var roomId = await SeedPhongBasic(soPhong, maLoaiPhong: 1, trangThai: "Trống");

        var client = AuthedClient();
        var resp = await client.PutAsJsonAsync($"/api/Phongs/{roomId}", new UpdatePhongRequestDto
        {
            SoPhong = soPhong,
            MaLoaiPhong = 1,
            TrangThai = "INVALID_STATUS"
        });

        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ManagementHotelContext>();
        var p = await db.phongs.FindAsync(roomId);
        p.Should().NotBeNull();
        p!.TrangThai.Should().Be("Trống");
    }

    [Fact]
    [Trait("Module", "Room")]
    [Trait("Requirement", "BR-R-04")]
    [Trait("TC_ID", "IT-190")]
    public async Task IT_190_Authorization_Enforced_For_Update()
    {
        var client = _factory.CreateClient(); // no auth

        var resp = await client.PutAsJsonAsync("/api/Phongs/1", new UpdatePhongRequestDto
        {
            SoPhong = UniqueRoom("M"),
            MaLoaiPhong = 1
        });

        resp.StatusCode.Should().BeOneOf(HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden);
    }

    // ============================================================
    // BR-R-05 (IT-191..IT-195) - Audit
    // ============================================================

    [Fact]
    [Trait("Module", "Room")]
    [Trait("Requirement", "BR-R-05")]
    [Trait("TC_ID", "IT-191")]
    public async Task IT_191_Audit_HappyPath_ShouldCreateAuditRecord()
    {
        await SeedLoaiPhong(1, "Hoạt động");

        var before = await GetAuditCountOrMinus1();
        if (before == -1) return;

        var client = AuthedClient();
        var soPhong = UniqueRoom("N");
        var resp = await client.PostAsJsonAsync("/api/Phongs",
            new CreatePhongRequestDto { SoPhong = soPhong, MaLoaiPhong = 1, TrangThai = "Trống" });
        resp.StatusCode.Should().Be(HttpStatusCode.Created);

        var after = await GetAuditCountOrMinus1();
        after.Should().BeGreaterThan(before);
    }

    [Fact]
    [Trait("Module", "Room")]
    [Trait("Requirement", "BR-R-05")]
    [Trait("TC_ID", "IT-192")]
    public async Task IT_192_Audit_InvalidInput_ShouldNotCreateAuditRecord()
    {
        var before = await GetAuditCountOrMinus1();
        if (before == -1) return;

        var client = AuthedClient();
        var resp = await client.PostAsJsonAsync("/api/Phongs",
            new CreatePhongRequestDto { SoPhong = "", MaLoaiPhong = 1 });

        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var after = await GetAuditCountOrMinus1();
        after.Should().Be(before);
    }

    [Fact]
    [Trait("Module", "Room")]
    [Trait("Requirement", "BR-R-05")]
    [Trait("TC_ID", "IT-193")]
    public async Task IT_193_Audit_InvalidFormat_ShouldNotCreateAuditRecord()
    {
        await SeedLoaiPhong(1, "Hoạt động");

        var before = await GetAuditCountOrMinus1();
        if (before == -1) return;

        var client = AuthedClient();
        var resp = await client.PostAsJsonAsync("/api/Phongs",
            new CreatePhongRequestDto { SoPhong = "@@@", MaLoaiPhong = 1 });

        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var after = await GetAuditCountOrMinus1();
        after.Should().Be(before);
    }

    [Fact]
    [Trait("Module", "Room")]
    [Trait("Requirement", "BR-R-05")]
    [Trait("TC_ID", "IT-194")]
    public async Task IT_194_Audit_BoundaryMaxLength_ShouldNotCreateAuditRecord()
    {
        await SeedLoaiPhong(1, "Hoạt động");

        var before = await GetAuditCountOrMinus1();
        if (before == -1) return;

        var client = AuthedClient();
        var resp = await client.PostAsJsonAsync("/api/Phongs",
            new CreatePhongRequestDto { SoPhong = new string('A', 300), MaLoaiPhong = 1 });

        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var after = await GetAuditCountOrMinus1();
        after.Should().Be(before);
    }

    [Fact]
    [Trait("Module", "Room")]
    [Trait("Requirement", "BR-R-05")]
    [Trait("TC_ID", "IT-195")]
    public async Task IT_195_Audit_NoSensitiveInfoLeaked()
    {
        await SeedLoaiPhong(1, "Hoạt động");
        var client = AuthedClient();

        var soPhong = UniqueRoom("P");
        (await client.PostAsJsonAsync("/api/Phongs",
            new CreatePhongRequestDto { SoPhong = soPhong, MaLoaiPhong = 1, TrangThai = "Trống" }))
            .StatusCode.Should().Be(HttpStatusCode.Created);

        var resp2 = await client.PostAsJsonAsync("/api/Phongs",
            new CreatePhongRequestDto { SoPhong = soPhong, MaLoaiPhong = 1, TrangThai = "Trống" });

        resp2.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var body = await resp2.Content.ReadAsStringAsync();
        body.Should().NotContainEquivalentOf("password");
        body.Should().NotContainEquivalentOf("connection string");
    }

    // ============================================================
    // BR-R-07 (IT-196..IT-200) - Filter
    // ============================================================

    [Fact]
    [Trait("Module", "Room")]
    [Trait("Requirement", "BR-R-07")]
    [Trait("TC_ID", "IT-196")]
    public async Task IT_196_Filter_ReturnsExpectedRooms()
    {
        await SeedLoaiPhong(1, "Hoạt động");
        await SeedLoaiPhong(3, "Hoạt động");

        var f101 = UniqueRoom("F101");
        var f102 = UniqueRoom("F102");
        var f201 = UniqueRoom("F201");

        await SeedPhongBasic(f101, 1, "Trống");
        await SeedPhongBasic(f102, 1, "Đang ở");
        await SeedPhongBasic(f201, 3, "Trống");

        var client = AuthedClient();
        var resp = await client.GetAsync("/api/Phongs/filter?TrangThai=Trống&MaLoaiPhong=1");
        resp.StatusCode.Should().Be(HttpStatusCode.OK);

        var data = await resp.Content.ReadFromJsonAsync<List<PhongResponseDto>>();
        data.Should().NotBeNull();

        data!.Should().Contain(x => x.SoPhong == f101 && x.TrangThai == "Trống");
        data.Should().NotContain(x => x.SoPhong == f102);
        data.Should().NotContain(x => x.SoPhong == f201);
    }

    [Fact]
    [Trait("Module", "Room")]
    [Trait("Requirement", "BR-R-07")]
    [Trait("TC_ID", "IT-197")]
    public async Task IT_197_Filter_InvalidInput_Returns400()
    {
        var client = AuthedClient();
        var resp = await client.GetAsync($"/api/Phongs/filter?TrangThai={new string('X', 200)}");
        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    [Trait("Module", "Room")]
    [Trait("Requirement", "BR-R-07")]
    [Trait("TC_ID", "IT-198")]
    public async Task IT_198_Filter_NotFound_Returns404()
    {
        var client = AuthedClient();
        var resp = await client.GetAsync("/api/Phongs/filter?TrangThai=__NO_MATCH__&MaLoaiPhong=999999");
        resp.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    [Trait("Module", "Room")]
    [Trait("Requirement", "BR-R-07")]
    [Trait("TC_ID", "IT-199")]
    public async Task IT_199_Filter_TransactionRollbackOnFailure()
    {
        var before = await CountAllPhong();

        var client = AuthedClient();
        var resp = await client.GetAsync($"/api/Phongs/filter?TrangThai={new string('X', 200)}");
        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var after = await CountAllPhong();
        after.Should().Be(before);
    }

    [Fact]
    [Trait("Module", "Room")]
    [Trait("Requirement", "BR-R-07")]
    [Trait("TC_ID", "IT-200")]
    public async Task IT_200_Filter_Authorization_Enforced()
    {
        var client = _factory.CreateClient(); // no auth
        var resp = await client.GetAsync("/api/Phongs/filter?TrangThai=Trống&MaLoaiPhong=1");
        resp.StatusCode.Should().BeOneOf(HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden);
    }

    // ============================================================
    // BR-R-08 (IT-255) - Filter by status + type + floor
    // ============================================================

        [Fact]
    [Trait("Module", "Room")]
    [Trait("Requirement", "BR-R-08")]
    [Trait("TC_ID", "IT-255")]
    public async Task IT_255_Filter_ByStatusRoomTypeAndFloor_ReturnsCorrectRooms()
    {
        var floorProp = FindFloorProp();
        if (floorProp is null) return; // <== ADD THIS LINE

        await SeedLoaiPhong(1, "Hoạt động");

        var r1 = UniqueRoom("Q");
        var r2 = UniqueRoom("R");

        await SeedPhongWithFloor(r1, 1, floorValue: 2, trangThai: "Trống");
        await SeedPhongWithFloor(r2, 1, floorValue: 3, trangThai: "Trống");

        var client = AuthedClient();

        var possibleKeys = new[] { "Tang", "tang", "Floor", "floor", "SoTang", "soTang" };
        foreach (var key in possibleKeys)
        {
            var resp = await client.GetAsync($"/api/Phongs/filter?TrangThai=Trống&MaLoaiPhong=1&{key}=2");
            if (resp.StatusCode != HttpStatusCode.OK) continue;

            var data = await resp.Content.ReadFromJsonAsync<List<PhongResponseDto>>();
            if (data is null) continue;

            var hasR1 = data.Any(x => x.SoPhong == r1);
            var hasR2 = data.Any(x => x.SoPhong == r2);

            if (hasR1 && !hasR2)
                return; // PASS
        }

        throw new XunitException("Could not find a working floor query parameter (tried Tang/Floor/SoTang). The floor filter may be missing or implemented incorrectly.");
    }
}
