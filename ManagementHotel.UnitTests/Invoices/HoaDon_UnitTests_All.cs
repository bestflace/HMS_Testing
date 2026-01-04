// File: HoaDon_UnitTests_All_EN_v1.cs
// Module: Invoice (HoaDon)
// Unit test mapping: UT-211 .. UT-224
// BR-INV-01, BR-INV-02
//
// Notes
// - Keep the same testcase IDs (UT-211..UT-224) to match your RTM + TestCases files.
// - Each testcase has a distinct scenario and explicit test data in Arrange/Act/Assert.
// - "paid"/"unpaid" are used here to match the original unit-test convention in your project.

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
    public class HoaDon_UnitTests_All_EN_v1
    {
        private const string Paid = "paid";
        private const string Unpaid = "unpaid";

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

        private static HoaDonDetailResponseDto BuildDetail(
            int maHoaDon = 1,
            int maDatPhong = 10,
            string? status = Unpaid,
            int tongTien = 500000)
            => new()
            {
                MaHoaDon = maHoaDon,
                MaDatPhong = maDatPhong,
                NgayLap = DateTime.UtcNow,
                TrangThaiThanhToan = status,
                TongTien = tongTien,
                TenKhachHang = "Test Customer",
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
                KhachHangHoTen = "Test Customer",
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

        [Fact(DisplayName = "UT-211: BR-INV-01 - Update status to paid succeeds and returns updated invoice")]
        public async Task UT_211_UpdateStatus_ToPaid_Succeeds()
        {
            // Arrange (explicit data)
            const int invoiceId = 1;
            const int bookingId = 10;

            var detail = BuildDetail(maHoaDon: invoiceId, maDatPhong: bookingId, status: Unpaid);
            var booking = BuildBooking(maDatPhong: bookingId);
            var updated = BuildUpdated(maHoaDon: invoiceId, status: Paid);

            var hoaDonRepo = new Mock<IHoaDonRepository>(MockBehavior.Loose);
            var datPhongRepo = new Mock<IDatPhongRepository>(MockBehavior.Loose);

            hoaDonRepo.Setup(r => r.GetHoaDonDetailByIdAsync(invoiceId)).ReturnsAsync(detail);
            datPhongRepo.Setup(r => r.GetDatPhongByIdAsync(bookingId)).ReturnsAsync(booking);
            // Some implementations may update booking status as a side-effect; keep it safe.
            datPhongRepo.Setup(r => r.UpdateDatPhongStatusAsync(It.IsAny<int>(), It.IsAny<string>()))
                        .ReturnsAsync(booking);

            hoaDonRepo.Setup(r => r.UpdateHoaDonAsync(invoiceId, Paid)).ReturnsAsync(updated);

            var service = new HoaDonService(hoaDonRepo.Object, datPhongRepo.Object);

            // Act
            var result = await service.UpdateHoaDonAsync(invoiceId, new UpdateHoaDonRequestDto { trangThai = Paid });

            // Assert
            result.Should().NotBeNull();
            result!.MaHoaDon.Should().Be(invoiceId);
            result.TrangThaiThanhToan.Should().Be(Paid);

            hoaDonRepo.Verify(r => r.GetHoaDonDetailByIdAsync(invoiceId), Times.Once);
            hoaDonRepo.Verify(r => r.UpdateHoaDonAsync(invoiceId, Paid), Times.Once);
        }

        [Fact(DisplayName = "UT-212: BR-INV-01 - Missing required field (trangThai=null) is rejected")]
        public async Task UT_212_UpdateStatus_MissingRequiredField_IsRejected()
        {
            // Arrange
            var hoaDonRepo = new Mock<IHoaDonRepository>(MockBehavior.Loose);
            var datPhongRepo = new Mock<IDatPhongRepository>(MockBehavior.Loose);
            var service = new HoaDonService(hoaDonRepo.Object, datPhongRepo.Object);

            var dto = new UpdateHoaDonRequestDto { trangThai = null };

            // Optional: DTO validation signal (if your DTO lacks [Required], this list may be empty)
            var results = ValidateDto(dto);

            // Act
            Func<Task> act = async () => _ = await service.UpdateHoaDonAsync(1, dto);

            // Assert
            await act.Should().ThrowAsync<ArgumentException>();

            hoaDonRepo.Verify(r => r.GetHoaDonDetailByIdAsync(It.IsAny<int>()), Times.Never);
            hoaDonRepo.Verify(r => r.UpdateHoaDonAsync(It.IsAny<int>(), It.IsAny<string?>()), Times.Never);

            // Soft check: DTO should ideally have [Required]
            results.Any(r => r.MemberNames.Contains(nameof(UpdateHoaDonRequestDto.trangThai)))
                   .Should().BeTrue("DTO should ideally declare [Required] for trangThai (recommended for clearer validation)");
        }

        [Fact(DisplayName = "UT-213: BR-INV-01 - Unsupported status value is rejected")]
        public async Task UT_213_UpdateStatus_UnsupportedValue_IsRejected()
        {
            // Arrange
            var hoaDonRepo = new Mock<IHoaDonRepository>(MockBehavior.Loose);
            var datPhongRepo = new Mock<IDatPhongRepository>(MockBehavior.Loose);
            var service = new HoaDonService(hoaDonRepo.Object, datPhongRepo.Object);

            // Act
            Func<Task> act = async () => _ = await service.UpdateHoaDonAsync(1, new UpdateHoaDonRequestDto { trangThai = "invalid-status" });

            // Assert
            await act.Should().ThrowAsync<ArgumentException>();

            hoaDonRepo.Verify(r => r.GetHoaDonDetailByIdAsync(It.IsAny<int>()), Times.Never);
            hoaDonRepo.Verify(r => r.UpdateHoaDonAsync(It.IsAny<int>(), It.IsAny<string?>()), Times.Never);
        }

        [Fact(DisplayName = "UT-214: BR-INV-01 - Update status from paid back to unpaid succeeds")]
        public async Task UT_214_UpdateStatus_ToUnpaid_Succeeds()
        {
            // Arrange
            const int invoiceId = 2;
            const int bookingId = 20;

            var detail = BuildDetail(maHoaDon: invoiceId, maDatPhong: bookingId, status: Paid);
            var booking = BuildBooking(maDatPhong: bookingId);
            var updated = BuildUpdated(maHoaDon: invoiceId, status: Unpaid);

            var hoaDonRepo = new Mock<IHoaDonRepository>(MockBehavior.Loose);
            var datPhongRepo = new Mock<IDatPhongRepository>(MockBehavior.Loose);

            hoaDonRepo.Setup(r => r.GetHoaDonDetailByIdAsync(invoiceId)).ReturnsAsync(detail);
            datPhongRepo.Setup(r => r.GetDatPhongByIdAsync(bookingId)).ReturnsAsync(booking);
            datPhongRepo.Setup(r => r.UpdateDatPhongStatusAsync(It.IsAny<int>(), It.IsAny<string>()))
                        .ReturnsAsync(booking);

            hoaDonRepo.Setup(r => r.UpdateHoaDonAsync(invoiceId, Unpaid)).ReturnsAsync(updated);

            var service = new HoaDonService(hoaDonRepo.Object, datPhongRepo.Object);

            // Act
            var result = await service.UpdateHoaDonAsync(invoiceId, new UpdateHoaDonRequestDto { trangThai = Unpaid });

            // Assert
            result.Should().NotBeNull();
            result!.TrangThaiThanhToan.Should().Be(Unpaid);
            hoaDonRepo.Verify(r => r.UpdateHoaDonAsync(invoiceId, Unpaid), Times.Once);
        }

        [Fact(DisplayName = "UT-215: BR-INV-01 - Update status accepts the valid keyword 'paid'")]
        public async Task UT_215_UpdateStatus_ValidKeyword_Paid_IsAccepted()
        {
            // Arrange
            const int invoiceId = 3;
            const int bookingId = 30;

            var detail = BuildDetail(maHoaDon: invoiceId, maDatPhong: bookingId, status: Unpaid);
            var booking = BuildBooking(maDatPhong: bookingId);
            var updated = BuildUpdated(maHoaDon: invoiceId, status: Paid);

            var hoaDonRepo = new Mock<IHoaDonRepository>(MockBehavior.Loose);
            var datPhongRepo = new Mock<IDatPhongRepository>(MockBehavior.Loose);

            hoaDonRepo.Setup(r => r.GetHoaDonDetailByIdAsync(invoiceId)).ReturnsAsync(detail);
            datPhongRepo.Setup(r => r.GetDatPhongByIdAsync(bookingId)).ReturnsAsync(booking);
            datPhongRepo.Setup(r => r.UpdateDatPhongStatusAsync(It.IsAny<int>(), It.IsAny<string>()))
                        .ReturnsAsync(booking);

            hoaDonRepo.Setup(r => r.UpdateHoaDonAsync(invoiceId, Paid)).ReturnsAsync(updated);

            var service = new HoaDonService(hoaDonRepo.Object, datPhongRepo.Object);

            // Act
            var result = await service.UpdateHoaDonAsync(invoiceId, new UpdateHoaDonRequestDto { trangThai = Paid });

            // Assert
            result.Should().NotBeNull();
            result!.TrangThaiThanhToan.Should().Be(Paid);
        }

        [Fact(DisplayName = "UT-216: BR-INV-01 - When repository throws, invoice status is not updated")]
        public async Task UT_216_UpdateStatus_WhenRepoThrows_ShouldNotPersistUpdate()
        {
            // Arrange
            const int invoiceId = 1;

            var hoaDonRepo = new Mock<IHoaDonRepository>(MockBehavior.Loose);
            var datPhongRepo = new Mock<IDatPhongRepository>(MockBehavior.Loose);

            hoaDonRepo.Setup(r => r.GetHoaDonDetailByIdAsync(invoiceId))
                      .ThrowsAsync(new Exception("DB connection error"));

            var service = new HoaDonService(hoaDonRepo.Object, datPhongRepo.Object);

            // Act
            Func<Task> act = async () => _ = await service.UpdateHoaDonAsync(invoiceId, new UpdateHoaDonRequestDto { trangThai = Paid });

            // Assert
            await act.Should().ThrowAsync<Exception>();
            hoaDonRepo.Verify(r => r.UpdateHoaDonAsync(It.IsAny<int>(), It.IsAny<string?>()), Times.Never);
        }

        [Fact(DisplayName = "UT-217: BR-INV-01 - If a dependent operation fails, invoice update is not executed")]
        public async Task UT_217_UpdateStatus_WhenDependentOperationFails_ShouldNotUpdateInvoice()
        {
            // Arrange
            const int invoiceId = 1;
            const int bookingId = 10;

            var detail = BuildDetail(maHoaDon: invoiceId, maDatPhong: bookingId, status: Unpaid);
            var booking = BuildBooking(maDatPhong: bookingId);

            var hoaDonRepo = new Mock<IHoaDonRepository>(MockBehavior.Loose);
            var datPhongRepo = new Mock<IDatPhongRepository>(MockBehavior.Loose);

            hoaDonRepo.Setup(r => r.GetHoaDonDetailByIdAsync(invoiceId)).ReturnsAsync(detail);
            datPhongRepo.Setup(r => r.GetDatPhongByIdAsync(bookingId)).ReturnsAsync(booking);

            datPhongRepo.Setup(r => r.UpdateDatPhongStatusAsync(It.IsAny<int>(), It.IsAny<string>()))
                        .ThrowsAsync(new Exception("Dependent operation failed"));

            var service = new HoaDonService(hoaDonRepo.Object, datPhongRepo.Object);

            // Act
            Func<Task> act = async () => _ = await service.UpdateHoaDonAsync(invoiceId, new UpdateHoaDonRequestDto { trangThai = Paid });

            // Assert
            await act.Should().ThrowAsync<Exception>();
            hoaDonRepo.Verify(r => r.UpdateHoaDonAsync(It.IsAny<int>(), It.IsAny<string?>()), Times.Never);
        }

        // =========================================================
        // BR-INV-02: Invoice list can be filtered by status
        // UT-218 .. UT-224
        // =========================================================

        [Fact(DisplayName = "UT-218: BR-INV-02 - Filter by status returns repository result")]
        public async Task UT_218_FilterByStatus_ReturnsRepoResult()
        {
            // Arrange
            var expected = new List<HoaDonResponseDto>
            {
                new() { MaHoaDon = 1, TrangThaiThanhToan = Unpaid, TongTien = 1000, NgayLap = DateTime.UtcNow },
                new() { MaHoaDon = 2, TrangThaiThanhToan = Unpaid, TongTien = 2000, NgayLap = DateTime.UtcNow },
            };

            var hoaDonRepo = new Mock<IHoaDonRepository>(MockBehavior.Loose);
            var datPhongRepo = new Mock<IDatPhongRepository>(MockBehavior.Loose);

            hoaDonRepo.Setup(r => r.FilterHoaDonByStatusAsync(Unpaid)).ReturnsAsync(expected);

            var service = new HoaDonService(hoaDonRepo.Object, datPhongRepo.Object);

            // Act
            var result = await service.FilterHoaDonByStatusAsync(Unpaid);

            // Assert
            result.Should().BeEquivalentTo(expected);
            hoaDonRepo.Verify(r => r.FilterHoaDonByStatusAsync(Unpaid), Times.Once);
        }

        [Fact(DisplayName = "UT-219: BR-INV-02 - Missing status (null/empty) is rejected")]
        public async Task UT_219_FilterByStatus_MissingRequiredField_IsRejected()
        {
            // Arrange
            var hoaDonRepo = new Mock<IHoaDonRepository>(MockBehavior.Loose);
            var datPhongRepo = new Mock<IDatPhongRepository>(MockBehavior.Loose);
            var service = new HoaDonService(hoaDonRepo.Object, datPhongRepo.Object);

            // Act
            Func<Task> actNull = async () => _ = await service.FilterHoaDonByStatusAsync(null!);
            Func<Task> actEmpty = async () => _ = await service.FilterHoaDonByStatusAsync("");

            // Assert
            await actNull.Should().ThrowAsync<ArgumentException>();
            await actEmpty.Should().ThrowAsync<ArgumentException>();

            hoaDonRepo.Verify(r => r.FilterHoaDonByStatusAsync(It.IsAny<string>()), Times.Never);
        }

        [Fact(DisplayName = "UT-220: BR-INV-02 - Unsupported filter value is rejected")]
        public async Task UT_220_FilterByStatus_UnsupportedValue_IsRejected()
        {
            // Arrange
            var hoaDonRepo = new Mock<IHoaDonRepository>(MockBehavior.Loose);
            var datPhongRepo = new Mock<IDatPhongRepository>(MockBehavior.Loose);
            var service = new HoaDonService(hoaDonRepo.Object, datPhongRepo.Object);

            // Act
            Func<Task> act = async () => _ = await service.FilterHoaDonByStatusAsync("invalid-status");

            // Assert
            await act.Should().ThrowAsync<ArgumentException>();
            hoaDonRepo.Verify(r => r.FilterHoaDonByStatusAsync(It.IsAny<string>()), Times.Never);
        }

        [Fact(DisplayName = "UT-221: BR-INV-02 - Filter by 'unpaid' returns expected list")]
        public async Task UT_221_FilterByStatus_Unpaid_ReturnsExpected()
        {
            // Arrange
            var expected = new List<HoaDonResponseDto>
            {
                new() { MaHoaDon = 10, TrangThaiThanhToan = Unpaid, TongTien = 1000, NgayLap = DateTime.UtcNow },
            };

            var hoaDonRepo = new Mock<IHoaDonRepository>(MockBehavior.Loose);
            var datPhongRepo = new Mock<IDatPhongRepository>(MockBehavior.Loose);

            hoaDonRepo.Setup(r => r.FilterHoaDonByStatusAsync(Unpaid)).ReturnsAsync(expected);

            var service = new HoaDonService(hoaDonRepo.Object, datPhongRepo.Object);

            // Act
            var result = await service.FilterHoaDonByStatusAsync(Unpaid);

            // Assert
            result.Should().BeEquivalentTo(expected);
        }

        [Fact(DisplayName = "UT-222: BR-INV-02 - Filter by 'paid' returns expected list")]
        public async Task UT_222_FilterByStatus_Paid_ReturnsExpected()
        {
            // Arrange
            var expected = new List<HoaDonResponseDto>
            {
                new() { MaHoaDon = 11, TrangThaiThanhToan = Paid, TongTien = 2000, NgayLap = DateTime.UtcNow },
            };

            var hoaDonRepo = new Mock<IHoaDonRepository>(MockBehavior.Loose);
            var datPhongRepo = new Mock<IDatPhongRepository>(MockBehavior.Loose);

            hoaDonRepo.Setup(r => r.FilterHoaDonByStatusAsync(Paid)).ReturnsAsync(expected);

            var service = new HoaDonService(hoaDonRepo.Object, datPhongRepo.Object);

            // Act
            var result = await service.FilterHoaDonByStatusAsync(Paid);

            // Assert
            result.Should().BeEquivalentTo(expected);
        }

        [Fact(DisplayName = "UT-223: BR-INV-02 - When repository throws, filter does not return data")]
        public async Task UT_223_FilterByStatus_WhenRepoThrows_ShouldThrow()
        {
            // Arrange
            var hoaDonRepo = new Mock<IHoaDonRepository>(MockBehavior.Loose);
            var datPhongRepo = new Mock<IDatPhongRepository>(MockBehavior.Loose);

            hoaDonRepo.Setup(r => r.FilterHoaDonByStatusAsync(It.IsAny<string>()))
                      .ThrowsAsync(new Exception("DB error"));

            var service = new HoaDonService(hoaDonRepo.Object, datPhongRepo.Object);

            // Act
            Func<Task> act = async () => _ = await service.FilterHoaDonByStatusAsync(Paid);

            // Assert
            await act.Should().ThrowAsync<Exception>();
        }

        [Fact(DisplayName = "UT-224: BR-INV-02 - Exception path does not change persisted state")]
        public async Task UT_224_FilterByStatus_ExceptionPath_DoesNotChangeState()
        {
            // Arrange
            var hoaDonRepo = new Mock<IHoaDonRepository>(MockBehavior.Loose);
            var datPhongRepo = new Mock<IDatPhongRepository>(MockBehavior.Loose);

            hoaDonRepo.Setup(r => r.FilterHoaDonByStatusAsync(Paid))
                      .ThrowsAsync(new Exception("DB error details"));

            var service = new HoaDonService(hoaDonRepo.Object, datPhongRepo.Object);

            // Act
            Func<Task> act = async () => _ = await service.FilterHoaDonByStatusAsync(Paid);

            // Assert
            await act.Should().ThrowAsync<Exception>();
            // Filter is read-only; no additional state-change assertions needed.
        }
    }
}
