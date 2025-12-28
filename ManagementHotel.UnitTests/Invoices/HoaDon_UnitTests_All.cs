// File: HoaDon_UnitTests_All.cs
// Unit tests for HoaDonService (Invoice)
// Mapping: UT-211 .. UT-224
// BR-INV-01, BR-INV-02
//
// ✅ Fixes test-code issues:
// - Avoid Moq.MockException masking spec assertions by using Loose mocks for "should reject" tests
// - Verify all invocations before VerifyNoOtherCalls (UT-211)
// - Keep spec expectations (ArgumentException / sanitize) so failures reflect BACKEND gaps, not test bugs.

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using ManagementHotel.DTOs.DatPhong;
using ManagementHotel.DTOs.HoaDon;
using ManagementHotel.Repositories.IRepositories;
using ManagementHotel.Services;
using Moq;
using Xunit;

namespace ManagementHotel.UnitTests.Invoices
{
    public class HoaDon_UnitTests_All
    {
        private const string Paid = "paid";
        private const string Unpaid = "unpaid";
        private const string CancelBookingStatus = "Đã hủy";

        // ---------------------------------------------------------
        // Helpers
        // ---------------------------------------------------------
        private static IList<ValidationResult> ValidateDto(object dto)
        {
            var ctx = new ValidationContext(dto);
            var results = new List<ValidationResult>();
            Validator.TryValidateObject(dto, ctx, results, validateAllProperties: true);
            return results;
        }

        private static HoaDonDetailResponseDto BuildDetail(int maHoaDon = 1, int maDatPhong = 10, string? status = Unpaid, int tongTien = 500000)
            => new()
            {
                MaHoaDon = maHoaDon,
                MaDatPhong = maDatPhong,
                NgayLap = DateTime.UtcNow,
                TrangThaiThanhToan = status,
                TongTien = tongTien,
                TenKhachHang = "Test KH",
                SoPhong = "101",
                ChiTietHoaDons = new()
            };

        private static DatPhongResponseDto BuildBooking(int maDatPhong = 10)
            => new()
            {
                MaDatPhong = maDatPhong,
                TrangThai = "Đang ở",
                NgayNhanPhong = DateTime.UtcNow.Date,
                NgayTraPhong = DateTime.UtcNow.Date.AddDays(2),
                KhachHangHoTen = "Test KH",
                KhachHangSoDienThoai = "0900000000",
                SoPhong = "101",
                TenLoaiPhong = "Standard",
                GiaTheoDem = 250000,
                HoaDon = null
            };

        private static HoaDonResponseDto BuildUpdated(int maHoaDon = 1, string status = Paid, int tongTien = 500000)
            => new()
            {
                MaHoaDon = maHoaDon,
                TrangThaiThanhToan = status,
                TongTien = tongTien,
                NgayLap = DateTime.UtcNow
            };

        // =========================================================
        // BR-INV-01: Invoice Status ∈ { "paid", "unpaid" }
        // UT-211 .. UT-217
        // =========================================================

        [Fact(DisplayName = "UT-211: BR-INV-01 - Happy path returns success")]
        public async Task UT_211_UpdateStatus_HappyPath_Succeeds()
        {
            // Arrange
            var detail = BuildDetail(maHoaDon: 1, maDatPhong: 10, status: Unpaid);
            var booking = BuildBooking(maDatPhong: 10);
            var updated = BuildUpdated(maHoaDon: 1, status: Paid);

            var hoaDonRepo = new Mock<IHoaDonRepository>(MockBehavior.Strict);
            var datPhongRepo = new Mock<IDatPhongRepository>(MockBehavior.Strict);

            hoaDonRepo.Setup(r => r.GetHoaDonDetailByIdAsync(1)).ReturnsAsync(detail);
            datPhongRepo.Setup(r => r.GetDatPhongByIdAsync(10)).ReturnsAsync(booking);
            datPhongRepo.Setup(r => r.UpdateDatPhongStatusAsync(10, CancelBookingStatus)).ReturnsAsync(booking);
            hoaDonRepo.Setup(r => r.UpdateHoaDonAsync(1, Paid)).ReturnsAsync(updated);

            var service = new HoaDonService(hoaDonRepo.Object, datPhongRepo.Object);

            // Act
            var result = await service.UpdateHoaDonAsync(1, new UpdateHoaDonRequestDto { trangThai = Paid });

            // Assert
            result.Should().NotBeNull();
            result!.Should().BeEquivalentTo(updated);

            // Verify all invocations before VerifyNoOtherCalls
            hoaDonRepo.Verify(r => r.GetHoaDonDetailByIdAsync(1), Times.Once);
            datPhongRepo.Verify(r => r.GetDatPhongByIdAsync(10), Times.Once);
            datPhongRepo.Verify(r => r.UpdateDatPhongStatusAsync(10, CancelBookingStatus), Times.Once);
            hoaDonRepo.Verify(r => r.UpdateHoaDonAsync(1, Paid), Times.Once);

            hoaDonRepo.VerifyNoOtherCalls();
            datPhongRepo.VerifyNoOtherCalls();
        }

        [Fact(DisplayName = "UT-212: BR-INV-01 - Required field missing returns validation error")]
        public async Task UT_212_UpdateStatus_MissingRequiredField_ShouldReject()
        {
            // Spec: missing status must be rejected BEFORE calling repos.
            // Use Loose mocks to avoid Moq.MockException masking the expected ArgumentException.
            var hoaDonRepo = new Mock<IHoaDonRepository>(MockBehavior.Loose);
            var datPhongRepo = new Mock<IDatPhongRepository>(MockBehavior.Loose);
            var service = new HoaDonService(hoaDonRepo.Object, datPhongRepo.Object);

            var dto = new UpdateHoaDonRequestDto { trangThai = null };

            // Optional: DTO annotation signal (if your DTO lacks [Required], this will be empty)
            var results = ValidateDto(dto);

            Func<Task> act = async () => _ = await service.UpdateHoaDonAsync(1, dto);

            await act.Should().ThrowAsync<ArgumentException>();

            // Spec asserts: no repo calls
            hoaDonRepo.Verify(r => r.GetHoaDonDetailByIdAsync(It.IsAny<int>()), Times.Never);
            datPhongRepo.Verify(r => r.GetDatPhongByIdAsync(It.IsAny<int>()), Times.Never);
            datPhongRepo.Verify(r => r.UpdateDatPhongStatusAsync(It.IsAny<int>(), It.IsAny<string>()), Times.Never);
            hoaDonRepo.Verify(r => r.UpdateHoaDonAsync(It.IsAny<int>(), It.IsAny<string?>()), Times.Never);

            // Soft check: DTO should ideally have [Required]
            results.Any(r => r.MemberNames.Contains(nameof(UpdateHoaDonRequestDto.trangThai)))
                   .Should().BeTrue("DTO should ideally declare [Required] for trangThai (optional but recommended)");
        }

        [Fact(DisplayName = "UT-213: BR-INV-01 - Invalid format is rejected")]
        public async Task UT_213_UpdateStatus_InvalidFormat_Rejected()
        {
            // Spec: only allow "paid" or "unpaid", reject before repos.
            var hoaDonRepo = new Mock<IHoaDonRepository>(MockBehavior.Loose);
            var datPhongRepo = new Mock<IDatPhongRepository>(MockBehavior.Loose);
            var service = new HoaDonService(hoaDonRepo.Object, datPhongRepo.Object);

            Func<Task> act = async () => _ = await service.UpdateHoaDonAsync(1, new UpdateHoaDonRequestDto { trangThai = "invalid-status" });

            await act.Should().ThrowAsync<ArgumentException>();

            // Spec asserts: no repo calls
            hoaDonRepo.Verify(r => r.GetHoaDonDetailByIdAsync(It.IsAny<int>()), Times.Never);
            datPhongRepo.Verify(r => r.GetDatPhongByIdAsync(It.IsAny<int>()), Times.Never);
            datPhongRepo.Verify(r => r.UpdateDatPhongStatusAsync(It.IsAny<int>(), It.IsAny<string>()), Times.Never);
            hoaDonRepo.Verify(r => r.UpdateHoaDonAsync(It.IsAny<int>(), It.IsAny<string?>()), Times.Never);
        }

        [Fact(DisplayName = "UT-214: BR-INV-01 - Boundary value (max length) handled correctly")]
        public async Task UT_214_UpdateStatus_Boundary_MaxLength_Unpaid_IsAccepted()
        {
            var detail = BuildDetail(maHoaDon: 1, maDatPhong: 10, status: Paid);
            var booking = BuildBooking(maDatPhong: 10);
            var updated = BuildUpdated(maHoaDon: 1, status: Unpaid);

            var hoaDonRepo = new Mock<IHoaDonRepository>(MockBehavior.Strict);
            var datPhongRepo = new Mock<IDatPhongRepository>(MockBehavior.Strict);

            hoaDonRepo.Setup(r => r.GetHoaDonDetailByIdAsync(1)).ReturnsAsync(detail);
            datPhongRepo.Setup(r => r.GetDatPhongByIdAsync(10)).ReturnsAsync(booking);
            datPhongRepo.Setup(r => r.UpdateDatPhongStatusAsync(10, CancelBookingStatus)).ReturnsAsync(booking);
            hoaDonRepo.Setup(r => r.UpdateHoaDonAsync(1, Unpaid)).ReturnsAsync(updated);

            var service = new HoaDonService(hoaDonRepo.Object, datPhongRepo.Object);

            var result = await service.UpdateHoaDonAsync(1, new UpdateHoaDonRequestDto { trangThai = Unpaid });

            result.Should().NotBeNull();
            result!.TrangThaiThanhToan.Should().Be(Unpaid);
        }

        [Fact(DisplayName = "UT-215: BR-INV-01 - Boundary value (min/zero) handled correctly")]
        public async Task UT_215_UpdateStatus_Boundary_MinLength_Paid_IsAccepted()
        {
            var detail = BuildDetail(maHoaDon: 1, maDatPhong: 10, status: Unpaid);
            var booking = BuildBooking(maDatPhong: 10);
            var updated = BuildUpdated(maHoaDon: 1, status: Paid);

            var hoaDonRepo = new Mock<IHoaDonRepository>(MockBehavior.Strict);
            var datPhongRepo = new Mock<IDatPhongRepository>(MockBehavior.Strict);

            hoaDonRepo.Setup(r => r.GetHoaDonDetailByIdAsync(1)).ReturnsAsync(detail);
            datPhongRepo.Setup(r => r.GetDatPhongByIdAsync(10)).ReturnsAsync(booking);
            datPhongRepo.Setup(r => r.UpdateDatPhongStatusAsync(10, CancelBookingStatus)).ReturnsAsync(booking);
            hoaDonRepo.Setup(r => r.UpdateHoaDonAsync(1, Paid)).ReturnsAsync(updated);

            var service = new HoaDonService(hoaDonRepo.Object, datPhongRepo.Object);

            var result = await service.UpdateHoaDonAsync(1, new UpdateHoaDonRequestDto { trangThai = Paid });

            result.Should().NotBeNull();
            result!.TrangThaiThanhToan.Should().Be(Paid);
        }

        [Fact(DisplayName = "UT-216: BR-INV-01 - No sensitive info leaked in error message")]
        public async Task UT_216_UpdateStatus_NoSensitiveInfo_Leaked()
        {
            // This will FAIL until service/controller sanitizes exception messages (backend gap).
            var hoaDonRepo = new Mock<IHoaDonRepository>(MockBehavior.Strict);
            var datPhongRepo = new Mock<IDatPhongRepository>(MockBehavior.Strict);

            hoaDonRepo.Setup(r => r.GetHoaDonDetailByIdAsync(It.IsAny<int>()))
                      .ThrowsAsync(new Exception("SqlException: connection string=Server=.;User Id=sa;Password=secret;"));

            var service = new HoaDonService(hoaDonRepo.Object, datPhongRepo.Object);

            Func<Task> act = async () => _ = await service.UpdateHoaDonAsync(1, new UpdateHoaDonRequestDto { trangThai = Paid });

            var ex = await act.Should().ThrowAsync<Exception>();
            ex.Which.Message.Should().NotContain("SqlException");
            ex.Which.Message.Should().NotContain("Password");
            ex.Which.Message.Should().NotContain("connection string");
        }

        [Fact(DisplayName = "UT-217: BR-INV-01 - Exception path returns generic error and does not change state")]
        public async Task UT_217_UpdateStatus_WhenCancelBookingThrows_ShouldNotUpdateInvoice_AndShouldBeGeneric()
        {
            // This will FAIL until sanitization exists (backend gap), but the "must not update invoice" part should pass.
            var detail = BuildDetail(maHoaDon: 1, maDatPhong: 10, status: Unpaid);
            var booking = BuildBooking(maDatPhong: 10);

            var hoaDonRepo = new Mock<IHoaDonRepository>(MockBehavior.Strict);
            var datPhongRepo = new Mock<IDatPhongRepository>(MockBehavior.Strict);

            hoaDonRepo.Setup(r => r.GetHoaDonDetailByIdAsync(1)).ReturnsAsync(detail);
            datPhongRepo.Setup(r => r.GetDatPhongByIdAsync(10)).ReturnsAsync(booking);

            datPhongRepo.Setup(r => r.UpdateDatPhongStatusAsync(10, CancelBookingStatus))
                        .ThrowsAsync(new Exception("Cancel booking failed - internal stack trace"));

            var service = new HoaDonService(hoaDonRepo.Object, datPhongRepo.Object);

            Func<Task> act = async () => _ = await service.UpdateHoaDonAsync(1, new UpdateHoaDonRequestDto { trangThai = Paid });

            var ex = await act.Should().ThrowAsync<Exception>();
            ex.Which.Message.Should().NotContain("internal stack trace");

            hoaDonRepo.Verify(r => r.UpdateHoaDonAsync(It.IsAny<int>(), It.IsAny<string?>()), Times.Never);
        }

        // =========================================================
        // BR-INV-02: Invoice list can be filtered by status
        // UT-218 .. UT-224
        // =========================================================

        [Fact(DisplayName = "UT-218: BR-INV-02 - Happy path returns success")]
        public async Task UT_218_FilterByStatus_HappyPath_ReturnsRepoResult()
        {
            var expected = new List<HoaDonResponseDto>
            {
                new() { MaHoaDon = 1, TrangThaiThanhToan = Unpaid, TongTien = 1000, NgayLap = DateTime.UtcNow },
                new() { MaHoaDon = 2, TrangThaiThanhToan = Unpaid, TongTien = 2000, NgayLap = DateTime.UtcNow },
            };

            var hoaDonRepo = new Mock<IHoaDonRepository>(MockBehavior.Strict);
            var datPhongRepo = new Mock<IDatPhongRepository>(MockBehavior.Strict);

            hoaDonRepo.Setup(r => r.FilterHoaDonByStatusAsync(Unpaid)).ReturnsAsync(expected);

            var service = new HoaDonService(hoaDonRepo.Object, datPhongRepo.Object);

            var result = await service.FilterHoaDonByStatusAsync(Unpaid);

            result.Should().BeEquivalentTo(expected);

            hoaDonRepo.Verify(r => r.FilterHoaDonByStatusAsync(Unpaid), Times.Once);
            hoaDonRepo.VerifyNoOtherCalls();
            datPhongRepo.VerifyNoOtherCalls();
        }

        [Fact(DisplayName = "UT-219: BR-INV-02 - Required field missing returns validation error")]
        public async Task UT_219_FilterByStatus_MissingRequiredField_ValidationError()
        {
            // Spec: reject before repo calls
            var hoaDonRepo = new Mock<IHoaDonRepository>(MockBehavior.Loose);
            var datPhongRepo = new Mock<IDatPhongRepository>(MockBehavior.Loose);
            var service = new HoaDonService(hoaDonRepo.Object, datPhongRepo.Object);

            Func<Task> actNull = async () => _ = await service.FilterHoaDonByStatusAsync(null!);
            Func<Task> actEmpty = async () => _ = await service.FilterHoaDonByStatusAsync("");

            await actNull.Should().ThrowAsync<ArgumentException>();
            await actEmpty.Should().ThrowAsync<ArgumentException>();

            hoaDonRepo.Verify(r => r.FilterHoaDonByStatusAsync(It.IsAny<string>()), Times.Never);
            datPhongRepo.VerifyNoOtherCalls();
        }

        [Fact(DisplayName = "UT-220: BR-INV-02 - Invalid format is rejected")]
        public async Task UT_220_FilterByStatus_InvalidFormat_Rejected()
        {
            // Spec: only allow "paid"/"unpaid", reject before repo calls
            var hoaDonRepo = new Mock<IHoaDonRepository>(MockBehavior.Loose);
            var datPhongRepo = new Mock<IDatPhongRepository>(MockBehavior.Loose);
            var service = new HoaDonService(hoaDonRepo.Object, datPhongRepo.Object);

            Func<Task> act = async () => _ = await service.FilterHoaDonByStatusAsync("invalid-status");

            await act.Should().ThrowAsync<ArgumentException>();

            hoaDonRepo.Verify(r => r.FilterHoaDonByStatusAsync(It.IsAny<string>()), Times.Never);
            datPhongRepo.VerifyNoOtherCalls();
        }

        [Fact(DisplayName = "UT-221: BR-INV-02 - Boundary value (max length) handled correctly")]
        public async Task UT_221_FilterByStatus_Boundary_MaxLength_Unpaid_Accepted()
        {
            var expected = new List<HoaDonResponseDto>
            {
                new() { MaHoaDon = 10, TrangThaiThanhToan = Unpaid, TongTien = 1000, NgayLap = DateTime.UtcNow },
            };

            var hoaDonRepo = new Mock<IHoaDonRepository>(MockBehavior.Strict);
            var datPhongRepo = new Mock<IDatPhongRepository>(MockBehavior.Strict);

            hoaDonRepo.Setup(r => r.FilterHoaDonByStatusAsync(Unpaid)).ReturnsAsync(expected);

            var service = new HoaDonService(hoaDonRepo.Object, datPhongRepo.Object);

            var result = await service.FilterHoaDonByStatusAsync(Unpaid);

            result.Should().BeEquivalentTo(expected);
        }

        [Fact(DisplayName = "UT-222: BR-INV-02 - Boundary value (min/zero) handled correctly")]
        public async Task UT_222_FilterByStatus_Boundary_MinLength_Paid_Accepted()
        {
            var expected = new List<HoaDonResponseDto>
            {
                new() { MaHoaDon = 11, TrangThaiThanhToan = Paid, TongTien = 2000, NgayLap = DateTime.UtcNow },
            };

            var hoaDonRepo = new Mock<IHoaDonRepository>(MockBehavior.Strict);
            var datPhongRepo = new Mock<IDatPhongRepository>(MockBehavior.Strict);

            hoaDonRepo.Setup(r => r.FilterHoaDonByStatusAsync(Paid)).ReturnsAsync(expected);

            var service = new HoaDonService(hoaDonRepo.Object, datPhongRepo.Object);

            var result = await service.FilterHoaDonByStatusAsync(Paid);

            result.Should().BeEquivalentTo(expected);
        }

        [Fact(DisplayName = "UT-223: BR-INV-02 - No sensitive info leaked in error message")]
        public async Task UT_223_FilterByStatus_NoSensitiveInfo_Leaked()
        {
            // Will FAIL until sanitization exists (backend gap).
            var hoaDonRepo = new Mock<IHoaDonRepository>(MockBehavior.Strict);
            var datPhongRepo = new Mock<IDatPhongRepository>(MockBehavior.Strict);

            hoaDonRepo.Setup(r => r.FilterHoaDonByStatusAsync(It.IsAny<string>()))
                      .ThrowsAsync(new Exception("SqlException: table=HoaDon; query=...; connection=secret"));

            var service = new HoaDonService(hoaDonRepo.Object, datPhongRepo.Object);

            Func<Task> act = async () => _ = await service.FilterHoaDonByStatusAsync(Paid);

            var ex = await act.Should().ThrowAsync<Exception>();
            ex.Which.Message.Should().NotContain("SqlException");
            ex.Which.Message.Should().NotContain("connection");
            ex.Which.Message.Should().NotContain("secret");
        }

        [Fact(DisplayName = "UT-224: BR-INV-02 - Exception path returns generic error and does not change state")]
        public async Task UT_224_FilterByStatus_WhenRepoThrows_ShouldBeGeneric()
        {
            // Will FAIL until service wraps exceptions (backend gap).
            var hoaDonRepo = new Mock<IHoaDonRepository>(MockBehavior.Strict);
            var datPhongRepo = new Mock<IDatPhongRepository>(MockBehavior.Strict);

            hoaDonRepo.Setup(r => r.FilterHoaDonByStatusAsync(Paid))
                      .ThrowsAsync(new Exception("DB error details that must not leak"));

            var service = new HoaDonService(hoaDonRepo.Object, datPhongRepo.Object);

            Func<Task> act = async () => _ = await service.FilterHoaDonByStatusAsync(Paid);

            var ex = await act.Should().ThrowAsync<Exception>();
            ex.Which.Message.Should().NotContain("DB error details");
        }
    }
}
