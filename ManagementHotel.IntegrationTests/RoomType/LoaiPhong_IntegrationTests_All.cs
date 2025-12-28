using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using FluentAssertions;
using ManagementHotel.DTOs;
using ManagementHotel.DTOs.LoaiPhong;
using ManagementHotel.IntegrationTests.TestInfra;
using Xunit;

namespace ManagementHotel.IntegrationTests.RoomType;

public class LoaiPhong_IntegrationTests_All : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    private const string TestAuthHeaderName = "X-Test-Auth";
    private const string TestAuthHeaderValue = "1"; // MUST match TestAuthHandler

    public LoaiPhong_IntegrationTests_All(ApiFactory factory) => _factory = factory;

    private HttpClient AuthedClient()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHeaderName, TestAuthHeaderValue);
        return client;
    }

    private HttpClient UnauthedClient() => _factory.CreateClient();

    // NOTE: CreateDto default will generate a name if ten == null.
    // Use CreateDtoAllowNull() when you need TenLoaiPhong truly null.
    private static CreateLoaiPhongRequestDto CreateDto(string? ten = null, string? trangThai = "Hoạt động", int gia = 100000)
        => new()
        {
            TenLoaiPhong = ten ?? $"LP-{Guid.NewGuid():N}",
            MoTa = "Mô tả",
            TrangThai = trangThai,
            GiaTheoDem = gia
        };

    private static CreateLoaiPhongRequestDto CreateDtoAllowNull(string? ten, string? trangThai = "Hoạt động", int gia = 100000)
        => new()
        {
            TenLoaiPhong = ten, // keep null if provided null
            MoTa = "Mô tả",
            TrangThai = trangThai,
            GiaTheoDem = gia
        };

    private static UpdateLoaiPhongRequestDto UpdateDto(string? ten = null, string? trangThai = "Hoạt động", int gia = 120000)
        => new()
        {
            TenLoaiPhong = ten ?? $"LP-U-{Guid.NewGuid():N}",
            MoTa = "Mô tả update",
            TrangThai = trangThai,
            GiaTheoDem = gia
        };

    private async Task<LoaiPhongResponseDto[]> GetAllAsync(HttpClient client)
    {
        var resp = await client.GetAsync("/api/LoaiPhongs");
        resp.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await resp.Content.ReadFromJsonAsync<LoaiPhongResponseDto[]>();
        return body ?? Array.Empty<LoaiPhongResponseDto>();
    }

    private async Task<LoaiPhongResponseDto> CreateLoaiPhongAsync(HttpClient client, CreateLoaiPhongRequestDto dto)
    {
        var resp = await client.PostAsJsonAsync("/api/LoaiPhongs", dto);
        resp.StatusCode.Should().Be(HttpStatusCode.Created);

        var body = await resp.Content.ReadFromJsonAsync<LoaiPhongResponseDto>();
        body.Should().NotBeNull();
        return body!;
    }

    private async Task<LoaiPhongResponseDto> CreateLoaiPhong_AsAuthed(string ten, string trangThai = "Hoạt động", int gia = 100000)
    {
        var client = AuthedClient();
        return await CreateLoaiPhongAsync(client, CreateDto(ten, trangThai, gia));
    }

    private static string UniqueSoPhong() => $"F{Guid.NewGuid():N}".Substring(0, 10);

    // =========================================================
    // BR-RT-01 (IT-216 .. IT-220)
    // =========================================================

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-01")]
    [Trait("TC_ID", "IT-216")]
    public async Task IT_216_BR_RT_01_Load_DisplayUI_HappyPath_ReturnsSuccess()
    {
        var a = await CreateLoaiPhong_AsAuthed($"LP-A-{Guid.NewGuid():N}");
        var b = await CreateLoaiPhong_AsAuthed($"LP-B-{Guid.NewGuid():N}");

        var client = AuthedClient();
        var list = await GetAllAsync(client);

        list.Select(x => x.MaLoaiPhong).Should().Contain(new[] { a.MaLoaiPhong, b.MaLoaiPhong });
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-01")]
    [Trait("TC_ID", "IT-217")]
    public async Task IT_217_BR_RT_01_InvalidInput_Returns400()
    {
        var client = AuthedClient();
        var resp = await client.GetAsync("/api/LoaiPhongs/-1");

        // testcase expects invalid input => 400 (backend mismatch => keep fail for bug report)
        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-01")]
    [Trait("TC_ID", "IT-218")]
    public async Task IT_218_BR_RT_01_NotFound_Returns404()
    {
        var client = AuthedClient();
        var resp = await client.GetAsync("/api/LoaiPhongs/999999");
        resp.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-01")]
    [Trait("TC_ID", "IT-219")]
    public async Task IT_219_BR_RT_01_RollbackOnFailure_NoPersistence()
    {
        var a = await CreateLoaiPhong_AsAuthed($"LP-RB-A-{Guid.NewGuid():N}");
        var b = await CreateLoaiPhong_AsAuthed($"LP-RB-B-{Guid.NewGuid():N}");

        var client = AuthedClient();

        // Attempt to rename B to A (expected fail: duplicate)
        var respFail = await client.PutAsJsonAsync($"/api/LoaiPhongs/{b.MaLoaiPhong}",
            UpdateDto(ten: a.TenLoaiPhong, trangThai: b.TrangThai, gia: b.GiaTheoDem));

        respFail.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // Verify B unchanged
        var getB = await client.GetAsync($"/api/LoaiPhongs/{b.MaLoaiPhong}");
        getB.StatusCode.Should().Be(HttpStatusCode.OK);

        var bAfter = await getB.Content.ReadFromJsonAsync<LoaiPhongResponseDto>();
        bAfter.Should().NotBeNull();
        bAfter!.TenLoaiPhong.Should().Be(b.TenLoaiPhong);
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-01")]
    [Trait("TC_ID", "IT-220")]
    public async Task IT_220_BR_RT_01_Authorization_Enforced()
    {
        var client = UnauthedClient();
        var resp = await client.PostAsJsonAsync("/api/LoaiPhongs", CreateDto());

        (resp.StatusCode == HttpStatusCode.Unauthorized || resp.StatusCode == HttpStatusCode.Forbidden)
            .Should().BeTrue();
    }

    // =========================================================
    // BR-RT-02 (IT-221 .. IT-225) - Trim & validate name
    // (Aligned to RTM: Happy / Invalid / NotFound / Rollback / Auth)
    // =========================================================

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-02")]
    [Trait("TC_ID", "IT-221")]
    public async Task IT_221_BR_RT_02_Trim_Name_HappyPath_ReturnsSuccess()
    {
        var created = await CreateLoaiPhong_AsAuthed("  Deluxe  ");
        created.TenLoaiPhong.Should().Be("Deluxe"); // backend not trimming => fail => bug report
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-02")]
    [Trait("TC_ID", "IT-222")]
    public async Task IT_222_BR_RT_02_InvalidInput_Returns400_NoPersistence()
    {
        var client = AuthedClient();
        var nameProbe = $"LP-PROBE-REQ-{Guid.NewGuid():N}";

        // Invalid: TenLoaiPhong = null (required missing)
        var respFail = await client.PostAsJsonAsync("/api/LoaiPhongs",
            CreateDtoAllowNull(ten: null, trangThai: "Hoạt động", gia: 100000));

        respFail.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // Retry valid with new name to confirm system still works (optional sanity)
        var respOk = await client.PostAsJsonAsync("/api/LoaiPhongs", CreateDto(ten: nameProbe));
        respOk.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-02")]
    [Trait("TC_ID", "IT-223")]
    public async Task IT_223_BR_RT_02_NotFound_Returns404()
    {
        var client = AuthedClient();

        // Not found when updating a non-existing room type (aligned to RTM "Not found returns 404/false")
        var resp = await client.PutAsJsonAsync("/api/LoaiPhongs/999999",
            UpdateDto(ten: $"LP-NF-{Guid.NewGuid():N}", trangThai: "Hoạt động", gia: 100000));

        resp.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-02")]
    [Trait("TC_ID", "IT-224")]
    public async Task IT_224_BR_RT_02_RollbackOnFailure_NoPersistence()
    {
        var a = await CreateLoaiPhong_AsAuthed($"LP-TRIM-A-{Guid.NewGuid():N}");
        var b = await CreateLoaiPhong_AsAuthed($"LP-TRIM-B-{Guid.NewGuid():N}");

        var client = AuthedClient();

        // Attempt: update B name to A name (with extra spaces to exercise trim path if exists)
        var targetName = $"  {a.TenLoaiPhong}  ";
        var respFail = await client.PutAsJsonAsync($"/api/LoaiPhongs/{b.MaLoaiPhong}",
            UpdateDto(ten: targetName, trangThai: b.TrangThai, gia: b.GiaTheoDem));

        respFail.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // Verify B unchanged after failure
        var getB = await client.GetAsync($"/api/LoaiPhongs/{b.MaLoaiPhong}");
        getB.StatusCode.Should().Be(HttpStatusCode.OK);

        var bAfter = await getB.Content.ReadFromJsonAsync<LoaiPhongResponseDto>();
        bAfter.Should().NotBeNull();
        bAfter!.TenLoaiPhong.Should().Be(b.TenLoaiPhong);
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-02")]
    [Trait("TC_ID", "IT-225")]
    public async Task IT_225_BR_RT_02_Authorization_Enforced()
    {
        var client = UnauthedClient();
        var resp = await client.PostAsJsonAsync("/api/LoaiPhongs", CreateDto());

        (resp.StatusCode == HttpStatusCode.Unauthorized || resp.StatusCode == HttpStatusCode.Forbidden)
            .Should().BeTrue();
    }

    // =========================================================
    // BR-RT-03 (IT-226 .. IT-230) - Status allowed set
    // =========================================================

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-03")]
    [Trait("TC_ID", "IT-226")]
    public async Task IT_226_BR_RT_03_StatusAllowed_HappyPath_ReturnsSuccess()
    {
        var client = AuthedClient();
        var resp = await client.PostAsJsonAsync("/api/LoaiPhongs", CreateDto(trangThai: "Hoạt động"));
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-03")]
    [Trait("TC_ID", "IT-227")]
    public async Task IT_227_BR_RT_03_InvalidStatus_Rejected_Returns400()
    {
        var client = AuthedClient();
        var resp = await client.PostAsJsonAsync("/api/LoaiPhongs", CreateDto(trangThai: "INVALID_STATUS"));
        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-03")]
    [Trait("TC_ID", "IT-228")]
    public async Task IT_228_BR_RT_03_NotFound_Returns404()
    {
        var client = AuthedClient();
        var resp = await client.PutAsJsonAsync("/api/LoaiPhongs/999999", UpdateDto(trangThai: "Hoạt động"));
        resp.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-03")]
    [Trait("TC_ID", "IT-229")]
    public async Task IT_229_BR_RT_03_RollbackOnFailure_NoPersistence()
    {
        var lp = await CreateLoaiPhong_AsAuthed($"LP-ST-{Guid.NewGuid():N}", "Hoạt động", 100000);

        var client = AuthedClient();
        var respFail = await client.PutAsJsonAsync($"/api/LoaiPhongs/{lp.MaLoaiPhong}",
            UpdateDto(ten: lp.TenLoaiPhong, trangThai: "INVALID_STATUS", gia: lp.GiaTheoDem));

        respFail.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var get = await client.GetAsync($"/api/LoaiPhongs/{lp.MaLoaiPhong}");
        get.StatusCode.Should().Be(HttpStatusCode.OK);

        var after = await get.Content.ReadFromJsonAsync<LoaiPhongResponseDto>();
        after.Should().NotBeNull();
        after!.TrangThai.Should().Be(lp.TrangThai);
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-03")]
    [Trait("TC_ID", "IT-230")]
    public async Task IT_230_BR_RT_03_Authorization_Enforced()
    {
        var client = UnauthedClient();
        var resp = await client.PutAsJsonAsync("/api/LoaiPhongs/1", UpdateDto(trangThai: "Hoạt động"));

        (resp.StatusCode == HttpStatusCode.Unauthorized || resp.StatusCode == HttpStatusCode.Forbidden)
            .Should().BeTrue();
    }

    // =========================================================
    // BR-RT-04 (IT-231 .. IT-235) - Cross-module: create room depends on roomtype status
    // =========================================================

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-04")]
    [Trait("TC_ID", "IT-231")]
    public async Task IT_231_BR_RT_04_CreateRoom_WhenRoomTypeActive_Succeeds()
    {
        var lp = await CreateLoaiPhong_AsAuthed($"LP-ACT-{Guid.NewGuid():N}", "Hoạt động", 100000);

        var client = AuthedClient();
        var payload = new
        {
            SoPhong = UniqueSoPhong(),
            MaLoaiPhong = lp.MaLoaiPhong,
            TrangThai = "Trống",
            GhiChu = "test"
        };

        var resp = await client.PostAsJsonAsync("/api/Phongs", payload);
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-04")]
    [Trait("TC_ID", "IT-232")]
    public async Task IT_232_BR_RT_04_CreateRoom_WhenRoomTypeInactive_Rejected()
    {
        var lp = await CreateLoaiPhong_AsAuthed($"LP-INACT-{Guid.NewGuid():N}", "Ngưng hoạt động", 100000);

        var client = AuthedClient();
        var payload = new
        {
            SoPhong = UniqueSoPhong(),
            MaLoaiPhong = lp.MaLoaiPhong,
            TrangThai = "Trống",
            GhiChu = "test"
        };

        var resp = await client.PostAsJsonAsync("/api/Phongs", payload);
        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-04")]
    [Trait("TC_ID", "IT-233")]
    public async Task IT_233_BR_RT_04_CreateRoom_RoomTypeNotFound_Returns404()
    {
        var client = AuthedClient();
        var payload = new
        {
            SoPhong = UniqueSoPhong(),
            MaLoaiPhong = 999999,
            TrangThai = "Trống",
            GhiChu = "test"
        };

        var resp = await client.PostAsJsonAsync("/api/Phongs", payload);

        // testcase expects 404 (backend may return 400 => fail => bug report)
        resp.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-04")]
    [Trait("TC_ID", "IT-234")]
    public async Task IT_234_BR_RT_04_RollbackOnFailure_NoPersistence()
    {
        var lpInactive = await CreateLoaiPhong_AsAuthed($"LP-INACT-RB-{Guid.NewGuid():N}", "Ngưng hoạt động", 100000);
        var lpActive = await CreateLoaiPhong_AsAuthed($"LP-ACT-RB-{Guid.NewGuid():N}", "Hoạt động", 100000);

        var client = AuthedClient();
        var soPhong = UniqueSoPhong();

        var payloadFail = new { SoPhong = soPhong, MaLoaiPhong = lpInactive.MaLoaiPhong, TrangThai = "Trống", GhiChu = "test" };
        var respFail = await client.PostAsJsonAsync("/api/Phongs", payloadFail);
        respFail.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var payloadOk = new { SoPhong = soPhong, MaLoaiPhong = lpActive.MaLoaiPhong, TrangThai = "Trống", GhiChu = "test" };
        var respOk = await client.PostAsJsonAsync("/api/Phongs", payloadOk);
        respOk.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-04")]
    [Trait("TC_ID", "IT-235")]
    public async Task IT_235_BR_RT_04_Authorization_Enforced()
    {
        var client = UnauthedClient();
        var resp = await client.PostAsJsonAsync("/api/Phongs", new { SoPhong = "F101", MaLoaiPhong = 1, TrangThai = "Trống", GhiChu = "test" });

        (resp.StatusCode == HttpStatusCode.Unauthorized || resp.StatusCode == HttpStatusCode.Forbidden)
            .Should().BeTrue();
    }

    // =========================================================
    // BR-RT-05 (IT-236 .. IT-240) - Cannot set inactive if rooms not vacant
    // =========================================================

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-05")]
    [Trait("TC_ID", "IT-236")]
    public async Task IT_236_BR_RT_05_Inactivate_WhenRoomsVacant_Succeeds()
    {
        var lp = await CreateLoaiPhong_AsAuthed($"LP-RT05-{Guid.NewGuid():N}", "Hoạt động", 100000);

        var client = AuthedClient();

        // create a vacant room under this roomtype
        var payloadRoom = new { SoPhong = UniqueSoPhong(), MaLoaiPhong = lp.MaLoaiPhong, TrangThai = "Trống", GhiChu = "test" };
        (await client.PostAsJsonAsync("/api/Phongs", payloadRoom)).StatusCode.Should().Be(HttpStatusCode.Created);

        var resp = await client.PutAsJsonAsync($"/api/LoaiPhongs/{lp.MaLoaiPhong}",
            UpdateDto(ten: lp.TenLoaiPhong, trangThai: "Ngưng hoạt động", gia: lp.GiaTheoDem));

        resp.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-05")]
    [Trait("TC_ID", "IT-237")]
    public async Task IT_237_BR_RT_05_Inactivate_WhenRoomsNotVacant_Rejected()
    {
        var lp = await CreateLoaiPhong_AsAuthed($"LP-RT05-INUSE-{Guid.NewGuid():N}", "Hoạt động", 100000);

        var client = AuthedClient();

        // create a non-vacant room
        var payloadRoom = new { SoPhong = UniqueSoPhong(), MaLoaiPhong = lp.MaLoaiPhong, TrangThai = "Đang sử dụng", GhiChu = "test" };
        (await client.PostAsJsonAsync("/api/Phongs", payloadRoom)).StatusCode.Should().Be(HttpStatusCode.Created);

        var resp = await client.PutAsJsonAsync($"/api/LoaiPhongs/{lp.MaLoaiPhong}",
            UpdateDto(ten: lp.TenLoaiPhong, trangThai: "Ngưng hoạt động", gia: lp.GiaTheoDem));

        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-05")]
    [Trait("TC_ID", "IT-238")]
    public async Task IT_238_BR_RT_05_NotFound_Returns404()
    {
        var client = AuthedClient();
        var resp = await client.PutAsJsonAsync("/api/LoaiPhongs/999999", UpdateDto(trangThai: "Ngưng hoạt động"));
        resp.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-05")]
    [Trait("TC_ID", "IT-239")]
    public async Task IT_239_BR_RT_05_RollbackOnFailure_NoPersistence()
    {
        var lp = await CreateLoaiPhong_AsAuthed($"LP-RT05-RB-{Guid.NewGuid():N}", "Hoạt động", 100000);

        var client = AuthedClient();

        // make room not vacant
        var payloadRoom = new { SoPhong = UniqueSoPhong(), MaLoaiPhong = lp.MaLoaiPhong, TrangThai = "Đang sử dụng", GhiChu = "test" };
        (await client.PostAsJsonAsync("/api/Phongs", payloadRoom)).StatusCode.Should().Be(HttpStatusCode.Created);

        var respFail = await client.PutAsJsonAsync($"/api/LoaiPhongs/{lp.MaLoaiPhong}",
            UpdateDto(ten: lp.TenLoaiPhong, trangThai: "Ngưng hoạt động", gia: lp.GiaTheoDem));

        respFail.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var get = await client.GetAsync($"/api/LoaiPhongs/{lp.MaLoaiPhong}");
        get.StatusCode.Should().Be(HttpStatusCode.OK);

        var after = await get.Content.ReadFromJsonAsync<LoaiPhongResponseDto>();
        after.Should().NotBeNull();
        after!.TrangThai.Should().Be("Hoạt động");
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-05")]
    [Trait("TC_ID", "IT-240")]
    public async Task IT_240_BR_RT_05_Authorization_Enforced()
    {
        var client = UnauthedClient();
        var resp = await client.PutAsJsonAsync("/api/LoaiPhongs/1", UpdateDto(trangThai: "Ngưng hoạt động"));

        (resp.StatusCode == HttpStatusCode.Unauthorized || resp.StatusCode == HttpStatusCode.Forbidden)
            .Should().BeTrue();
    }

    // =========================================================
    // BR-RT-06 (IT-256) - Invalid input returns validation errors & no persistence
    // =========================================================

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-06")]
    [Trait("TC_ID", "IT-256")]
    public async Task IT_256_BR_RT_06_InvalidInput_NoPersistence_Returns400()
    {
        var client = AuthedClient();
        var nameProbe = $"LP-PROBE-{Guid.NewGuid():N}";

        // invalid: price <= 0 (per testcase)
        var respFail = await client.PostAsJsonAsync("/api/LoaiPhongs", CreateDto(ten: nameProbe, trangThai: "Hoạt động", gia: 0));
        respFail.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // retry valid same name => must succeed if previous did not persist
        var respOk = await client.PostAsJsonAsync("/api/LoaiPhongs", CreateDto(ten: nameProbe, trangThai: "Hoạt động", gia: 100000));
        respOk.StatusCode.Should().Be(HttpStatusCode.Created);
    }
}
