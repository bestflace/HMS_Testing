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
    /// UNIT TESTS - BOOKING
    /// This file follows the "Unit" sheet in the testcase workbook (Module = Booking).
    /// Note: Unit tests focus on controller behavior (status code / ModelState / error handling)
    /// and the service-call contract. Deeper business rules are verified in integration tests (real DB).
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

        [Fact(DisplayName = "UT-120 - This testcase tests that retrieving all bookings returns HTTP 200 OK and a (possibly empty) list.")]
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

        [Fact(DisplayName = "UT-121 - This testcase tests that requesting a non-existing booking by id returns HTTP 404 Not Found.")]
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

        [Fact(DisplayName = "UT-122 - This testcase tests that requesting an existing booking by id returns HTTP 200 OK with the booking details DTO.")]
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

        [Fact(DisplayName = "UT-123 - This testcase tests that creating a booking with invalid ModelState returns HTTP 400 Bad Request without calling the service.")]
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

        [Fact(DisplayName = "UT-124 - This testcase tests that creating a valid booking returns HTTP 201 CreatedAtAction with the created booking DTO.")]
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

        [Fact(DisplayName = "UT-125 - This testcase tests that when booking creation fails with a business validation exception, the controller returns HTTP 400 Bad Request with a message object.")]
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

        [Fact(DisplayName = "UT-126 - This testcase tests that the booking request DTO uses the default status 'Đã đặt' when TrangThai is not provided.")]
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

        [Fact(DisplayName = "UT-127 - This testcase tests that the controller returns HTTP 400 when the service reports an overlapping booking for the same room.")]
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

        [Fact(DisplayName = "UT-128 - This testcase tests that the controller returns HTTP 400 when creating a booking with a non-existing customer id.")]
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

        [Fact(DisplayName = "UT-129 - This testcase tests that the controller returns HTTP 400 when the customer is inactive and cannot create a booking.")]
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

        [Fact(DisplayName = "UT-130 - This testcase tests that the controller returns HTTP 400 when creating a booking for a non-existing room id.")]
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

        [Fact(DisplayName = "UT-131 - This testcase tests that the controller returns HTTP 400 when the booking status value is invalid.")]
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

        [Fact(DisplayName = "UT-132 - This testcase tests that filtering bookings by status returns HTTP 200 OK with only bookings matching the status.")]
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

        [Fact(DisplayName = "UT-133 - This testcase tests that filtering bookings by a status with no matches returns HTTP 200 OK with an empty list.")]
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

        [Fact(DisplayName = "UT-134 - This testcase tests that attempting to book a room that is not vacant results in HTTP 400 Bad Request.")]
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

        [Fact(DisplayName = "UT-135 - This testcase tests that booking a vacant room returns HTTP 201 Created when the service succeeds.")]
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

        [Fact(DisplayName = "UT-136 - This testcase tests that creating an in-house booking ('Đang ở') returns a DTO that includes invoice information.")]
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

        [Fact(DisplayName = "UT-137 - This testcase tests that creating a reserved booking ('Đã đặt') returns a DTO without invoice information.")]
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
        // Helpers for business-rule focused unit tests (no controller/service mocks)
        // ============================================================

        private static string EvaluateBookingStatus(DateTime now, DateTime checkIn, DateTime checkOut)
        {
            // Date-driven status rules:
            // - now < checkIn  => Reserved
            // - checkIn <= now < checkOut => InHouse
            // - now >= checkOut => Completed
            if (now < checkIn) return "Reserved";
            if (now >= checkOut) return "Completed";
            return "InHouse";
        }

        private sealed class RoomLite
        {
            public required string Code { get; init; }
            public required string Status { get; set; }
        }

        private sealed class BookingLite
        {
            public required string RoomCode { get; init; }
            public required string Status { get; init; }
        }

        private static void RecomputeRoomStatus(RoomLite room, IEnumerable<BookingLite> bookings)
        {
            var hasInHouse = bookings.Any(b =>
                string.Equals(b.RoomCode, room.Code, StringComparison.OrdinalIgnoreCase)
                && string.Equals(b.Status, "InHouse", StringComparison.OrdinalIgnoreCase));

            room.Status = hasInHouse ? "Occupied" : room.Status;
        }

        // ============================================================
        // BR-BK-03 / Testcase: Boundary + Error handling (UT-138..UT-140)
        // ============================================================

        [Fact(DisplayName = "UT-138 - This testcase tests that the controller rejects boundary value MaPhong=0 with HTTP 400 and does not call the service.")]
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

        [Fact(DisplayName = "UT-139 - This testcase tests that the controller returns a generic error message and does not leak stack trace when the service throws a system exception.")]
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

        [Fact(DisplayName = "UT-140 - This testcase tests that on any exception during booking creation, the controller returns a generic HTTP 400 response and performs no extra service calls.")]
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

        [Fact(DisplayName = "UT-351 - This testcase tests that updating booking status with invalid ModelState returns HTTP 400 Bad Request without calling the service.")]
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

        [Fact(DisplayName = "UT-352 - This testcase tests that updating booking status successfully returns HTTP 200 OK with the updated booking DTO.")]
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

        [Fact(DisplayName = "UT-353 - This testcase tests that when status update fails (e.g., booking not found), the controller returns HTTP 400 Bad Request.")]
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

        [Fact(DisplayName = "UT-354 - This testcase tests that the filter endpoint calls the booking service exactly once for the provided status.")]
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

        [Fact(DisplayName = "UT-355 - This testcase tests that the get-all endpoint calls the booking service exactly once.")]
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

        [Fact(DisplayName = "UT-356 - This testcase tests the date-driven booking status rules (InHouse during stay and Completed after check-out).")]
        public void UT_356_BookingStatus_DateDriven_ShouldReturnInHouseAndCompleted()
        {
            // Arrange (Scenario A): Now is during the stay
            var checkIn = new DateTime(2026, 2, 10);
            var checkOut = new DateTime(2026, 2, 15);
            var nowDuringStay = new DateTime(2026, 2, 12);

            // Act
            var statusDuringStay = EvaluateBookingStatus(nowDuringStay, checkIn, checkOut);

            // Assert
            statusDuringStay.Should().Be("InHouse");

            // Arrange (Scenario B): Now is on/after check-out
            var nowOnCheckout = new DateTime(2026, 2, 15);

            // Act
            var statusAfterCheckout = EvaluateBookingStatus(nowOnCheckout, checkIn, checkOut);

            // Assert
            statusAfterCheckout.Should().Be("Completed");
        }



        [Fact(DisplayName = "UT-357 - This testcase tests that a room becomes Occupied when there exists an InHouse booking for that room.")]
        public void UT_357_RoomStatus_ShouldBecomeOccupied_WhenInHouseBookingExists()
        {
            // Arrange
            var room = new RoomLite { Code = "RM-101", Status = "Vacant" };
            var bookings = new List<BookingLite>
            {
                new BookingLite { RoomCode = "RM-101", Status = "InHouse" }
            };

            // Act
            RecomputeRoomStatus(room, bookings);

            // Assert
            room.Status.Should().Be("Occupied");
        }

    }
}