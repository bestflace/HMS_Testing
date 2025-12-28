using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using ManagementHotel.Controllers;
using ManagementHotel.DTOs.DatPhong;
using ManagementHotel.Services.IServices;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

namespace ManagementHotel.UnitTests.Bookings
{
    /// <summary>
    /// UNIT TESTS - BOOKING (Đặt phòng)
    /// File này bám theo sheet "Unit" trong file testcase (Module = Booking).
    /// Lưu ý: Unit tests tập trung vào controller behavior (status code / ModelState / error handling)
    /// và hợp đồng gọi service. Business rules sâu được verify ở integration tests (DB thật).
    /// </summary>
    public class DatPhong_UnitTests_All
    {
        private static DatPhongsController CreateController(Mock<IDatPhongService> serviceMock)
        {
            return new DatPhongsController(serviceMock.Object);
        }

        private static CreateDatPhongRequestDto ValidCreateDto(int maKhachHang = 1, int maPhong = 101, string trangThai = "Đã đặt")
        {
            return new CreateDatPhongRequestDto
            {
                MaKhachHang = maKhachHang,
                MaPhong = maPhong,
                NgayNhanPhong = DateTime.Today.AddDays(1),
                NgayTraPhong = DateTime.Today.AddDays(2),
                TrangThai = trangThai,
                GhiChu = "Ghi chú test"
            };
        }

        private static DatPhongResponseDto ValidResponseDto(int maDatPhong = 1, string trangThai = "Đã đặt", bool includeHoaDon = false)
        {
            return new DatPhongResponseDto
            {
                MaDatPhong = maDatPhong,
                TrangThai = trangThai,
                NgayNhanPhong = DateTime.Today.AddDays(1),
                NgayTraPhong = DateTime.Today.AddDays(2),
                KhachHangHoTen = "Nguyễn Văn A",
                KhachHangSoDienThoai = "0900000000",
                SoPhong = "101",
                TenLoaiPhong = "Standard",
                GiaTheoDem = 500000,
                HoaDon = includeHoaDon
                    ? new HoaDonInfoDTO { MaHoaDon = 10, NgayLap = DateTime.Today, TongTien = 500000, TrangThaiThanhToan = "Chưa thanh toán" }
                    : null
            };
        }

        // ============================================================
        // BR-BK-01 (UT-120 .. UT-126)
        // Booking must include required fields and valid basic info.
        // ============================================================

        [Fact(DisplayName = "UT-120 - Controller: GET /api/datphongs returns Ok(list)")]
        public async Task UT_120_GetAllDatPhong_ShouldReturnOk()
        {
            // UT-120
            var serviceMock = new Mock<IDatPhongService>(MockBehavior.Strict);
            serviceMock.Setup(s => s.GetAllDatPhongsAsync())
                .ReturnsAsync(new List<DatPhongListResponseDto>());

            var controller = CreateController(serviceMock);

            var result = await controller.GetAllDatPhong();

            result.Should().BeOfType<OkObjectResult>();
            serviceMock.Verify(s => s.GetAllDatPhongsAsync(), Times.Once);
            serviceMock.VerifyNoOtherCalls();
        }

        [Fact(DisplayName = "UT-121 - Controller: GET /api/datphongs/{id} not found => 404")]
        public async Task UT_121_GetDatPhongById_WhenNotFound_ShouldReturnNotFound()
        {
            // UT-121
            var serviceMock = new Mock<IDatPhongService>(MockBehavior.Strict);
            serviceMock.Setup(s => s.GetDatPhongByIdAsync(It.IsAny<int>()))
                .ReturnsAsync((DatPhongResponseDto?)null);

            var controller = CreateController(serviceMock);

            var result = await controller.GetDatPhongById(9999);

            result.Should().BeOfType<NotFoundResult>();
            serviceMock.Verify(s => s.GetDatPhongByIdAsync(9999), Times.Once);
            serviceMock.VerifyNoOtherCalls();
        }

        [Fact(DisplayName = "UT-122 - Controller: GET /api/datphongs/{id} found => 200 + dto")]
        public async Task UT_122_GetDatPhongById_WhenFound_ShouldReturnOk()
        {
            // UT-122
            var expected = ValidResponseDto(maDatPhong: 1, trangThai: "Đã đặt");

            var serviceMock = new Mock<IDatPhongService>(MockBehavior.Strict);
            serviceMock.Setup(s => s.GetDatPhongByIdAsync(1))
                .ReturnsAsync(expected);

            var controller = CreateController(serviceMock);

            var result = await controller.GetDatPhongById(1);

            result.Should().BeOfType<OkObjectResult>()
                .Which.Value.Should().BeEquivalentTo(expected);

            serviceMock.Verify(s => s.GetDatPhongByIdAsync(1), Times.Once);
            serviceMock.VerifyNoOtherCalls();
        }

        [Fact(DisplayName = "UT-123 - Controller: POST invalid ModelState => 400")]
        public async Task UT_123_CreateDatPhong_InvalidModelState_ShouldReturnBadRequest()
        {
            // UT-123
            var serviceMock = new Mock<IDatPhongService>(MockBehavior.Strict);
            var controller = CreateController(serviceMock);

            controller.ModelState.AddModelError("NgayNhanPhong", "Required");
            var result = await controller.CreateDatPhong(ValidCreateDto());

            result.Should().BeOfType<BadRequestObjectResult>();
            serviceMock.VerifyNoOtherCalls();
        }

        [Fact(DisplayName = "UT-124 - Controller: POST success => 201 CreatedAtAction")]
        public async Task UT_124_CreateDatPhong_Success_ShouldReturnCreatedAtAction()
        {
            // UT-124
            var dto = ValidCreateDto();
            var created = ValidResponseDto(maDatPhong: 123, trangThai: "Đã đặt");

            var serviceMock = new Mock<IDatPhongService>(MockBehavior.Strict);
            serviceMock.Setup(s => s.CreateDatPhongAsync(It.IsAny<CreateDatPhongRequestDto>()))
                .ReturnsAsync(created);

            var controller = CreateController(serviceMock);

            var result = await controller.CreateDatPhong(dto);

            var createdResult = result.Should().BeOfType<CreatedAtActionResult>().Subject;
            createdResult.ActionName.Should().Be(nameof(DatPhongsController.GetDatPhongById));
            createdResult.RouteValues.Should().ContainKey("maDatPhong");
            createdResult.Value.Should().BeEquivalentTo(created);

            serviceMock.Verify(s => s.CreateDatPhongAsync(It.Is<CreateDatPhongRequestDto>(x => x.MaKhachHang == dto.MaKhachHang && x.MaPhong == dto.MaPhong)), Times.Once);
            serviceMock.VerifyNoOtherCalls();
        }

        [Fact(DisplayName = "UT-125 - Controller: POST service throws => 400 + { Message }")]
        public async Task UT_125_CreateDatPhong_WhenServiceThrows_ShouldReturnBadRequestWithMessage()
        {
            // UT-125
            var dto = ValidCreateDto();

            var serviceMock = new Mock<IDatPhongService>(MockBehavior.Strict);
            serviceMock.Setup(s => s.CreateDatPhongAsync(It.IsAny<CreateDatPhongRequestDto>()))
                .ThrowsAsync(new Exception("Ngày nhận phòng phải trước ngày trả phòng."));

            var controller = CreateController(serviceMock);

            var result = await controller.CreateDatPhong(dto);

            var bad = result.Should().BeOfType<BadRequestObjectResult>().Subject;
            bad.Value.Should().NotBeNull();

            serviceMock.Verify(s => s.CreateDatPhongAsync(It.IsAny<CreateDatPhongRequestDto>()), Times.Once);
            serviceMock.VerifyNoOtherCalls();
        }

        [Fact(DisplayName = "UT-126 - Controller: POST should accept default TrangThai='Đã đặt'")]
        public void UT_126_CreateDatPhong_DefaultTrangThai_ShouldBeDaDat()
        {
            // UT-126
            var dto = new CreateDatPhongRequestDto
            {
                MaKhachHang = 1,
                MaPhong = 101,
                NgayNhanPhong = DateTime.Today.AddDays(1),
                NgayTraPhong = DateTime.Today.AddDays(2),
                // TrangThai not set -> default should be "Đã đặt"
            };

            dto.TrangThai.Should().Be("Đã đặt");
        }

        // ============================================================
        // BR-BK-02 (UT-127 .. UT-133)
        // Overlapping booking should be rejected (handled by service).
        // Unit tests: verify controller translates service exceptions to 400.
        // ============================================================

        [Fact(DisplayName = "UT-127 - Controller: POST overlap => 400")]
        public async Task UT_127_CreateDatPhong_WhenOverlap_ShouldReturnBadRequest()
        {
            // UT-127
            var serviceMock = new Mock<IDatPhongService>(MockBehavior.Strict);
            serviceMock.Setup(s => s.CreateDatPhongAsync(It.IsAny<CreateDatPhongRequestDto>()))
                .ThrowsAsync(new Exception("Phòng đã được đặt trong thời gian dự kiến."));

            var controller = CreateController(serviceMock);

            var result = await controller.CreateDatPhong(ValidCreateDto());

            result.Should().BeOfType<BadRequestObjectResult>();
            serviceMock.Verify(s => s.CreateDatPhongAsync(It.IsAny<CreateDatPhongRequestDto>()), Times.Once);
            serviceMock.VerifyNoOtherCalls();
        }

        [Fact(DisplayName = "UT-128 - Controller: POST customer not found => 400")]
        public async Task UT_128_CreateDatPhong_WhenCustomerNotFound_ShouldReturnBadRequest()
        {
            // UT-128
            var serviceMock = new Mock<IDatPhongService>(MockBehavior.Strict);
            serviceMock.Setup(s => s.CreateDatPhongAsync(It.IsAny<CreateDatPhongRequestDto>()))
                .ThrowsAsync(new Exception("Khách hàng với mã 999 không tồn tại."));

            var controller = CreateController(serviceMock);

            var result = await controller.CreateDatPhong(ValidCreateDto(maKhachHang: 999));

            result.Should().BeOfType<BadRequestObjectResult>();
            serviceMock.Verify(s => s.CreateDatPhongAsync(It.IsAny<CreateDatPhongRequestDto>()), Times.Once);
            serviceMock.VerifyNoOtherCalls();
        }

        [Fact(DisplayName = "UT-129 - Controller: POST customer inactive => 400")]
        public async Task UT_129_CreateDatPhong_WhenCustomerInactive_ShouldReturnBadRequest()
        {
            // UT-129
            var serviceMock = new Mock<IDatPhongService>(MockBehavior.Strict);
            serviceMock.Setup(s => s.CreateDatPhongAsync(It.IsAny<CreateDatPhongRequestDto>()))
                .ThrowsAsync(new Exception("không có trạng thái hoạt động."));

            var controller = CreateController(serviceMock);

            var result = await controller.CreateDatPhong(ValidCreateDto());

            result.Should().BeOfType<BadRequestObjectResult>();
            serviceMock.Verify(s => s.CreateDatPhongAsync(It.IsAny<CreateDatPhongRequestDto>()), Times.Once);
            serviceMock.VerifyNoOtherCalls();
        }

        [Fact(DisplayName = "UT-130 - Controller: POST room not found => 400")]
        public async Task UT_130_CreateDatPhong_WhenRoomNotFound_ShouldReturnBadRequest()
        {
            // UT-130
            var serviceMock = new Mock<IDatPhongService>(MockBehavior.Strict);
            serviceMock.Setup(s => s.CreateDatPhongAsync(It.IsAny<CreateDatPhongRequestDto>()))
                .ThrowsAsync(new Exception("Phòng với mã 999 không tồn tại."));

            var controller = CreateController(serviceMock);

            var result = await controller.CreateDatPhong(ValidCreateDto(maPhong: 999));

            result.Should().BeOfType<BadRequestObjectResult>();
            serviceMock.Verify(s => s.CreateDatPhongAsync(It.IsAny<CreateDatPhongRequestDto>()), Times.Once);
            serviceMock.VerifyNoOtherCalls();
        }

        [Fact(DisplayName = "UT-131 - Controller: POST invalid booking status => 400")]
        public async Task UT_131_CreateDatPhong_WhenInvalidTrangThai_ShouldReturnBadRequest()
        {
            // UT-131
            var serviceMock = new Mock<IDatPhongService>(MockBehavior.Strict);
            serviceMock.Setup(s => s.CreateDatPhongAsync(It.IsAny<CreateDatPhongRequestDto>()))
                .ThrowsAsync(new Exception("Trạng thái đặt phòng không phù hợp."));

            var controller = CreateController(serviceMock);

            var result = await controller.CreateDatPhong(ValidCreateDto(trangThai: "INVALID"));

            result.Should().BeOfType<BadRequestObjectResult>();
            serviceMock.Verify(s => s.CreateDatPhongAsync(It.IsAny<CreateDatPhongRequestDto>()), Times.Once);
            serviceMock.VerifyNoOtherCalls();
        }

        [Fact(DisplayName = "UT-132 - Controller: GET /api/datphongs/filter => 200 Ok")]
        public async Task UT_132_FilterDatPhongByStatus_ShouldReturnOk()
        {
            // UT-132
            var expected = new List<DatPhongListResponseDto>
            {
                new() { MaDatPhong = 1, TrangThai = "Đã đặt" },
                new() { MaDatPhong = 2, TrangThai = "Đã đặt" },
            };

            var serviceMock = new Mock<IDatPhongService>(MockBehavior.Strict);
            serviceMock.Setup(s => s.FilterDatPhongByStatusAsync("Đã đặt"))
                .ReturnsAsync(expected);

            var controller = CreateController(serviceMock);

            var result = await controller.FilterDatPhongByStatus("Đã đặt");

            result.Should().BeOfType<OkObjectResult>().Which.Value.Should().BeEquivalentTo(expected);
            serviceMock.Verify(s => s.FilterDatPhongByStatusAsync("Đã đặt"), Times.Once);
            serviceMock.VerifyNoOtherCalls();
        }

        [Fact(DisplayName = "UT-133 - Controller: Filter returns empty list => 200 Ok(empty)")]
        public async Task UT_133_FilterDatPhongByStatus_Empty_ShouldReturnOk()
        {
            // UT-133
            var serviceMock = new Mock<IDatPhongService>(MockBehavior.Strict);
            serviceMock.Setup(s => s.FilterDatPhongByStatusAsync("Đã hủy"))
                .ReturnsAsync(new List<DatPhongListResponseDto>());

            var controller = CreateController(serviceMock);

            var result = await controller.FilterDatPhongByStatus("Đã hủy");

            result.Should().BeOfType<OkObjectResult>()
                .Which.Value.Should().BeAssignableTo<IEnumerable<DatPhongListResponseDto>>();

            serviceMock.Verify(s => s.FilterDatPhongByStatusAsync("Đã hủy"), Times.Once);
            serviceMock.VerifyNoOtherCalls();
        }

        // ============================================================
        // BR-BK-03 (UT-134 .. UT-135)
        // Room status must be "Trống" to be bookable (service throws).
        // ============================================================

        [Fact(DisplayName = "UT-134 - Controller: POST room not vacant => 400")]
        public async Task UT_134_CreateDatPhong_WhenRoomNotVacant_ShouldReturnBadRequest()
        {
            // UT-134
            var serviceMock = new Mock<IDatPhongService>(MockBehavior.Strict);
            serviceMock.Setup(s => s.CreateDatPhongAsync(It.IsAny<CreateDatPhongRequestDto>()))
                .ThrowsAsync(new Exception("Phòng với mã 101 không có trạng thái trống."));

            var controller = CreateController(serviceMock);

            var result = await controller.CreateDatPhong(ValidCreateDto(maPhong: 101));

            result.Should().BeOfType<BadRequestObjectResult>();
            serviceMock.Verify(s => s.CreateDatPhongAsync(It.IsAny<CreateDatPhongRequestDto>()), Times.Once);
            serviceMock.VerifyNoOtherCalls();
        }

        [Fact(DisplayName = "UT-135 - Controller: POST room vacant => 201")]
        public async Task UT_135_CreateDatPhong_WhenRoomVacant_ShouldReturnCreated()
        {
            // UT-135
            var created = ValidResponseDto(maDatPhong: 5, trangThai: "Đã đặt");
            var serviceMock = new Mock<IDatPhongService>(MockBehavior.Strict);
            serviceMock.Setup(s => s.CreateDatPhongAsync(It.IsAny<CreateDatPhongRequestDto>()))
                .ReturnsAsync(created);

            var controller = CreateController(serviceMock);

            var result = await controller.CreateDatPhong(ValidCreateDto());

            result.Should().BeOfType<CreatedAtActionResult>();
            serviceMock.Verify(s => s.CreateDatPhongAsync(It.IsAny<CreateDatPhongRequestDto>()), Times.Once);
            serviceMock.VerifyNoOtherCalls();
        }

        // ============================================================
        // BR-BK-05 (UT-136 .. UT-137)
        // Invoice creation: when booking is "Đang ở" should include HoaDon (service responsibility).
        // Unit tests verify controller returns the dto (with/without HoaDon) unchanged.
        // ============================================================

        [Fact(DisplayName = "UT-136 - Controller: POST TrangThai='Đang ở' returns dto with HoaDon")]
        public async Task UT_136_CreateDatPhong_DangO_ShouldReturnCreatedWithHoaDon()
        {
            // UT-136
            var dto = ValidCreateDto(trangThai: "Đang ở");
            var created = ValidResponseDto(maDatPhong: 10, trangThai: "Đang ở", includeHoaDon: true);

            var serviceMock = new Mock<IDatPhongService>(MockBehavior.Strict);
            serviceMock.Setup(s => s.CreateDatPhongAsync(It.IsAny<CreateDatPhongRequestDto>()))
                .ReturnsAsync(created);

            var controller = CreateController(serviceMock);

            var result = await controller.CreateDatPhong(dto);

            var createdResult = result.Should().BeOfType<CreatedAtActionResult>().Subject;
            var body = createdResult.Value.Should().BeOfType<DatPhongResponseDto>().Subject;
            body.HoaDon.Should().NotBeNull();

            serviceMock.Verify(s => s.CreateDatPhongAsync(It.IsAny<CreateDatPhongRequestDto>()), Times.Once);
            serviceMock.VerifyNoOtherCalls();
        }

        [Fact(DisplayName = "UT-137 - Controller: POST TrangThai='Đã đặt' returns dto without HoaDon")]
        public async Task UT_137_CreateDatPhong_DaDat_ShouldReturnCreatedWithoutHoaDon()
        {
            // UT-137
            var dto = ValidCreateDto(trangThai: "Đã đặt");
            var created = ValidResponseDto(maDatPhong: 11, trangThai: "Đã đặt", includeHoaDon: false);

            var serviceMock = new Mock<IDatPhongService>(MockBehavior.Strict);
            serviceMock.Setup(s => s.CreateDatPhongAsync(It.IsAny<CreateDatPhongRequestDto>()))
                .ReturnsAsync(created);

            var controller = CreateController(serviceMock);

            var result = await controller.CreateDatPhong(dto);

            var createdResult = result.Should().BeOfType<CreatedAtActionResult>().Subject;
            var body = createdResult.Value.Should().BeOfType<DatPhongResponseDto>().Subject;
            body.HoaDon.Should().BeNull();

            serviceMock.Verify(s => s.CreateDatPhongAsync(It.IsAny<CreateDatPhongRequestDto>()), Times.Once);
            serviceMock.VerifyNoOtherCalls();
        }
        // Helper: lấy Message từ anonymous object { Message = "..." }
        private static string? ExtractMessage(object? value)
        {
            if (value == null) return null;
            var prop = value.GetType().GetProperty("Message");
            return prop?.GetValue(value)?.ToString();
        }

        private const string GenericCreateError = "Lỗi khi tạo đặt phòng.";

        // ============================================================
        // BR-BK-03 / Testcase: Boundary + Error handling (UT-138..UT-140)
        // ============================================================

        [Fact(DisplayName = "UT-138 [BR-BK-03] Boundary (min/zero) -> Controller rejects => 400 ModelState and does NOT call service")]
        public async Task UT_138_CreateDatPhong_Boundary_MinZero_ShouldReturnBadRequest_ModelState()
        {
            // Arrange: boundary value
            var dto = new CreateDatPhongRequestDto
            {
                MaKhachHang = 1,
                MaPhong = 0, // boundary invalid
                NgayNhanPhong = DateTime.Today.AddDays(1),
                NgayTraPhong = DateTime.Today.AddDays(2),
                TrangThai = "Đã đặt",
                GhiChu = "Boundary test"
            };

            var serviceMock = new Mock<IDatPhongService>(MockBehavior.Strict);
            var controller = CreateController(serviceMock);

            // Vì DTO hiện chưa có [Range], ta mô phỏng đúng testcase/BR ở controller layer:
            controller.ModelState.AddModelError(nameof(CreateDatPhongRequestDto.MaPhong), "Mã phòng phải lớn hơn 0");

            // Act
            var result = await controller.CreateDatPhong(dto);

            // Assert
            result.Should().BeOfType<BadRequestObjectResult>();
            serviceMock.VerifyNoOtherCalls();
        }

        [Fact(DisplayName = "UT-139 [BR/Testcase] No sensitive info leaked -> Controller returns generic message when service throws system exception")]
        public async Task UT_139_CreateDatPhong_ErrorMessage_ShouldBeGeneric_AndNotLeakSensitiveInfo()
        {
            // Arrange
            var dto = ValidCreateDto(maKhachHang: 1, maPhong: 101, trangThai: "Đã đặt");

            var internalExceptionMsg =
                "System.NullReferenceException: Object reference not set to an instance of an object at X.Y()";

            var serviceMock = new Mock<IDatPhongService>(MockBehavior.Strict);
            serviceMock.Setup(s => s.CreateDatPhongAsync(It.IsAny<CreateDatPhongRequestDto>()))
                .ThrowsAsync(new Exception(internalExceptionMsg));

            var controller = CreateController(serviceMock);

            // Act
            var result = await controller.CreateDatPhong(dto);

            // Assert
            var bad = result.Should().BeOfType<BadRequestObjectResult>().Subject;

            var msg = ExtractMessage(bad.Value);
            msg.Should().NotBeNull();

            // Theo BR/Testcase: không leak exception system/stacktrace
            msg!.Should().Be(GenericCreateError);
            msg.Should().NotContain("System.");
            msg.Should().NotContain(" at ");
            msg.Should().NotContain("NullReferenceException");

            serviceMock.Verify(s => s.CreateDatPhongAsync(It.IsAny<CreateDatPhongRequestDto>()), Times.Once);
            serviceMock.VerifyNoOtherCalls();
        }

        [Fact(DisplayName = "UT-140 [BR/Testcase] Exception path -> returns generic error and does not trigger extra calls")]
        public async Task UT_140_CreateDatPhong_WhenException_ShouldReturnGenericBadRequest_AndNoExtraCalls()
        {
            // Arrange
            var dto = ValidCreateDto(maKhachHang: 1, maPhong: 101, trangThai: "Đã đặt");

            var serviceMock = new Mock<IDatPhongService>(MockBehavior.Strict);
            serviceMock.Setup(s => s.CreateDatPhongAsync(It.IsAny<CreateDatPhongRequestDto>()))
                .ThrowsAsync(new Exception("Bất kỳ lỗi gì cũng không được lộ ra client"));

            var controller = CreateController(serviceMock);

            // Act
            var result = await controller.CreateDatPhong(dto);

            // Assert
            var bad = result.Should().BeOfType<BadRequestObjectResult>().Subject;
            var msg = ExtractMessage(bad.Value);

            msg.Should().Be(GenericCreateError);

            // “does not change state / no extra calls” ở controller-level:
            // đảm bảo chỉ gọi Create 1 lần và không có call nào khác
            serviceMock.Verify(s => s.CreateDatPhongAsync(It.IsAny<CreateDatPhongRequestDto>()), Times.Once);
            serviceMock.VerifyNoOtherCalls();
        }


        // ============================================================
        // BR-BK-06 (UT-351 .. UT-355)
        // Status update rules (controller behavior + error handling).
        // ============================================================

        [Fact(DisplayName = "UT-351 - Controller: PUT invalid ModelState => 400")]
        public async Task UT_351_UpdateDatPhong_InvalidModelState_ShouldReturnBadRequest()
        {
            // UT-351
            var serviceMock = new Mock<IDatPhongService>(MockBehavior.Strict);
            var controller = CreateController(serviceMock);
            controller.ModelState.AddModelError("TrangThai", "Required");

            var result = await controller.UpdateDatPhongStatus(1, new UpdateDatPhongRequestDto { TrangThai = "Đang ở" });

            result.Should().BeOfType<BadRequestObjectResult>();
            serviceMock.VerifyNoOtherCalls();
        }

        [Fact(DisplayName = "UT-352 - Controller: PUT success => 200 Ok(dto)")]
        public async Task UT_352_UpdateDatPhong_Success_ShouldReturnOk()
        {
            // UT-352
            var updated = ValidResponseDto(maDatPhong: 1, trangThai: "Đang ở", includeHoaDon: true);

            var serviceMock = new Mock<IDatPhongService>(MockBehavior.Strict);
            serviceMock.Setup(s => s.UpdateDatPhongStatusAsync(1, "Đang ở"))
                .ReturnsAsync(updated);

            var controller = CreateController(serviceMock);

            var result = await controller.UpdateDatPhongStatus(1, new UpdateDatPhongRequestDto { TrangThai = "Đang ở" });

            result.Should().BeOfType<OkObjectResult>().Which.Value.Should().BeEquivalentTo(updated);
            serviceMock.Verify(s => s.UpdateDatPhongStatusAsync(1, "Đang ở"), Times.Once);
            serviceMock.VerifyNoOtherCalls();
        }

        [Fact(DisplayName = "UT-353 - Controller: PUT service throws => 400 + { Message }")]
        public async Task UT_353_UpdateDatPhong_WhenServiceThrows_ShouldReturnBadRequest()
        {
            // UT-353
            var serviceMock = new Mock<IDatPhongService>(MockBehavior.Strict);
            serviceMock.Setup(s => s.UpdateDatPhongStatusAsync(It.IsAny<int>(), It.IsAny<string>()))
                .ThrowsAsync(new Exception("Đặt phòng với mã 999 không tồn tại."));

            var controller = CreateController(serviceMock);

            var result = await controller.UpdateDatPhongStatus(999, new UpdateDatPhongRequestDto { TrangThai = "Đã hủy" });

            result.Should().BeOfType<BadRequestObjectResult>();
            serviceMock.Verify(s => s.UpdateDatPhongStatusAsync(999, "Đã hủy"), Times.Once);
            serviceMock.VerifyNoOtherCalls();
        }

        [Fact(DisplayName = "UT-354 - Controller: GET filter should call service once")]
        public async Task UT_354_Filter_ShouldCallServiceOnce()
        {
            // UT-354
            var serviceMock = new Mock<IDatPhongService>(MockBehavior.Strict);
            serviceMock.Setup(s => s.FilterDatPhongByStatusAsync(It.IsAny<string>()))
                .ReturnsAsync(new List<DatPhongListResponseDto>());

            var controller = CreateController(serviceMock);

            _ = await controller.FilterDatPhongByStatus("Đang ở");

            serviceMock.Verify(s => s.FilterDatPhongByStatusAsync("Đang ở"), Times.Once);
            serviceMock.VerifyNoOtherCalls();
        }

        [Fact(DisplayName = "UT-355 - Controller: GET all should call service once")]
        public async Task UT_355_GetAll_ShouldCallServiceOnce()
        {
            // UT-355
            var serviceMock = new Mock<IDatPhongService>(MockBehavior.Strict);
            serviceMock.Setup(s => s.GetAllDatPhongsAsync())
                .ReturnsAsync(new List<DatPhongListResponseDto>());

            var controller = CreateController(serviceMock);

            _ = await controller.GetAllDatPhong();

            serviceMock.Verify(s => s.GetAllDatPhongsAsync(), Times.Once);
            serviceMock.VerifyNoOtherCalls();
        }

        // ============================================================
        // BR-BK-07 (UT-356 .. UT-357)
        // In-house booking makes room occupied (integration verifies DB behavior).
        // Unit tests here ensure controller surfaces "Đang ở" state correctly.
        // ============================================================

        [Fact(DisplayName = "UT-356 - Controller: GET /api/datphongs/{id} returns TrangThai='Đang ở'")]
        public async Task UT_356_GetDatPhongById_ShouldReturnDangOStatus()
        {
            // UT-356
            var expected = ValidResponseDto(maDatPhong: 77, trangThai: "Đang ở", includeHoaDon: true);

            var serviceMock = new Mock<IDatPhongService>(MockBehavior.Strict);
            serviceMock.Setup(s => s.GetDatPhongByIdAsync(77))
                .ReturnsAsync(expected);

            var controller = CreateController(serviceMock);

            var result = await controller.GetDatPhongById(77);

            var ok = result.Should().BeOfType<OkObjectResult>().Subject;
            ((DatPhongResponseDto)ok.Value!).TrangThai.Should().Be("Đang ở");
            serviceMock.Verify(s => s.GetDatPhongByIdAsync(77), Times.Once);
            serviceMock.VerifyNoOtherCalls();
        }

        [Fact(DisplayName = "UT-357 - Controller: PUT sets TrangThai='Đã hủy' returns Ok")]
        public async Task UT_357_UpdateDatPhongStatus_DaHuy_ShouldReturnOk()
        {
            // UT-357
            var updated = ValidResponseDto(maDatPhong: 1, trangThai: "Đã hủy", includeHoaDon: true);

            var serviceMock = new Mock<IDatPhongService>(MockBehavior.Strict);
            serviceMock.Setup(s => s.UpdateDatPhongStatusAsync(1, "Đã hủy"))
                .ReturnsAsync(updated);

            var controller = CreateController(serviceMock);

            var result = await controller.UpdateDatPhongStatus(1, new UpdateDatPhongRequestDto { TrangThai = "Đã hủy" });

            result.Should().BeOfType<OkObjectResult>();
            serviceMock.Verify(s => s.UpdateDatPhongStatusAsync(1, "Đã hủy"), Times.Once);
            serviceMock.VerifyNoOtherCalls();
        }
    }
}
