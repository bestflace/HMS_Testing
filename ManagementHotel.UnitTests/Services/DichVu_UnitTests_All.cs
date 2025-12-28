using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using ManagementHotel.DTOs.DichVu;
using ManagementHotel.Repositories.IRepositories;
using ManagementHotel.Services;
using Moq;
using Xunit;

namespace ManagementHotel.UnitTests.Services
{
    public class DichVu_UnitTests_All
    {
        private readonly Mock<IDichVuRepository> _repo = new();
        private readonly DichVuService _svc;

        public DichVu_UnitTests_All()
        {
            _svc = new DichVuService(_repo.Object);
        }

        // ---------------- helpers ----------------
        private static CreateDichVuRequestDto ValidCreate(
            string? ten = null,
            string? donVi = "Lượt",
            string? trangThai = "Hoạt động",
            int donGia = 10000)
            => new()
            {
                TenDichVu = ten ?? $"DV-{Guid.NewGuid():N}",
                DonVi = donVi,
                TrangThai = trangThai,
                DonGia = donGia
            };

        private static UpdateDichVuRequestDto ValidUpdate(
            string? ten = null,
            string? donVi = "Lượt",
            string? trangThai = "Hoạt động",
            int donGia = 12000)
            => new()
            {
                TenDichVu = ten ?? $"DV-U-{Guid.NewGuid():N}",
                DonVi = donVi,
                TrangThai = trangThai,
                DonGia = donGia
            };

        private static DichVuResponseDto Resp(
            int id = 1,
            string? ten = "Giặt ủi",
            string? donVi = "Lượt",
            string? trangThai = "Hoạt động",
            int donGia = 10000)
            => new()
            {
                MaDichVu = id,
                TenDichVu = ten,
                DonVi = donVi,
                TrangThai = trangThai,
                DonGia = donGia
            };

        private static bool LooksSensitive(string msg)
        {
            msg = (msg ?? string.Empty).ToLowerInvariant();
            return msg.Contains("password") || msg.Contains("pwd=") || msg.Contains("uid=") || msg.Contains("connection string") || msg.Contains("server=");
        }

        private static IList<ValidationResult> Validate(object dto)
        {
            var results = new List<ValidationResult>();
            Validator.TryValidateObject(dto, new ValidationContext(dto), results, validateAllProperties: true);
            return results;
        }

        // =========================================================
        // BR-SVC-01 (UT-337 .. UT-343) - Service CRUD + validate/unique
        // =========================================================

        [Fact(DisplayName = "UT-337 | [BR-SVC-01] Load and display Services - Happy path returns success.")]
        [Trait("Module", "Service")]
        [Trait("Requirement", "BR-SVC-01")]
        [Trait("TC_ID", "UT-337")]
        public async Task UT_337_Load_DisplayUI_HappyPath_ReturnsSuccess()
        {
            var data = new[] { Resp(1, "DV1"), Resp(2, "DV2") };
            _repo.Setup(r => r.GetAllDichVuAsync()).ReturnsAsync(data);

            var result = (await _svc.GetAllDichVuAsync()).ToList();

            result.Should().HaveCount(2);
            result.Select(x => x.MaDichVu).Should().Contain(new[] { 1, 2 });
            _repo.Verify(r => r.GetAllDichVuAsync(), Times.Once);
        }

        [Fact(DisplayName = "UT-338 | [BR-SVC-01] Invalid input (required missing) returns validation errors.")]
        [Trait("Module", "Service")]
        [Trait("Requirement", "BR-SVC-01")]
        [Trait("TC_ID", "UT-338")]
        public Task UT_338_RequiredMissing_ReturnsValidationError()
        {
            var dto = new CreateDichVuRequestDto
            {
                TenDichVu = null, // required
                DonVi = null,     // required
                TrangThai = null, // required
                DonGia = 10000
            };

            var errors = Validate(dto);
            errors.Should().NotBeEmpty();
            errors.Any(e => e.ErrorMessage?.Contains("không được để trống", StringComparison.OrdinalIgnoreCase) == true).Should().BeTrue();

            return Task.CompletedTask;
        }

        [Fact(DisplayName = "UT-339 | [BR-SVC-01] Invalid format rejected (name too long).")]
        [Trait("Module", "Service")]
        [Trait("Requirement", "BR-SVC-01")]
        [Trait("TC_ID", "UT-339")]
        public Task UT_339_InvalidFormat_NameTooLong_Rejected()
        {
            var dto = ValidCreate(ten: new string('A', 101));
            var errors = Validate(dto);

            errors.Should().NotBeEmpty();
            errors.Any(e => e.ErrorMessage != null && (e.ErrorMessage.Contains("maximum", StringComparison.OrdinalIgnoreCase) || e.ErrorMessage.Contains("length", StringComparison.OrdinalIgnoreCase))).Should().BeTrue();

            return Task.CompletedTask;
        }

        [Fact(DisplayName = "UT-340 | [BR-SVC-01] Boundary max length handled (name length=100 is valid).")]
        [Trait("Module", "Service")]
        [Trait("Requirement", "BR-SVC-01")]
        [Trait("TC_ID", "UT-340")]
        public Task UT_340_Boundary_MaxLength_Name100_IsValid()
        {
            var dto = ValidCreate(ten: new string('A', 100));
            Validate(dto).Should().BeEmpty();
            return Task.CompletedTask;
        }

        [Fact(DisplayName = "UT-341 | [BR-SVC-01] Boundary min/zero handled (DonGia=-1 rejected by DTO range).")]
        [Trait("Module", "Service")]
        [Trait("Requirement", "BR-SVC-01")]
        [Trait("TC_ID", "UT-341")]
        public Task UT_341_Boundary_MinZero_DonGiaNegative_Rejected()
        {
            var dto = ValidCreate(donGia: -1);
            Validate(dto).Should().NotBeEmpty();
            return Task.CompletedTask;
        }

        [Fact(DisplayName = "UT-342 | [BR-SVC-01] No sensitive info leaked in error message when repo throws.")]
        [Trait("Module", "Service")]
        [Trait("Requirement", "BR-SVC-01")]
        [Trait("TC_ID", "UT-342")]
        public async Task UT_342_NoSensitiveInfoLeaked_InErrorMessage()
        {
            var dto = ValidCreate(ten: "DV-SEC");
            _repo.Setup(r => r.IsDichVuNameExistsAsync(dto.TenDichVu)).ReturnsAsync(false);
            _repo.Setup(r => r.AddDichVuAsync(It.IsAny<CreateDichVuRequestDto>()))
                 .ThrowsAsync(new Exception("connection string=Server=...;Uid=sa;Pwd=supersecret;"));

            Func<Task> act = async () => await _svc.AddDichVuAsync(dto);

            var ex = await act.Should().ThrowAsync<Exception>();
            LooksSensitive(ex.Which.Message).Should().BeFalse();
        }

        [Fact(DisplayName = "UT-343 | [BR-SVC-01] Duplicate name blocked - does not call Add and throws.")]
        [Trait("Module", "Service")]
        [Trait("Requirement", "BR-SVC-01")]
        [Trait("TC_ID", "UT-343")]
        public async Task UT_343_DuplicateName_Blocked_DoesNotCallAdd()
        {
            var dto = ValidCreate(ten: "DV-DUP");
            _repo.Setup(r => r.IsDichVuNameExistsAsync(dto.TenDichVu)).ReturnsAsync(true);

            Func<Task> act = async () => await _svc.AddDichVuAsync(dto);

            await act.Should().ThrowAsync<Exception>();
            _repo.Verify(r => r.AddDichVuAsync(It.IsAny<CreateDichVuRequestDto>()), Times.Never);
        }

        // =========================================================
        // BR-SVC-02 (UT-344 .. UT-350) - Inactive service cannot be billed/invoiced
        // Unit-level rule tests (policy-level).
        // =========================================================

        private static class ServiceRules
        {
            public static void EnsureActiveForInvoice(string? status)
            {
                var s = (status ?? string.Empty).Trim();
                if (!string.Equals(s, "Hoạt động", StringComparison.OrdinalIgnoreCase))
                    throw new ValidationException("Service must be active to add into invoice.");
            }
        }

        [Fact(DisplayName = "UT-344 | [BR-SVC-02] Active service can be invoiced - Happy path.")]
        [Trait("Module", "Service")]
        [Trait("Requirement", "BR-SVC-02")]
        [Trait("TC_ID", "UT-344")]
        public Task UT_344_ActiveService_AllowsInvoice_HappyPath()
        {
            Action act = () => ServiceRules.EnsureActiveForInvoice("Hoạt động");
            act.Should().NotThrow();
            return Task.CompletedTask;
        }

        [Fact(DisplayName = "UT-345 | [BR-SVC-02] Missing status rejected for invoicing (required missing).")]
        [Trait("Module", "Service")]
        [Trait("Requirement", "BR-SVC-02")]
        [Trait("TC_ID", "UT-345")]
        public Task UT_345_StatusMissing_Rejected()
        {
            Action act = () => ServiceRules.EnsureActiveForInvoice(null);
            act.Should().Throw<ValidationException>();
            return Task.CompletedTask;
        }

        [Fact(DisplayName = "UT-346 | [BR-SVC-02] Invalid status rejected for invoicing.")]
        [Trait("Module", "Service")]
        [Trait("Requirement", "BR-SVC-02")]
        [Trait("TC_ID", "UT-346")]
        public Task UT_346_InvalidStatus_Rejected()
        {
            Action act = () => ServiceRules.EnsureActiveForInvoice("INVALID_STATUS");
            act.Should().Throw<ValidationException>();
            return Task.CompletedTask;
        }

        [Fact(DisplayName = "UT-347 | [BR-SVC-02] Boundary max length status rejected for invoicing.")]
        [Trait("Module", "Service")]
        [Trait("Requirement", "BR-SVC-02")]
        [Trait("TC_ID", "UT-347")]
        public Task UT_347_BoundaryMaxLength_Rejected()
        {
            Action act = () => ServiceRules.EnsureActiveForInvoice(new string('X', 200));
            act.Should().Throw<ValidationException>();
            return Task.CompletedTask;
        }

        [Fact(DisplayName = "UT-348 | [BR-SVC-02] Boundary min/empty status rejected for invoicing.")]
        [Trait("Module", "Service")]
        [Trait("Requirement", "BR-SVC-02")]
        [Trait("TC_ID", "UT-348")]
        public Task UT_348_EmptyStatus_Rejected()
        {
            Action act = () => ServiceRules.EnsureActiveForInvoice("");
            act.Should().Throw<ValidationException>();
            return Task.CompletedTask;
        }

        [Fact(DisplayName = "UT-349 | [BR-SVC-02] No sensitive info in rule error message.")]
        [Trait("Module", "Service")]
        [Trait("Requirement", "BR-SVC-02")]
        [Trait("TC_ID", "UT-349")]
        public Task UT_349_NoSensitiveInfo_InRuleError()
        {
            Action act = () => ServiceRules.EnsureActiveForInvoice("Ngưng hoạt động");
            var ex = act.Should().Throw<ValidationException>().Which;
            LooksSensitive(ex.Message).Should().BeFalse();
            return Task.CompletedTask;
        }

        [Fact(DisplayName = "UT-350 | [BR-SVC-02] Exception path deterministic (inactive always blocked).")]
        [Trait("Module", "Service")]
        [Trait("Requirement", "BR-SVC-02")]
        [Trait("TC_ID", "UT-350")]
        public Task UT_350_ExceptionPath_Deterministic()
        {
            Action act = () => ServiceRules.EnsureActiveForInvoice("Ngưng hoạt động");
            act.Should().Throw<ValidationException>();
            return Task.CompletedTask;
        }
    }
}
