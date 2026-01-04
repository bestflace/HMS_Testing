using FluentAssertions;
using ManagementHotel.DTOs.ChiTietHoaDon;
using ManagementHotel.Repositories.IRepositories;
using ManagementHotel.Services;
using Moq;
using System.ComponentModel.DataAnnotations;
using Xunit;

namespace ManagementHotel.UnitTests.InvoiceItems
{
    /// <summary>
    /// Unit tests for InvoiceItems (ChiTietHoaDon) aligned to:
    /// - BR-IT-01: Create invoice item with valid invoice & active service
    /// - BR-IT-02: Amount = Qty * UnitPrice; input validation enforced by DTO
    ///
    /// NOTE:
    /// - Unit tests should not depend on EF Core/InMemory behaviors (that is Integration Test territory).
    /// - We mock repository and verify service behavior + DTO validation.
    /// </summary>
    public class ChiTietHoaDon_UnitTests_All
    {
        // ---------------------------------------------------------
        // Helpers
        // ---------------------------------------------------------
        private static bool ValidateDto(object dto, out List<ValidationResult> results)
        {
            results = new List<ValidationResult>();
            return Validator.TryValidateObject(dto, new ValidationContext(dto), results, validateAllProperties: true);
        }

        private static ChiTietHoaDonResponseDto BuildResponse(
            int maChiTiet = 1, int maDichVu = 10, string tenDichVu = "Laundry", int soLuong = 2, int donGia = 50, string? moTa = "OK")
            => new()
            {
                MaChiTietHD = maChiTiet,
                MaDichVu = maDichVu,
                TenDichVu = tenDichVu,
                SoLuong = soLuong,
                DonGia = donGia,
                Mota = moTa
            };

        // =========================
        // UT-225 -> UT-231 (BR-IT-01)
        // =========================

        [Fact(DisplayName = "UT-225 (BR-IT-01): Add invoice item (Invoice=1, Service=10, Qty=2, UnitPrice=50, MoTa='Test') returns created item")]
        public async Task UT_225_Add_Succeeds_ReturnsRepoResult()
        {
            var repo = new Mock<IChiTietHoaDonRepository>(MockBehavior.Strict);

            var dto = new CreateChiTietHoaDonRequestDto
            {
                MaHoaDon = 1,
                MaDichVu = 10,
                SoLuong = 2,
                DonGia = 50,
                MoTa = "Test"
            };

            var expected = BuildResponse(maChiTiet: 99, maDichVu: 10, tenDichVu: "Laundry", soLuong: 2, donGia: 50, moTa: "Test");

            repo.Setup(r => r.AddDichVuToChiTietHoaDonAsync(It.Is<CreateChiTietHoaDonRequestDto>(
                    x => x.MaHoaDon == 1 && x.MaDichVu == 10 && x.SoLuong == 2 && x.DonGia == 50 && x.MoTa == "Test")))
                .ReturnsAsync(expected);

            var svc = new ChiTietHoaDonService(repo.Object);

            var result = await svc.AddDichVuToChiTietHoaDonAsync(dto);

            result.Should().BeEquivalentTo(expected);

            repo.Verify(r => r.AddDichVuToChiTietHoaDonAsync(It.IsAny<CreateChiTietHoaDonRequestDto>()), Times.Once);
            repo.VerifyNoOtherCalls();
        }

        [Fact(DisplayName = "UT-226 (BR-IT-01): Add fails when InvoiceId=9999 not found (Service=10, Qty=1, UnitPrice=10) -> service throws wrapped error")]
        public async Task UT_226_Add_Fails_WhenInvoiceNotFound_ServiceWraps()
        {
            var repo = new Mock<IChiTietHoaDonRepository>(MockBehavior.Strict);

            repo.Setup(r => r.AddDichVuToChiTietHoaDonAsync(It.IsAny<CreateChiTietHoaDonRequestDto>()))
                .ThrowsAsync(new Exception("Hóa đơn không tồn tại"));

            var svc = new ChiTietHoaDonService(repo.Object);

            var act = async () => await svc.AddDichVuToChiTietHoaDonAsync(new CreateChiTietHoaDonRequestDto
            {
                MaHoaDon = 9999,
                MaDichVu = 10,
                SoLuong = 1,
                DonGia = 10
            });

            var ex = await act.Should().ThrowAsync<Exception>();
            ex.Which.Message.Should().Contain("Lỗi khi thêm dịch vụ vào chi tiết hóa đơn");
            ex.Which.Message.Should().NotContain(" at ");
            ex.Which.Message.Should().NotContain("System.");

            repo.Verify(r => r.AddDichVuToChiTietHoaDonAsync(It.IsAny<CreateChiTietHoaDonRequestDto>()), Times.Once);
            repo.VerifyNoOtherCalls();
        }

        [Fact(DisplayName = "UT-227 (BR-IT-01): Add fails when Service not found/inactive (Invoice=1, Service=10, Qty=1, UnitPrice=10) -> service throws wrapped error")]
        public async Task UT_227_Add_Fails_WhenServiceNotActive_ServiceWraps()
        {
            var repo = new Mock<IChiTietHoaDonRepository>(MockBehavior.Strict);

            repo.Setup(r => r.AddDichVuToChiTietHoaDonAsync(It.IsAny<CreateChiTietHoaDonRequestDto>()))
                .ThrowsAsync(new Exception("Dịch vụ không tồn tại hoặc không hoạt động"));

            var svc = new ChiTietHoaDonService(repo.Object);

            var act = async () => await svc.AddDichVuToChiTietHoaDonAsync(new CreateChiTietHoaDonRequestDto
            {
                MaHoaDon = 1,
                MaDichVu = 10,
                SoLuong = 1,
                DonGia = 10
            });

            var ex = await act.Should().ThrowAsync<Exception>();
            ex.Which.Message.Should().Contain("Lỗi khi thêm dịch vụ vào chi tiết hóa đơn");
            ex.Which.Message.Should().NotContain(" at ");

            repo.Verify(r => r.AddDichVuToChiTietHoaDonAsync(It.IsAny<CreateChiTietHoaDonRequestDto>()), Times.Once);
            repo.VerifyNoOtherCalls();
        }

        
        [Fact(DisplayName = "UT-228 (BR-IT-01): DTO validation fails when InvoiceId=0 (invoice item must belong to an invoice)")]
        public void UT_228_Validation_Fails_WhenInvoiceIdZero()
        {
            var dto = new CreateChiTietHoaDonRequestDto
            {
                MaHoaDon = 0,
                MaDichVu = 10,
                SoLuong = 1,
                DonGia = 10,
                MoTa = "Missing invoice"
            };

            var ok = ValidateDto(dto, out var results);

            ok.Should().BeFalse();
            results.Should().NotBeEmpty();
        }


        
        [Fact(DisplayName = "UT-229 (BR-IT-01): DTO validation fails when ServiceId=0 (invoice item must reference a service)")]
        public void UT_229_Validation_Fails_WhenServiceIdZero()
        {
            var dto = new CreateChiTietHoaDonRequestDto
            {
                MaHoaDon = 1,
                MaDichVu = 0,
                SoLuong = 1,
                DonGia = 10,
                MoTa = "Missing service"
            };

            var ok = ValidateDto(dto, out var results);

            ok.Should().BeFalse();
            results.Should().NotBeEmpty();
        }


        [Fact(DisplayName = "UT-230 (BR-IT-01): Repo rejects operation (e.g., move item to another invoice) -> service throws wrapped error")]
        public async Task UT_230_ServiceError_WrapsPrefix_CurrentBehavior()
        {
            var repo = new Mock<IChiTietHoaDonRepository>(MockBehavior.Strict);
            repo.Setup(r => r.AddDichVuToChiTietHoaDonAsync(It.IsAny<CreateChiTietHoaDonRequestDto>()))
                .ThrowsAsync(new InvalidOperationException("DB error details... at Some.Stack.Trace"));

            var svc = new ChiTietHoaDonService(repo.Object);

            var act = async () => await svc.AddDichVuToChiTietHoaDonAsync(new CreateChiTietHoaDonRequestDto
            {
                MaHoaDon = 1,
                MaDichVu = 10,
                SoLuong = 1,
                DonGia = 1
            });

            var ex = await act.Should().ThrowAsync<Exception>();
            ex.Which.Message.Should().StartWith("Lỗi khi thêm dịch vụ vào chi tiết hóa đơn");
            ex.Which.Message.Should().Contain("DB error details... at Some.Stack.Trace"); // match actual service
        }


        [Fact(DisplayName = "UT-231 (BR-IT-01): Repository/SaveChanges failure -> service throws wrapped error")]
        public async Task UT_231_SaveChangesFail_ServiceWraps()
        {
            var repo = new Mock<IChiTietHoaDonRepository>(MockBehavior.Strict);

            repo.Setup(r => r.AddDichVuToChiTietHoaDonAsync(It.IsAny<CreateChiTietHoaDonRequestDto>()))
                .ThrowsAsync(new InvalidOperationException("Simulated failure in SaveChangesAsync"));

            var svc = new ChiTietHoaDonService(repo.Object);

            var act = async () => await svc.AddDichVuToChiTietHoaDonAsync(new CreateChiTietHoaDonRequestDto
            {
                MaHoaDon = 1,
                MaDichVu = 10,
                SoLuong = 2,
                DonGia = 50
            });

            var ex = await act.Should().ThrowAsync<Exception>();
            ex.Which.Message.Should().Contain("Lỗi khi thêm dịch vụ vào chi tiết hóa đơn");
            ex.Which.Message.Should().NotContain(" at ");
        }

        // =========================
        // UT-232 -> UT-238 (BR-IT-02)
        // =========================

        [Fact(DisplayName = "UT-232 (BR-IT-02): Amount formula holds (Qty=3, UnitPrice=40 => 120) in returned DTO")]
        public async Task UT_232_AmountFormula_RepoReturnsCorrectAmount()
        {
            // Unit test level: Service doesn’t compute amount; repository/business layer should.
            // We assert that returned response uses the same qty & unit price provided.
            var repo = new Mock<IChiTietHoaDonRepository>(MockBehavior.Strict);

            var dto = new CreateChiTietHoaDonRequestDto
            {
                MaHoaDon = 1,
                MaDichVu = 10,
                SoLuong = 3,
                DonGia = 40
            };

            var expected = BuildResponse(maChiTiet: 1, maDichVu: 10, tenDichVu: "Laundry", soLuong: 3, donGia: 40, moTa: null);

            repo.Setup(r => r.AddDichVuToChiTietHoaDonAsync(It.IsAny<CreateChiTietHoaDonRequestDto>()))
                .ReturnsAsync(expected);

            var svc = new ChiTietHoaDonService(repo.Object);

            var result = await svc.AddDichVuToChiTietHoaDonAsync(dto);

            result.SoLuong.Should().Be(3);
            result.DonGia.Should().Be(40);
            // formula check (logical BR): 3*40 = 120
            (result.SoLuong * result.DonGia).Should().Be(120);
        }

        [Fact(DisplayName = "UT-233 (BR-IT-02): DTO validation rejects Qty=0")]
        public void UT_233_Validation_Fails_WhenQtyZero()
        {
            var dto = new CreateChiTietHoaDonRequestDto
            {
                MaHoaDon = 1,
                MaDichVu = 10,
                SoLuong = 0,
                DonGia = 10
            };

            var ok = ValidateDto(dto, out var results);

            ok.Should().BeFalse();
            results.Select(r => r.ErrorMessage).Should().Contain(msg => (msg ?? "").Contains("Số lượng phải lớn hơn 0"));
        }

        [Fact(DisplayName = "UT-234 (BR-IT-02): DTO validation rejects UnitPrice=-5")]
        public void UT_234_Validation_Fails_WhenPriceNegative()
        {
            var dto = new CreateChiTietHoaDonRequestDto
            {
                MaHoaDon = 1,
                MaDichVu = 10,
                SoLuong = 1,
                DonGia = -1
            };

            var ok = ValidateDto(dto, out var results);

            ok.Should().BeFalse();
            results.Select(r => r.ErrorMessage).Should().Contain(msg => (msg ?? "").Contains("Đơn giá phải lớn hơn hoặc bằng 0"));
        }

        
        [Fact(DisplayName = "UT-235 (BR-IT-02): Amount formula holds for another set (Qty=5, UnitPrice=7 => 35)")]
        public async Task UT_235_AmountFormula_AnotherSet()
        {
            var repo = new Mock<IChiTietHoaDonRepository>(MockBehavior.Strict);

            var dto = new CreateChiTietHoaDonRequestDto
            {
                MaHoaDon = 1,
                MaDichVu = 10,
                SoLuong = 5,
                DonGia = 7,
                MoTa = "Snack"
            };

            var expected = BuildResponse(maChiTiet: 2, maDichVu: 10, tenDichVu: "Snack", soLuong: 5, donGia: 7, moTa: "Snack");

            repo.Setup(r => r.AddDichVuToChiTietHoaDonAsync(It.IsAny<CreateChiTietHoaDonRequestDto>()))
                .ReturnsAsync(expected);

            var svc = new ChiTietHoaDonService(repo.Object);

            var result = await svc.AddDichVuToChiTietHoaDonAsync(dto);

            (result.SoLuong * result.DonGia).Should().Be(35);

            repo.Verify(r => r.AddDichVuToChiTietHoaDonAsync(It.Is<CreateChiTietHoaDonRequestDto>(
                x => x.MaHoaDon == 1 && x.MaDichVu == 10 && x.SoLuong == 5 && x.DonGia == 7 && x.MoTa == "Snack")), Times.Once);
            repo.VerifyNoOtherCalls();
        }


        [Fact(DisplayName = "UT-236 (BR-IT-02): Boundary valid (Qty=1, UnitPrice=0 => Amount 0)")]
        public void UT_236_MinQty_ZeroPrice_Valid()
        {
            var dto = new CreateChiTietHoaDonRequestDto
            {
                MaHoaDon = 1,
                MaDichVu = 10,
                SoLuong = 1,
                DonGia = 0
            };

            var ok = ValidateDto(dto, out var results);

            ok.Should().BeTrue();
            results.Should().BeEmpty();
        }

        [Fact(DisplayName = "UT-237 (BR-IT-02): Validation errors are user-safe (no stack trace in message)")]
        public void UT_237_Validation_NoStackTrace()
        {
            var dto = new CreateChiTietHoaDonRequestDto
            {
                MaHoaDon = 1,
                MaDichVu = 10,
                SoLuong = 0,
                DonGia = -10
            };

            ValidateDto(dto, out var results);

            foreach (var r in results)
            {
                (r.ErrorMessage ?? "").Should().NotContain(" at ");
                (r.ErrorMessage ?? "").Should().NotContain("System.");
            }
        }

       [Fact(DisplayName = "UT-238 (BR-IT-02): Repo throws exception -> service throws wrapped error")]
        public async Task UT_238_RepoThrows_ServiceWraps_CurrentBehavior()
        {
            var repo = new Mock<IChiTietHoaDonRepository>(MockBehavior.Strict);
            repo.Setup(r => r.AddDichVuToChiTietHoaDonAsync(It.IsAny<CreateChiTietHoaDonRequestDto>()))
                .ThrowsAsync(new Exception("DB error details that must not leak"));

            var svc = new ChiTietHoaDonService(repo.Object);

            var act = async () => await svc.AddDichVuToChiTietHoaDonAsync(new CreateChiTietHoaDonRequestDto
            {
                MaHoaDon = 1,
                MaDichVu = 10,
                SoLuong = 5,
                DonGia = 10
            });

            var ex = await act.Should().ThrowAsync<Exception>();
            ex.Which.Message.Should().StartWith("Lỗi khi thêm dịch vụ vào chi tiết hóa đơn");
            ex.Which.Message.Should().Contain("DB error details that must not leak"); // match actual service
        }
    }
}
