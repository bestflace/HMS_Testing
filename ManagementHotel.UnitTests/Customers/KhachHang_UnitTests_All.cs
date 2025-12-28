// Auto-generated improved unit test file for Customer (KhachHang).
// Goals:
// - Match HMS_TestCases_CoverAllSRS_828_Updated.xlsx (Customer / Unit / UT-141..UT-182).
// - Make assertions more "chỉn chu": stricter intent per testcase, clearer arrange/act/assert,
//   verify mock interactions, and avoid "recommended/if needed" wording inside tests.
//
// NOTE: These tests intentionally encode SRS expectations. If production code lacks DTO validation,
// some tests will fail and should be logged as bugs against backend/DTO validation.

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using Xunit;
using ManagementHotel.DTOs.KhachHang;
using ManagementHotel.Repositories.IRepositories;
using ManagementHotel.Services;

namespace ManagementHotel.UnitTests.Customers
{
    /// <summary>
    /// Customer (KhachHang) - Unit tests mapped from HMS_TestCases_CoverAllSRS_828_Updated.xlsx (Module=Customer).
    /// Covers BR-CUS-01..BR-CUS-06 (UT-141..UT-182).
    /// </summary>
    public class KhachHang_UnitTests_All_Improved
    {
        // ---------- Constants (align with service messages in your codebase) ----------
        private const string AddGenericError = "Lỗi khi thêm khách hàng mới";
        private const string DeleteGenericError = "Lỗi khi xóa khách hàng";
        private const string UpdateGenericError = "Lỗi khi cập nhật khách hàng";

        // ---------- Helpers ----------
        private static IList<ValidationResult> ValidateObject(object obj)
        {
            var results = new List<ValidationResult>();
            var ctx = new ValidationContext(obj, serviceProvider: null, items: null);
            Validator.TryValidateObject(obj, ctx, results, validateAllProperties: true);
            return results;
        }

        private static void ShouldHaveAnyValidationError(object dto, string because)
            => ValidateObject(dto).Should().NotBeEmpty(because);

        private static void ShouldHaveNoValidationErrors(object dto)
            => ValidateObject(dto).Should().BeEmpty();

        private static CreateKhachHangRequestDto ValidCreateDto(Action<CreateKhachHangRequestDto>? mutate = null)
        {
            var dto = new CreateKhachHangRequestDto
            {
                HoTen = "Nguyen Van A",
                SoDienThoai = "0912345678",
                TrangThai = "Active",
                CCCD = "012345678901",
                Email = "a@test.com",
                DiaChi = "HCM"
            };
            mutate?.Invoke(dto);
            return dto;
        }

        private static UpdateKhachHangRequest ValidUpdateDto(Action<UpdateKhachHangRequest>? mutate = null)
        {
            var dto = new UpdateKhachHangRequest
            {
                HoTen = "Nguyen Van B",
                SoDienThoai = "0987654321",
                TrangThai = "Active",
                Email = "b@test.com",
                DiaChi = "HN"
            };
            mutate?.Invoke(dto);
            return dto;
        }

        private static FilterKhachHangRequestDto ValidFilterDto(Action<FilterKhachHangRequestDto>? mutate = null)
        {
            var dto = new FilterKhachHangRequestDto
            {
                TenKhachHang = "Nguyen",
                CCCD = "012345678901",
                SoDienThoai = "0912345678",
                TrangThai = "Active"
            };
            mutate?.Invoke(dto);
            return dto;
        }

        private static KhachHangService BuildService(Mock<IKhachHangRepository> repoMock)
            => new KhachHangService(repoMock.Object);

        // =====================================================================
        // BR-CUS-01: FullName required and max 100 chars
        // =====================================================================

        [Fact(DisplayName = "UT-141 (BR-CUS-01): Happy path - FullName valid")]
        public void UT_141_FullName_Valid_Should_Pass_DataAnnotations()
        {
            ShouldHaveNoValidationErrors(ValidCreateDto(d => d.HoTen = "Nguyen Van A"));
        }

        [Theory(DisplayName = "UT-142 (BR-CUS-01): Required missing - FullName null/empty should fail")]
        [InlineData(null)]
        [InlineData("")]
        public void UT_142_FullName_Missing_Should_Fail_DataAnnotations(string? name)
        {
            ShouldHaveAnyValidationError(ValidCreateDto(d => d.HoTen = name), "FullName is required");
        }

        [Fact(DisplayName = "UT-143 (BR-CUS-01): Invalid format rejected (digits/special chars in FullName)")]
        public void UT_143_FullName_InvalidFormat_Should_Fail()
        {
            // SRS expects invalid name format to be rejected.
            ShouldHaveAnyValidationError(ValidCreateDto(d => d.HoTen = "Nguyen123@@"),
                "FullName should reject digits/special chars (implement regex/custom validation)");
        }

        [Fact(DisplayName = "UT-144 (BR-CUS-01): Boundary max - 100 chars ok; 101 chars fail")]
        public void UT_144_FullName_Boundary_Max()
        {
            ShouldHaveNoValidationErrors(ValidCreateDto(d => d.HoTen = new string('A', 100)));
            ShouldHaveAnyValidationError(ValidCreateDto(d => d.HoTen = new string('A', 101)), "max length is 100");
        }

        [Fact(DisplayName = "UT-145 (BR-CUS-01): Boundary min - 1 char ok; whitespace-only fail")]
        public void UT_145_FullName_Boundary_Min()
        {
            ShouldHaveNoValidationErrors(ValidCreateDto(d => d.HoTen = "A"));
            ShouldHaveAnyValidationError(ValidCreateDto(d => d.HoTen = "   "),
                "whitespace-only should be invalid (trim or custom validation)");
        }

        [Fact(DisplayName = "UT-146 (BR-CUS-01): No sensitive info leaked in service exception messages")]
        public async Task UT_146_NoSensitiveInfo_Leak_On_Add_Exception()
        {
            var repo = new Mock<IKhachHangRepository>(MockBehavior.Strict);

            repo.Setup(r => r.IsKhachHangExistsByCCCDAsync(It.IsAny<string>()))
                .ReturnsAsync(false);
            repo.Setup(r => r.AddKhachHangAsync(It.IsAny<CreateKhachHangRequestDto>()))
                .ThrowsAsync(new Exception("SQL Server error: stacktrace..."));

            var service = BuildService(repo);

            Func<Task> act = async () => await service.AddKhachHangAsync(ValidCreateDto());

            var ex = await act.Should().ThrowAsync<Exception>();
            ex.Which.Message.Should().NotContain("SQL").And.NotContain("stacktrace");
            ex.Which.Message.Should().Contain(AddGenericError);

            repo.VerifyAll();
        }

        [Fact(DisplayName = "UT-147 (BR-CUS-01): Exception path - repository throws -> service throws generic error")]
        public async Task UT_147_Add_ExceptionPath_ShouldThrow_Generic()
        {
            var repo = new Mock<IKhachHangRepository>(MockBehavior.Strict);

            repo.Setup(r => r.IsKhachHangExistsByCCCDAsync(It.IsAny<string>()))
                .ReturnsAsync(false);
            repo.Setup(r => r.AddKhachHangAsync(It.IsAny<CreateKhachHangRequestDto>()))
                .ThrowsAsync(new Exception("boom"));

            var service = BuildService(repo);

            Func<Task> act = async () => await service.AddKhachHangAsync(ValidCreateDto());

            (await act.Should().ThrowAsync<Exception>())
                .Which.Message.Should().Contain(AddGenericError);

            repo.VerifyAll();
        }

        // =====================================================================
        // BR-CUS-02: Phone number must be digits and length 8-15
        // =====================================================================

        [Theory(DisplayName = "UT-148 (BR-CUS-02): Happy path - Phone 8-15 digits")]
        [InlineData("01234567")]
        [InlineData("012345678901234")]
        public void UT_148_Phone_Valid_Should_Pass(string phone)
        {
            ShouldHaveNoValidationErrors(ValidCreateDto(d => d.SoDienThoai = phone));
        }

        [Theory(DisplayName = "UT-149 (BR-CUS-02): Required missing - Phone null/empty should fail")]
        [InlineData(null)]
        [InlineData("")]
        public void UT_149_Phone_Missing_Should_Fail(string? phone)
        {
            ShouldHaveAnyValidationError(ValidCreateDto(d => d.SoDienThoai = phone), "Phone is required");
        }

        [Fact(DisplayName = "UT-150 (BR-CUS-02): Invalid format - Phone must be digits only")]
        public void UT_150_Phone_InvalidFormat_Should_Fail()
        {
            ShouldHaveAnyValidationError(ValidCreateDto(d => d.SoDienThoai = "09A12B"),
                "Phone should be digits only and 8-15 length (regex ^\\d{8,15}$)");
        }

        [Fact(DisplayName = "UT-151 (BR-CUS-02): Boundary max - 15 digits ok; 16 digits fail")]
        public void UT_151_Phone_Boundary_Max()
        {
            ShouldHaveNoValidationErrors(ValidCreateDto(d => d.SoDienThoai = new string('1', 15)));
            ShouldHaveAnyValidationError(ValidCreateDto(d => d.SoDienThoai = new string('1', 16)), "max length 15");
        }

        [Fact(DisplayName = "UT-152 (BR-CUS-02): Boundary min - 8 digits ok; 7 digits fail")]
        public void UT_152_Phone_Boundary_Min()
        {
            ShouldHaveNoValidationErrors(ValidCreateDto(d => d.SoDienThoai = new string('1', 8)));
            ShouldHaveAnyValidationError(ValidCreateDto(d => d.SoDienThoai = new string('1', 7)), "min length 8");
        }

        [Fact(DisplayName = "UT-153 (BR-CUS-02): No sensitive info leaked for phone validation failure")]
        public void UT_153_NoSensitiveInfo_Leak_PhoneValidation()
        {
            var results = ValidateObject(ValidCreateDto(d => d.SoDienThoai = "abc"));
            results.Should().NotBeEmpty();
            results.Select(r => r.ErrorMessage ?? "")
                .Should().OnlyContain(msg => !msg.Contains("System.") && !msg.Contains("at "));
        }

        [Fact(DisplayName = "UT-154 (BR-CUS-02): Exception path - filter repo throws -> service throws generic error")]
        public async Task UT_154_Filter_ExceptionPath_ShouldThrow_Generic()
        {
            var repo = new Mock<IKhachHangRepository>(MockBehavior.Strict);
            repo.Setup(r => r.FilterKhachHangAsync(It.IsAny<FilterKhachHangRequestDto>()))
                .ThrowsAsync(new Exception("boom"));

            var service = BuildService(repo);

            Func<Task> act = async () => await service.FilterKhachHangAsync(ValidFilterDto());

            var ex = await act.Should().ThrowAsync<Exception>();
            ex.Which.Message.Should().NotContain("boom");

            repo.VerifyAll();
        }

        // =====================================================================
        // BR-CUS-03: CCCD unique and 12 digits
        // =====================================================================

        [Fact(DisplayName = "UT-155 (BR-CUS-03): Happy path - add customer with unique CCCD")]
        public async Task UT_155_Add_UniqueCCCD_Should_Succeed()
        {
            var repo = new Mock<IKhachHangRepository>(MockBehavior.Strict);

            repo.Setup(r => r.IsKhachHangExistsByCCCDAsync(It.IsAny<string>()))
                .ReturnsAsync(false);
            repo.Setup(r => r.AddKhachHangAsync(It.IsAny<CreateKhachHangRequestDto>()))
                .ReturnsAsync(new KhachHangResponseDto { MaKhachHang = 1, HoTen = "Nguyen", CCCD = "012345678901" });

            var service = BuildService(repo);

            var res = await service.AddKhachHangAsync(ValidCreateDto(d => d.CCCD = "012345678901"));
            res.Should().NotBeNull();
            res.MaKhachHang.Should().Be(1);

            repo.VerifyAll();
        }

        [Theory(DisplayName = "UT-156 (BR-CUS-03): Required missing - CCCD null/empty fails")]
        [InlineData(null)]
        [InlineData("")]
        public void UT_156_CCCD_Missing_Should_Fail_DataAnnotations(string? cccd)
        {
            ShouldHaveAnyValidationError(ValidCreateDto(d => d.CCCD = cccd), "CCCD is required");
        }

        [Theory(DisplayName = "UT-157 (BR-CUS-03): Invalid format - CCCD must be 12 digits")]
        [InlineData("ABC")]
        [InlineData("0123")]
        public void UT_157_CCCD_InvalidFormat_Should_Fail(string cccd)
        {
            ShouldHaveAnyValidationError(ValidCreateDto(d => d.CCCD = cccd), "CCCD should be exactly 12 digits");
        }

        [Fact(DisplayName = "UT-158 (BR-CUS-03): Boundary max - 12 digits ok; 13 digits fail")]
        public void UT_158_CCCD_Boundary_Max()
        {
            ShouldHaveNoValidationErrors(ValidCreateDto(d => d.CCCD = new string('1', 12)));
            ShouldHaveAnyValidationError(ValidCreateDto(d => d.CCCD = new string('1', 13)), "max length 12");
        }

        [Fact(DisplayName = "UT-159 (BR-CUS-03): Boundary min - 12 digits min; 11 digits fail")]
        public void UT_159_CCCD_Boundary_Min()
        {
            ShouldHaveNoValidationErrors(ValidCreateDto(d => d.CCCD = new string('1', 12)));
            ShouldHaveAnyValidationError(ValidCreateDto(d => d.CCCD = new string('1', 11)), "must be 12 digits");
        }

        [Fact(DisplayName = "UT-160 (BR-CUS-03): No sensitive info leaked - duplicate CCCD throws sanitized error")]
        public async Task UT_160_DuplicateCCCD_Should_Throw_Sanitized()
        {
            var repo = new Mock<IKhachHangRepository>(MockBehavior.Strict);

            repo.Setup(r => r.IsKhachHangExistsByCCCDAsync(It.IsAny<string>()))
                .ReturnsAsync(true);

            var service = BuildService(repo);

            Func<Task> act = async () => await service.AddKhachHangAsync(ValidCreateDto(d => d.CCCD = "012345678901"));

            var ex = await act.Should().ThrowAsync<Exception>();
            ex.Which.Message.Should().Contain(AddGenericError).And.NotContain("SELECT");

            repo.Verify(r => r.AddKhachHangAsync(It.IsAny<CreateKhachHangRequestDto>()), Times.Never);
            repo.VerifyAll();
        }

        [Fact(DisplayName = "UT-161 (BR-CUS-03): Exception path - repo throws on Add -> service throws generic error")]
        public async Task UT_161_Add_Exception_ShouldThrow_Generic()
        {
            var repo = new Mock<IKhachHangRepository>(MockBehavior.Strict);

            repo.Setup(r => r.IsKhachHangExistsByCCCDAsync(It.IsAny<string>()))
                .ReturnsAsync(false);
            repo.Setup(r => r.AddKhachHangAsync(It.IsAny<CreateKhachHangRequestDto>()))
                .ThrowsAsync(new Exception("boom"));

            var service = BuildService(repo);

            Func<Task> act = async () => await service.AddKhachHangAsync(ValidCreateDto());

            (await act.Should().ThrowAsync<Exception>())
                .Which.Message.Should().Contain(AddGenericError);

            repo.VerifyAll();
        }

        // =====================================================================
        // BR-CUS-04: Do not delete customers with bookings; set Inactive instead
        // =====================================================================

        [Fact(DisplayName = "UT-162 (BR-CUS-04): Happy path - has booking -> set Inactive and return success")]
        public async Task UT_162_Delete_WithBookings_Should_SetInactive_And_NotDelete()
        {
            var repo = new Mock<IKhachHangRepository>(MockBehavior.Strict);

            repo.Setup(r => r.GetKhachHangByIdAsync(1))
                .ReturnsAsync(new KhachHangResponseDto { MaKhachHang = 1, HoTen = "A", SoDienThoai = "0123456789", CCCD = "012345678901", TrangThai = "Active" });
            repo.Setup(r => r.IsKhachHangHasDatPhongAsync(1)).ReturnsAsync(true);
            repo.Setup(r => r.UpdateKhachHangAsync(1, It.IsAny<UpdateKhachHangRequest>()))
                .ReturnsAsync(new KhachHangResponseDto { MaKhachHang = 1, TrangThai = "Inactive" });

            var service = BuildService(repo);

            var result = await service.DeleteKhachHangAsync(1);

            result.Should().BeTrue();
            repo.Verify(r => r.DeleteKhachHangAsync(It.IsAny<int>()), Times.Never);
            repo.Verify(r => r.UpdateKhachHangAsync(1, It.Is<UpdateKhachHangRequest>(u => u.TrangThai == "Inactive")), Times.Once);
            repo.VerifyAll();
        }

        [Fact(DisplayName = "UT-163 (BR-CUS-04): Required missing - invalid id (<=0) should fail fast")]
        public async Task UT_163_Delete_InvalidId_Should_FailFast()
        {
            var repo = new Mock<IKhachHangRepository>(MockBehavior.Strict);
            var service = BuildService(repo);

            Func<Task> act = async () => await service.DeleteKhachHangAsync(0);

            await act.Should().ThrowAsync<Exception>(); // validation/guard failure
            repo.VerifyNoOtherCalls();
        }

        [Fact(DisplayName = "UT-164 (BR-CUS-04): Invalid input - customer not found throws generic error")]
        public async Task UT_164_Delete_NotFound_Should_Throw_Generic()
        {
            var repo = new Mock<IKhachHangRepository>(MockBehavior.Strict);

            repo.Setup(r => r.GetKhachHangByIdAsync(999)).ReturnsAsync((KhachHangResponseDto?)null);

            var service = BuildService(repo);

            Func<Task> act = async () => await service.DeleteKhachHangAsync(999);

            (await act.Should().ThrowAsync<Exception>())
                .Which.Message.Should().Contain(DeleteGenericError);

            repo.VerifyAll();
        }

        [Fact(DisplayName = "UT-165 (BR-CUS-04): Boundary max - large id handled (not found -> generic error)")]
        public async Task UT_165_Delete_LargeId_Handled()
        {
            var repo = new Mock<IKhachHangRepository>(MockBehavior.Strict);
            repo.Setup(r => r.GetKhachHangByIdAsync(int.MaxValue)).ReturnsAsync((KhachHangResponseDto?)null);

            var service = BuildService(repo);

            Func<Task> act = async () => await service.DeleteKhachHangAsync(int.MaxValue);

            await act.Should().ThrowAsync<Exception>();
            repo.VerifyAll();
        }

        [Fact(DisplayName = "UT-166 (BR-CUS-04): Boundary min - id=1 no bookings -> calls delete")]
        public async Task UT_166_Delete_NoBookings_Should_Call_Delete()
        {
            var repo = new Mock<IKhachHangRepository>(MockBehavior.Strict);

            repo.Setup(r => r.GetKhachHangByIdAsync(1))
                .ReturnsAsync(new KhachHangResponseDto { MaKhachHang = 1, HoTen = "A", CCCD = "012345678901", TrangThai = "Active" });
            repo.Setup(r => r.IsKhachHangHasDatPhongAsync(1)).ReturnsAsync(false);
            repo.Setup(r => r.DeleteKhachHangAsync(1)).ReturnsAsync(true);

            var service = BuildService(repo);

            var res = await service.DeleteKhachHangAsync(1);

            res.Should().BeTrue();
            repo.Verify(r => r.DeleteKhachHangAsync(1), Times.Once);
            repo.VerifyAll();
        }

        [Fact(DisplayName = "UT-167 (BR-CUS-04): No sensitive info leaked in delete failure")]
        public async Task UT_167_Delete_NoSensitiveInfo_Leak()
        {
            var repo = new Mock<IKhachHangRepository>(MockBehavior.Strict);

            repo.Setup(r => r.GetKhachHangByIdAsync(1))
                .ReturnsAsync(new KhachHangResponseDto { MaKhachHang = 1, HoTen = "A", CCCD = "012345678901", TrangThai = "Active" });
            repo.Setup(r => r.IsKhachHangHasDatPhongAsync(1)).ReturnsAsync(false);
            repo.Setup(r => r.DeleteKhachHangAsync(1)).ThrowsAsync(new Exception("SQL boom"));

            var service = BuildService(repo);

            Func<Task> act = async () => await service.DeleteKhachHangAsync(1);

            var ex = await act.Should().ThrowAsync<Exception>();
            ex.Which.Message.Should().NotContain("SQL").And.Contain(DeleteGenericError);

            repo.VerifyAll();
        }

        [Fact(DisplayName = "UT-168 (BR-CUS-04): Exception path - repo throws -> service throws generic error")]
        public async Task UT_168_Delete_ExceptionPath_Generic()
        {
            var repo = new Mock<IKhachHangRepository>(MockBehavior.Strict);

            repo.Setup(r => r.GetKhachHangByIdAsync(1))
                .ReturnsAsync(new KhachHangResponseDto { MaKhachHang = 1, HoTen = "A", CCCD = "012345678901", TrangThai = "Active" });
            repo.Setup(r => r.IsKhachHangHasDatPhongAsync(1)).ReturnsAsync(false);
            repo.Setup(r => r.DeleteKhachHangAsync(1)).ThrowsAsync(new Exception("boom"));

            var service = BuildService(repo);

            Func<Task> act = async () => await service.DeleteKhachHangAsync(1);

            (await act.Should().ThrowAsync<Exception>())
                .Which.Message.Should().Contain(DeleteGenericError);

            repo.VerifyAll();
        }

        // =====================================================================
        // BR-CUS-05: Customer status allowed values {Active, Inactive}
        // =====================================================================

        [Theory(DisplayName = "UT-169 (BR-CUS-05): Happy path - TrangThai Active/Inactive accepted")]
        [InlineData("Active")]
        [InlineData("Inactive")]
        public void UT_169_Status_Valid_Should_Pass(string status)
        {
            ShouldHaveNoValidationErrors(ValidCreateDto(d => d.TrangThai = status));
        }

        [Theory(DisplayName = "UT-170 (BR-CUS-05): Required missing - TrangThai null/empty fails")]
        [InlineData(null)]
        [InlineData("")]
        public void UT_170_Status_Missing_Should_Fail(string? status)
        {
            ShouldHaveAnyValidationError(ValidCreateDto(d => d.TrangThai = status), "Status is required");
        }

        [Fact(DisplayName = "UT-171 (BR-CUS-05): Invalid input - unknown TrangThai rejected")]
        public void UT_171_Status_Invalid_Should_Fail()
        {
            ShouldHaveAnyValidationError(ValidCreateDto(d => d.TrangThai = "UnknownStatus"),
                "Status should only allow Active/Inactive (enum/custom validation)");
        }

        [Fact(DisplayName = "UT-172 (BR-CUS-05): Boundary max - status length sanity (reject overly long)")]
        public void UT_172_Status_Boundary_Max()
        {
            ShouldHaveAnyValidationError(ValidCreateDto(d => d.TrangThai = new string('A', 100)),
                "Status should be constrained (allowed values + reasonable max length)");
        }

        [Fact(DisplayName = "UT-173 (BR-CUS-05): Boundary min - exact 'Active' works")]
        public void UT_173_Status_Boundary_Min()
        {
            ShouldHaveNoValidationErrors(ValidCreateDto(d => d.TrangThai = "Active"));
        }

        [Fact(DisplayName = "UT-174 (BR-CUS-05): No sensitive info leaked in status validation errors")]
        public void UT_174_Status_NoSensitiveInfo_Leak()
        {
            var results = ValidateObject(ValidCreateDto(d => d.TrangThai = "Invalid"));
            results.Should().NotBeEmpty();
            results.Select(r => r.ErrorMessage ?? "")
                .Should().OnlyContain(msg => !msg.Contains("System.") && !msg.Contains("at "));
        }

        [Fact(DisplayName = "UT-175 (BR-CUS-05): Exception path - update non-existent customer throws generic")]
        public async Task UT_175_Update_NotFound_Should_Throw_Generic()
        {
            var repo = new Mock<IKhachHangRepository>(MockBehavior.Strict);

            repo.Setup(r => r.GetKhachHangByIdAsync(999)).ReturnsAsync((KhachHangResponseDto?)null);

            var service = BuildService(repo);

            Func<Task> act = async () => await service.UpdateKhachHangAsync(999, ValidUpdateDto());

            (await act.Should().ThrowAsync<Exception>())
                .Which.Message.Should().Contain(UpdateGenericError);

            repo.VerifyAll();
        }

        // =====================================================================
        // BR-CUS-06: Filter customers by name/CCCD/phone/status
        // =====================================================================

        [Fact(DisplayName = "UT-176 (BR-CUS-06): Happy path - Filter returns list")]
        public async Task UT_176_Filter_Should_Return_List()
        {
            var repo = new Mock<IKhachHangRepository>(MockBehavior.Strict);

            repo.Setup(r => r.FilterKhachHangAsync(It.IsAny<FilterKhachHangRequestDto>()))
                .ReturnsAsync(new List<KhachHangResponseDto> { new KhachHangResponseDto { MaKhachHang = 1 } });

            var service = BuildService(repo);

            var res = await service.FilterKhachHangAsync(ValidFilterDto(f =>
            {
                f.TenKhachHang = "Nguyen";
                f.CCCD = null;
                f.SoDienThoai = null;
                f.TrangThai = null;
            }));

            res.Should().HaveCount(1);
            repo.VerifyAll();
        }

        [Fact(DisplayName = "UT-177 (BR-CUS-06): Required missing - empty filter criteria should be rejected")]
        public void UT_177_Filter_EmptyCriteria_Should_Fail()
        {
            // SRS expects validation error when no criteria is provided.
            ShouldHaveAnyValidationError(new FilterKhachHangRequestDto(),
                "Filter should require at least one criterion (implement IValidatableObject/custom validation)");
        }

        [Fact(DisplayName = "UT-178 (BR-CUS-06): Invalid input - filter CCCD/phone formats rejected")]
        public void UT_178_Filter_InvalidFormats_Should_Fail()
        {
            ShouldHaveAnyValidationError(ValidFilterDto(f => f.CCCD = "ABC"), "invalid CCCD format");
            ShouldHaveAnyValidationError(ValidFilterDto(f => f.SoDienThoai = "09A"), "invalid phone format");
        }

        [Fact(DisplayName = "UT-179 (BR-CUS-06): Boundary max - TenKhachHang max 100")]
        public void UT_179_Filter_Name_Max()
        {
            ShouldHaveNoValidationErrors(ValidFilterDto(f => f.TenKhachHang = new string('A', 100)));
            ShouldHaveAnyValidationError(ValidFilterDto(f => f.TenKhachHang = new string('A', 101)), "max length 100");
        }

        [Fact(DisplayName = "UT-180 (BR-CUS-06): Boundary min - one field minimal")]
        public void UT_180_Filter_MinimalCriteria_Should_Pass()
        {
            ShouldHaveNoValidationErrors(new FilterKhachHangRequestDto { CCCD = "012345678901" });
        }

        [Fact(DisplayName = "UT-181 (BR-CUS-06): No sensitive info leaked - filter errors")]
        public void UT_181_Filter_NoSensitiveInfo()
        {
            var results = ValidateObject(new FilterKhachHangRequestDto { CCCD = new string('A', 1000) });
            results.Should().NotBeEmpty();
            results.Select(r => r.ErrorMessage ?? "")
                .Should().OnlyContain(msg => !msg.Contains("System.") && !msg.Contains("at "));
        }

        [Fact(DisplayName = "UT-182 (BR-CUS-06): Exception path - service bubbles/sanitizes repo exceptions for filter")]
        public async Task UT_182_Filter_Exception_Bubbles()
        {
            var repo = new Mock<IKhachHangRepository>(MockBehavior.Strict);

            repo.Setup(r => r.FilterKhachHangAsync(It.IsAny<FilterKhachHangRequestDto>()))
                .ThrowsAsync(new Exception("boom"));

            var service = BuildService(repo);

            Func<Task> act = async () => await service.FilterKhachHangAsync(ValidFilterDto());

            var ex = await act.Should().ThrowAsync<Exception>();
            ex.Which.Message.Should().NotContain("boom");

            repo.VerifyAll();
        }
    }
}
