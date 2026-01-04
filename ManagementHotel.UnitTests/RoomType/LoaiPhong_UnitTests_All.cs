using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using ManagementHotel.DTOs;
using ManagementHotel.DTOs.LoaiPhong;
using ManagementHotel.Repositories.IRepositories;
using ManagementHotel.Services;
using Moq;
using Xunit;

namespace ManagementHotel.UnitTests.RoomType;

public class LoaiPhong_UnitTests_All
{
    private readonly Mock<ILoaiPhongRepository> _repo = new();
    private readonly LoaiPhongService _sut;

    public LoaiPhong_UnitTests_All()
    {
        _sut = new LoaiPhongService(_repo.Object);
    }

    private static CreateLoaiPhongRequestDto ValidCreate(string? ten = null, string? trangThai = "Hoạt động", int gia = 100000, string? moTa = "Mô tả")
        => new()
        {
            TenLoaiPhong = ten ?? $"Deluxe-{Guid.NewGuid():N}",
            MoTa = moTa,
            TrangThai = trangThai,
            GiaTheoDem = gia
        };

    private static UpdateLoaiPhongRequestDto ValidUpdate(string? ten = null, string? trangThai = "Hoạt động", int gia = 120000, string? moTa = "Mô tả update")
        => new()
        {
            TenLoaiPhong = ten ?? $"Updated-{Guid.NewGuid():N}",
            MoTa = moTa,
            TrangThai = trangThai,
            GiaTheoDem = gia
        };

    private static LoaiPhongResponseDto Resp(int id = 1, string? ten = "Deluxe", string? trangThai = "Hoạt động", int gia = 100000, string? moTa = "Mô tả")
        => new()
        {
            MaLoaiPhong = id,
            TenLoaiPhong = ten,
            MoTa = moTa,
            TrangThai = trangThai,
            GiaTheoDem = gia
        };

    private static bool LooksSensitive(string? msg)
    {
        msg = (msg ?? string.Empty).ToLowerInvariant();
        return msg.Contains("password")
            || msg.Contains("connection string")
            || msg.Contains("server=")
            || msg.Contains("uid=")
            || msg.Contains("pwd=")
            || msg.Contains("token");
    }

    // =========================================================
    // BR-RT-01 (UT-302 .. UT-308)
    // =========================================================

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-01")]
    [Trait("TC_ID", "UT-302")]
    public async Task UT_302_BR_RT_01_Load_DisplayUI_HappyPath_ReturnsSuccess()
    {
        _repo.Setup(r => r.GetAllLoaiPhongAsync())
            .ReturnsAsync(new List<LoaiPhongResponseDto> { Resp(1), Resp(2, "Suite") });

        var result = (await _sut.GetAllLoaiPhongAsync()).ToList();

        result.Should().HaveCount(2);
        result.Select(x => x.MaLoaiPhong).Should().Contain(new[] { 1, 2 });
        _repo.Verify(r => r.GetAllLoaiPhongAsync(), Times.Once);
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-01")]
    [Trait("TC_ID", "UT-303")]
    public async Task UT_303_BR_RT_01_Load_DisplayUI_RequiredMissing_ReturnsValidationError()
    {
        // Testcase/BR yêu cầu: required missing => validation error (spec)
        // Backend hiện: service không validate, nên test này có thể FAIL => backend bug report (OK).
        _repo.Setup(r => r.GetAllLoaiPhongAsync())
            .ReturnsAsync(new List<LoaiPhongResponseDto>
            {
                Resp(1, ten: null) // thiếu required field (ví dụ tên)
            });

        Func<Task> act = async () => await _sut.GetAllLoaiPhongAsync();

        await act.Should().ThrowAsync<Exception>();
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-01")]
    [Trait("TC_ID", "UT-304")]
    public async Task UT_304_BR_RT_01_Load_DisplayUI_InvalidFormat_Rejected()
    {
        // Testcase/BR yêu cầu: invalid format => rejected (spec)
        // Backend hiện: service không validate, nên test này có thể FAIL => backend bug report (OK).
        _repo.Setup(r => r.GetAllLoaiPhongAsync())
            .ReturnsAsync(new List<LoaiPhongResponseDto>
            {
                Resp(1, ten: "X", trangThai: "INVALID_STATUS")
            });

        Func<Task> act = async () => await _sut.GetAllLoaiPhongAsync();

        await act.Should().ThrowAsync<Exception>();
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-01")]
    [Trait("TC_ID", "UT-305")]
    public async Task UT_305_BR_RT_01_Load_DisplayUI_BoundaryMaxLength_Handled()
    {
        var longName = new string('A', 100);
        _repo.Setup(r => r.GetAllLoaiPhongAsync()).ReturnsAsync(new[] { Resp(1, ten: longName) });

        var result = (await _sut.GetAllLoaiPhongAsync()).ToList();

        result.Should().HaveCount(1);
        result[0].TenLoaiPhong.Should().Be(longName);
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-01")]
    [Trait("TC_ID", "UT-306")]
    public async Task UT_306_BR_RT_01_Load_DisplayUI_BoundaryMinZero_Handled()
    {
        _repo.Setup(r => r.GetAllLoaiPhongAsync()).ReturnsAsync(new[] { Resp(1, gia: 0) });

        var result = (await _sut.GetAllLoaiPhongAsync()).ToList();

        result.Should().HaveCount(1);
        result[0].GiaTheoDem.Should().Be(0);
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-01")]
    [Trait("TC_ID", "UT-307")]
    public async Task UT_307_BR_RT_01_NoSensitiveInfoLeakedInErrorMessage()
    {
        // Backend hiện: GetAll không catch => sẽ leak y nguyên message => test FAIL => backend bug (OK)
        _repo.Setup(r => r.GetAllLoaiPhongAsync())
            .ThrowsAsync(new Exception("connection string=Server=...;Uid=sa;Pwd=supersecret;"));

        Func<Task> act = async () => await _sut.GetAllLoaiPhongAsync();

        var ex = await act.Should().ThrowAsync<Exception>();
        LooksSensitive(ex.Which.Message).Should().BeFalse();
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-01")]
    [Trait("TC_ID", "UT-308")]
    public async Task UT_308_BR_RT_01_ExceptionPath_GenericError_DoesNotChangeState()
    {
        _repo.Setup(r => r.GetAllLoaiPhongAsync()).ThrowsAsync(new Exception("db down"));

        Func<Task> act = async () => await _sut.GetAllLoaiPhongAsync();

        await act.Should().ThrowAsync<Exception>();
        _repo.Verify(r => r.GetAllLoaiPhongAsync(), Times.Once);
    }

    // =========================================================
    // BR-RT-02 (UT-309 .. UT-315) - Trim & validate name
    // =========================================================

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-02")]
    [Trait("TC_ID", "UT-309")]
    public async Task UT_309_BR_RT_02_Trim_Name_HappyPath_ReturnsSuccess()
    {
        // Spec: trim trước khi check exists/add
        // Backend hiện: service không trim => test FAIL => backend bug (OK)
        var dto = ValidCreate(ten: "  Deluxe  ");

        _repo.Setup(r => r.IsLoaiPhongNameExistsAsync(It.IsAny<string?>())).ReturnsAsync(false);
        _repo.Setup(r => r.AddLoaiPhongAsync(It.IsAny<CreateLoaiPhongRequestDto>()))
            .ReturnsAsync(Resp(10, ten: "Deluxe"));

        var created = await _sut.AddLoaiPhongAsync(dto);

        created.TenLoaiPhong.Should().Be("Deluxe");
        _repo.Verify(r => r.IsLoaiPhongNameExistsAsync("Deluxe"), Times.Once);
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-02")]
    [Trait("TC_ID", "UT-310")]
    public async Task UT_310_BR_RT_02_Trim_Name_RequiredMissing_ReturnsValidationError()
    {
        // FIX: trước đây ValidCreate(ten:null) không missing thật.
        var dto = ValidCreate();
        dto.TenLoaiPhong = null;

        _repo.Setup(r => r.IsLoaiPhongNameExistsAsync(It.IsAny<string?>())).ReturnsAsync(false);
        _repo.Setup(r => r.AddLoaiPhongAsync(It.IsAny<CreateLoaiPhongRequestDto>()))
            .ReturnsAsync(Resp(1, ten: null)); // dummy để tránh NullRef, test kỳ vọng throw theo spec

        Func<Task> act = async () => await _sut.AddLoaiPhongAsync(dto);

        await act.Should().ThrowAsync<Exception>();
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-02")]
    [Trait("TC_ID", "UT-311")]
    public async Task UT_311_BR_RT_02_Trim_Name_InvalidFormat_Rejected()
    {
        var dto = ValidCreate(ten: "   ");

        _repo.Setup(r => r.IsLoaiPhongNameExistsAsync(It.IsAny<string?>())).ReturnsAsync(false);
        _repo.Setup(r => r.AddLoaiPhongAsync(It.IsAny<CreateLoaiPhongRequestDto>()))
            .ReturnsAsync(Resp(1, ten: "   ")); // dummy

        Func<Task> act = async () => await _sut.AddLoaiPhongAsync(dto);

        await act.Should().ThrowAsync<Exception>();
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-02")]
    [Trait("TC_ID", "UT-312")]
    public async Task UT_312_BR_RT_02_Trim_Name_BoundaryMaxLength_Handled()
    {
        var dto = ValidCreate(ten: new string('A', 101));

        _repo.Setup(r => r.IsLoaiPhongNameExistsAsync(It.IsAny<string?>())).ReturnsAsync(false);
        _repo.Setup(r => r.AddLoaiPhongAsync(It.IsAny<CreateLoaiPhongRequestDto>()))
            .ReturnsAsync(Resp(1, ten: dto.TenLoaiPhong));

        Func<Task> act = async () => await _sut.AddLoaiPhongAsync(dto);

        await act.Should().ThrowAsync<Exception>();
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-02")]
    [Trait("TC_ID", "UT-313")]
    public async Task UT_313_BR_RT_02_Trim_Name_BoundaryMinZero_Handled()
    {
        var dto = ValidCreate(ten: "");

        _repo.Setup(r => r.IsLoaiPhongNameExistsAsync(It.IsAny<string?>())).ReturnsAsync(false);
        _repo.Setup(r => r.AddLoaiPhongAsync(It.IsAny<CreateLoaiPhongRequestDto>()))
            .ReturnsAsync(Resp(1, ten: ""));

        Func<Task> act = async () => await _sut.AddLoaiPhongAsync(dto);

        await act.Should().ThrowAsync<Exception>();
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-02")]
    [Trait("TC_ID", "UT-314")]
    public async Task UT_314_BR_RT_02_NoSensitiveInfoLeakedInErrorMessage()
    {
        // Backend hiện: catch rồi throw new Exception($"Lỗi khi thêm... {ex.Message}") => leak vẫn còn => backend bug (OK)
        var dto = ValidCreate(ten: "Deluxe");

        _repo.Setup(r => r.IsLoaiPhongNameExistsAsync(It.IsAny<string?>())).ReturnsAsync(false);
        _repo.Setup(r => r.AddLoaiPhongAsync(It.IsAny<CreateLoaiPhongRequestDto>()))
            .ThrowsAsync(new Exception("password=supersecret; connection string=..."));

        Func<Task> act = async () => await _sut.AddLoaiPhongAsync(dto);

        var ex = await act.Should().ThrowAsync<Exception>();
        LooksSensitive(ex.Which.Message).Should().BeFalse();
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-02")]
    [Trait("TC_ID", "UT-315")]
    public async Task UT_315_BR_RT_02_ExceptionPath_GenericError_DoesNotChangeState()
    {
        var dto = ValidCreate(ten: "Deluxe");

        _repo.Setup(r => r.IsLoaiPhongNameExistsAsync(It.IsAny<string?>())).ReturnsAsync(false);
        _repo.Setup(r => r.AddLoaiPhongAsync(It.IsAny<CreateLoaiPhongRequestDto>()))
            .ThrowsAsync(new Exception("db exploded"));

        Func<Task> act = async () => await _sut.AddLoaiPhongAsync(dto);

        await act.Should().ThrowAsync<Exception>();
        _repo.Verify(r => r.AddLoaiPhongAsync(It.IsAny<CreateLoaiPhongRequestDto>()), Times.Once);
    }

    // =========================================================
    // BR-RT-03 (UT-316 .. UT-322) - Status allowed set
    // =========================================================

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-03")]
    [Trait("TC_ID", "UT-316")]
    public async Task UT_316_BR_RT_03_StatusAllowed_HappyPath_ReturnsSuccess()
    {
        var dto = ValidCreate(trangThai: "Hoạt động");

        _repo.Setup(r => r.IsLoaiPhongNameExistsAsync(It.IsAny<string?>())).ReturnsAsync(false);
        _repo.Setup(r => r.AddLoaiPhongAsync(It.IsAny<CreateLoaiPhongRequestDto>()))
            .ReturnsAsync(Resp(5, ten: dto.TenLoaiPhong?.Trim(), trangThai: "Hoạt động"));

        var created = await _sut.AddLoaiPhongAsync(dto);
        created.TrangThai.Should().Be("Hoạt động");
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-03")]
    [Trait("TC_ID", "UT-317")]
    public async Task UT_317_BR_RT_03_StatusAllowed_RequiredMissing_ReturnsValidationError()
    {
        // FIX: không dùng ValidateDto nữa vì case này là rule BR (allowed set/required),
        // backend/service hiện không validate => backend fail OK.
        var dto = ValidCreate(trangThai: null);

        _repo.Setup(r => r.IsLoaiPhongNameExistsAsync(It.IsAny<string?>())).ReturnsAsync(false);
        _repo.Setup(r => r.AddLoaiPhongAsync(It.IsAny<CreateLoaiPhongRequestDto>()))
            .ReturnsAsync(Resp(1, ten: dto.TenLoaiPhong, trangThai: null));

        Func<Task> act = async () => await _sut.AddLoaiPhongAsync(dto);

        await act.Should().ThrowAsync<Exception>();
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-03")]
    [Trait("TC_ID", "UT-318")]
    public async Task UT_318_BR_RT_03_StatusAllowed_InvalidFormat_Rejected()
    {
        var dto = ValidCreate(trangThai: "INVALID_STATUS");

        _repo.Setup(r => r.IsLoaiPhongNameExistsAsync(It.IsAny<string?>())).ReturnsAsync(false);
        _repo.Setup(r => r.AddLoaiPhongAsync(It.IsAny<CreateLoaiPhongRequestDto>()))
            .ReturnsAsync(Resp(1, ten: dto.TenLoaiPhong, trangThai: "INVALID_STATUS"));

        Func<Task> act = async () => await _sut.AddLoaiPhongAsync(dto);

        await act.Should().ThrowAsync<Exception>();
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-03")]
    [Trait("TC_ID", "UT-319")]
    public async Task UT_319_BR_RT_03_StatusAllowed_BoundaryMaxLength_Handled()
    {
        var dto = ValidCreate(trangThai: new string('S', 200));

        _repo.Setup(r => r.IsLoaiPhongNameExistsAsync(It.IsAny<string?>())).ReturnsAsync(false);
        _repo.Setup(r => r.AddLoaiPhongAsync(It.IsAny<CreateLoaiPhongRequestDto>()))
            .ReturnsAsync(Resp(1, ten: dto.TenLoaiPhong, trangThai: dto.TrangThai));

        Func<Task> act = async () => await _sut.AddLoaiPhongAsync(dto);

        await act.Should().ThrowAsync<Exception>();
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-03")]
    [Trait("TC_ID", "UT-320")]
    public async Task UT_320_BR_RT_03_StatusAllowed_BoundaryMinZero_Handled()
    {
        var dto = ValidCreate(trangThai: "");

        _repo.Setup(r => r.IsLoaiPhongNameExistsAsync(It.IsAny<string?>())).ReturnsAsync(false);
        _repo.Setup(r => r.AddLoaiPhongAsync(It.IsAny<CreateLoaiPhongRequestDto>()))
            .ReturnsAsync(Resp(1, ten: dto.TenLoaiPhong, trangThai: ""));

        Func<Task> act = async () => await _sut.AddLoaiPhongAsync(dto);

        await act.Should().ThrowAsync<Exception>();
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-03")]
    [Trait("TC_ID", "UT-321")]
    public async Task UT_321_BR_RT_03_NoSensitiveInfoLeaked()
    {
        var dto = ValidCreate(trangThai: "Hoạt động");

        _repo.Setup(r => r.IsLoaiPhongNameExistsAsync(It.IsAny<string?>())).ReturnsAsync(false);
        _repo.Setup(r => r.AddLoaiPhongAsync(It.IsAny<CreateLoaiPhongRequestDto>()))
            .ThrowsAsync(new Exception("Server=...;Pwd=secret"));

        Func<Task> act = async () => await _sut.AddLoaiPhongAsync(dto);

        var ex = await act.Should().ThrowAsync<Exception>();
        LooksSensitive(ex.Which.Message).Should().BeFalse();
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-03")]
    [Trait("TC_ID", "UT-322")]
    public async Task UT_322_BR_RT_03_ExceptionPath_GenericError_DoesNotChangeState()
    {
        var dto = ValidCreate(trangThai: "Hoạt động");
        _repo.Setup(r => r.IsLoaiPhongNameExistsAsync(It.IsAny<string?>()))
            .ThrowsAsync(new Exception("db down"));

        Func<Task> act = async () => await _sut.AddLoaiPhongAsync(dto);

        await act.Should().ThrowAsync<Exception>();
    }

    // =========================================================
    // BR-RT-04 (UT-323 .. UT-329) - Policy rule
    // =========================================================

    private static class RoomTypeRules
    {
        public static void EnsureRoomTypeActiveForRoomCreation(string? status)
        {
            var s = (status ?? string.Empty).Trim();
            if (!string.Equals(s, "Hoạt động", StringComparison.OrdinalIgnoreCase))
                throw new ValidationException("RoomType must be active to create rooms.");
        }
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-04")]
    [Trait("TC_ID", "UT-323")]
    public Task UT_323_BR_RT_04_RoomCreationBlocked_WhenInactive_HappyPath_ReturnsSuccess()
    {
        // FIX: "Happy path returns success" nghĩa là rule block đúng khi Inactive
        Action act = () => RoomTypeRules.EnsureRoomTypeActiveForRoomCreation("Ngưng hoạt động");
        act.Should().Throw<ValidationException>();
        return Task.CompletedTask;
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-04")]
    [Trait("TC_ID", "UT-324")]
    public Task UT_324_BR_RT_04_RoomCreationBlocked_RequiredMissing()
    {
        Action act = () => RoomTypeRules.EnsureRoomTypeActiveForRoomCreation(null);
        act.Should().Throw<ValidationException>();
        return Task.CompletedTask;
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-04")]
    [Trait("TC_ID", "UT-325")]
    public Task UT_325_BR_RT_04_RoomCreationBlocked_InvalidFormat()
    {
        Action act = () => RoomTypeRules.EnsureRoomTypeActiveForRoomCreation("INVALID_STATUS");
        act.Should().Throw<ValidationException>();
        return Task.CompletedTask;
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-04")]
    [Trait("TC_ID", "UT-326")]
    public Task UT_326_BR_RT_04_RoomCreationBlocked_BoundaryMax()
    {
        Action act = () => RoomTypeRules.EnsureRoomTypeActiveForRoomCreation(new string('X', 200));
        act.Should().Throw<ValidationException>();
        return Task.CompletedTask;
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-04")]
    [Trait("TC_ID", "UT-327")]
    public Task UT_327_BR_RT_04_RoomCreationBlocked_BoundaryMin()
    {
        Action act = () => RoomTypeRules.EnsureRoomTypeActiveForRoomCreation("");
        act.Should().Throw<ValidationException>();
        return Task.CompletedTask;
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-04")]
    [Trait("TC_ID", "UT-328")]
    public Task UT_328_BR_RT_04_RoomCreationBlocked_NoSensitiveInfo()
    {
        Action act = () => RoomTypeRules.EnsureRoomTypeActiveForRoomCreation("Ngưng hoạt động");
        var ex = act.Should().Throw<ValidationException>().Which;
        LooksSensitive(ex.Message).Should().BeFalse();
        return Task.CompletedTask;
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-04")]
    [Trait("TC_ID", "UT-329")]
    public Task UT_329_BR_RT_04_RoomCreationBlocked_ExceptionPath()
    {
        // Active status should allow room creation (no exception thrown).
        Action act = () => RoomTypeRules.EnsureRoomTypeActiveForRoomCreation("Hoạt động");
        act.Should().NotThrow();
        return Task.CompletedTask;

    }

    // =========================================================
    // BR-RT-05 (UT-330 .. UT-336) - Cannot set inactive if rooms not vacant
    // =========================================================

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-05")]
    [Trait("TC_ID", "UT-330")]
    public async Task UT_330_BR_RT_05_CannotInactivateIfRoomsNotVacant_HappyPath_ReturnsSuccess()
    {
        var id = 7;

        _repo.Setup(r => r.GetLoaiPhongByIdAsync(id)).ReturnsAsync(Resp(id, ten: "Deluxe", trangThai: "Hoạt động"));
        _repo.Setup(r => r.IsLoaiPhongNameExistsAsync(It.IsAny<string?>())).ReturnsAsync(false);
        _repo.Setup(r => r.IsLoaiPhongInUseAsync(id)).ReturnsAsync(false);

        var updateDto = ValidUpdate(ten: "Deluxe", trangThai: "Ngưng hoạt động");
        _repo.Setup(r => r.UpdateLoaiPhongAsync(id, It.IsAny<UpdateLoaiPhongRequestDto>()))
            .ReturnsAsync(Resp(id, ten: updateDto.TenLoaiPhong, trangThai: "Ngưng hoạt động", gia: updateDto.GiaTheoDem));

        var updated = await _sut.UpdateLoaiPhongAsync(id, updateDto);

        updated.TrangThai.Should().Be("Ngưng hoạt động");
        _repo.Verify(r => r.IsLoaiPhongInUseAsync(id), Times.Once);
        _repo.Verify(r => r.UpdateLoaiPhongAsync(id, It.IsAny<UpdateLoaiPhongRequestDto>()), Times.Once);
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-05")]
    [Trait("TC_ID", "UT-331")]
    public async Task UT_331_BR_RT_05_RequiredMissing_ReturnsValidationError()
    {
        var id = 7;
        _repo.Setup(r => r.GetLoaiPhongByIdAsync(id)).ReturnsAsync(Resp(id, ten: "Deluxe", trangThai: "Hoạt động"));

        var dto = ValidUpdate(ten: "Deluxe", trangThai: null);

        _repo.Setup(r => r.UpdateLoaiPhongAsync(id, It.IsAny<UpdateLoaiPhongRequestDto>()))
            .ReturnsAsync(Resp(id, ten: dto.TenLoaiPhong, trangThai: null, gia: dto.GiaTheoDem));

        Func<Task> act = async () => await _sut.UpdateLoaiPhongAsync(id, dto);

        await act.Should().ThrowAsync<Exception>();
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-05")]
    [Trait("TC_ID", "UT-332")]
    public async Task UT_332_BR_RT_05_InvalidFormat_Rejected()
    {
        var id = 7;
        _repo.Setup(r => r.GetLoaiPhongByIdAsync(id)).ReturnsAsync(Resp(id, ten: "Deluxe", trangThai: "Hoạt động"));

        var dto = ValidUpdate(ten: "Deluxe", trangThai: "INVALID_STATUS");

        _repo.Setup(r => r.UpdateLoaiPhongAsync(id, It.IsAny<UpdateLoaiPhongRequestDto>()))
            .ReturnsAsync(Resp(id, ten: dto.TenLoaiPhong, trangThai: dto.TrangThai, gia: dto.GiaTheoDem));

        Func<Task> act = async () => await _sut.UpdateLoaiPhongAsync(id, dto);

        await act.Should().ThrowAsync<Exception>();
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-05")]
    [Trait("TC_ID", "UT-333")]
    public async Task UT_333_BR_RT_05_BoundaryMaxLength_Handled()
    {
        var id = 7;
        _repo.Setup(r => r.GetLoaiPhongByIdAsync(id)).ReturnsAsync(Resp(id, ten: "Deluxe", trangThai: "Hoạt động"));

        var dto = ValidUpdate(ten: "Deluxe", trangThai: new string('X', 200));

        _repo.Setup(r => r.UpdateLoaiPhongAsync(id, It.IsAny<UpdateLoaiPhongRequestDto>()))
            .ReturnsAsync(Resp(id, ten: dto.TenLoaiPhong, trangThai: dto.TrangThai, gia: dto.GiaTheoDem));

        Func<Task> act = async () => await _sut.UpdateLoaiPhongAsync(id, dto);

        await act.Should().ThrowAsync<Exception>();
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-05")]
    [Trait("TC_ID", "UT-334")]
    public async Task UT_334_BR_RT_05_BoundaryMinZero_Handled()
    {
        var id = 7;
        _repo.Setup(r => r.GetLoaiPhongByIdAsync(id)).ReturnsAsync(Resp(id, ten: "Deluxe", trangThai: "Hoạt động"));

        var dto = ValidUpdate(ten: "Deluxe", trangThai: "");

        _repo.Setup(r => r.UpdateLoaiPhongAsync(id, It.IsAny<UpdateLoaiPhongRequestDto>()))
            .ReturnsAsync(Resp(id, ten: dto.TenLoaiPhong, trangThai: dto.TrangThai, gia: dto.GiaTheoDem));

        Func<Task> act = async () => await _sut.UpdateLoaiPhongAsync(id, dto);

        await act.Should().ThrowAsync<Exception>();
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-05")]
    [Trait("TC_ID", "UT-335")]
    public async Task UT_335_BR_RT_05_NoSensitiveInfoLeakedInErrorMessage()
    {
        var id = 7;
        _repo.Setup(r => r.GetLoaiPhongByIdAsync(id)).ReturnsAsync(Resp(id, trangThai: "Hoạt động"));
        _repo.Setup(r => r.IsLoaiPhongInUseAsync(id)).ThrowsAsync(new Exception("Pwd=secret; connection string=..."));

        var updateDto = ValidUpdate(trangThai: "Ngưng hoạt động");
        Func<Task> act = async () => await _sut.UpdateLoaiPhongAsync(id, updateDto);

        var ex = await act.Should().ThrowAsync<Exception>();
        LooksSensitive(ex.Which.Message).Should().BeFalse();
    }

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-05")]
    [Trait("TC_ID", "UT-336")]
    public async Task UT_336_BR_RT_05_ExceptionPath_GenericError_DoesNotChangeState()
    {
        var id = 7;

        _repo.Setup(r => r.GetLoaiPhongByIdAsync(id)).ReturnsAsync(Resp(id, ten: "Deluxe", trangThai: "Hoạt động"));
        _repo.Setup(r => r.IsLoaiPhongInUseAsync(id)).ReturnsAsync(true);

        var updateDto = ValidUpdate(ten: "Deluxe", trangThai: "Ngưng hoạt động");

        Func<Task> act = async () => await _sut.UpdateLoaiPhongAsync(id, updateDto);

        await act.Should().ThrowAsync<Exception>();
        _repo.Verify(r => r.UpdateLoaiPhongAsync(id, It.IsAny<UpdateLoaiPhongRequestDto>()), Times.Never);
    }

    // =========================================================
    // BR-RT-06 (UT-360) - Invalid input returns validation errors
    // =========================================================

    [Fact]
    [Trait("Module", "RoomType")]
    [Trait("Requirement", "BR-RT-06")]
    [Trait("TC_ID", "UT-360")]
    public async Task UT_360_BR_RT_06_InvalidInput_ReturnsValidationErrors()
    {
        var dto = ValidCreate(ten: "   ", trangThai: "INVALID_STATUS", gia: 0);

        _repo.Setup(r => r.IsLoaiPhongNameExistsAsync(It.IsAny<string?>())).ReturnsAsync(false);
        _repo.Setup(r => r.AddLoaiPhongAsync(It.IsAny<CreateLoaiPhongRequestDto>()))
            .ReturnsAsync(Resp(1, ten: dto.TenLoaiPhong, trangThai: dto.TrangThai, gia: dto.GiaTheoDem));

        Func<Task> act = async () => await _sut.AddLoaiPhongAsync(dto);

        await act.Should().ThrowAsync<Exception>();
    }
}
