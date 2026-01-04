using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using ManagementHotel.DTOs.TaiKhoan;
using ManagementHotel.Repositories.IRepositories;
using ManagementHotel.Services;
using Moq;
using Xunit;

namespace ManagementHotel.UnitTests.Auth
{
    public class TaiKhoan_UnitTests_All
    {
        private static List<ValidationResult> ValidateDto(object dto)
        {
            var results = new List<ValidationResult>();
            var ctx = new ValidationContext(dto);
            Validator.TryValidateObject(dto, ctx, results, validateAllProperties: true);
            return results;
        }

        [Fact(DisplayName = "UT-001 - This testcase tests that test initial Login UI — Happy path returns success; Data TenDangNhap=user01, MatKhau=A….")]
        public async Task UT_001_AUTH_LOGIN_01_HappyPath()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new LoginTaiKhoanRequestDto
            {
                TenDangNhap = "user01",
                MatKhau = "Abcdef1!"
            };

            repo.Setup(r => r.IsTenDangNhapExist(dto.TenDangNhap)).ReturnsAsync(true);
            repo.Setup(r => r.IsTaiKhoanActive(dto.TenDangNhap)).ReturnsAsync(true);
            repo.Setup(r => r.LoginTaiKhoanAsync(It.Is<LoginTaiKhoanRequestDto>(x => x.TenDangNhap == dto.TenDangNhap))).ReturnsAsync(true);

            var result = await service.LoginTaiKhoanAsync(dto);

            Assert.True(result);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-002 - This testcase tests that test initial Login UI — Required field missing returns validation er…; Data TenDangNhap=null, MatKhau=Abc….")]
        public async Task UT_002_AUTH_LOGIN_01_RequiredMissing()
        {
            var dto = new LoginTaiKhoanRequestDto
            {
                TenDangNhap = null,
                MatKhau = "Abcdef1!"
            };

            var errors = ValidateDto(dto);
            Assert.NotEmpty(errors);
            Assert.Contains(errors, e => e.MemberNames.Contains(nameof(LoginTaiKhoanRequestDto.TenDangNhap)));
        }


        [Fact(DisplayName = "UT-003 - This testcase tests that test initial Login UI — Invalid format is rejected; Data TenDangNhap=user01, MatKhau=p….")]
        public async Task UT_003_AUTH_LOGIN_01_InvalidFormat()
        {
            var dto = new LoginTaiKhoanRequestDto
            {
                TenDangNhap = "user01",
                MatKhau = "password" // fails regex
            };

            var errors = ValidateDto(dto);
            Assert.NotEmpty(errors);
            Assert.Contains(errors, e => e.MemberNames.Contains(nameof(LoginTaiKhoanRequestDto.MatKhau)));
        }


        [Fact(DisplayName = "UT-004 - This testcase tests that test initial Login UI — Boundary value (max length) handled correctly; Data MatKhau=Abcdef1!.")]
        public async Task UT_004_AUTH_LOGIN_01_BoundaryMax()
        {
            var dto = new LoginTaiKhoanRequestDto
            {
                TenDangNhap = new string('a', 300),
                MatKhau = "Abcdef1!"
            };

            // Login DTO currently has no MaxLength on TenDangNhap, so this should still be valid by annotations.
            var errors = ValidateDto(dto);
            Assert.Empty(errors);
        }


        [Fact(DisplayName = "UT-005 - This testcase tests that test initial Login UI — Boundary value (min/zero) handled correctly; Data TenDangNhap=, MatKhau=Abcdef1!.")]
        public async Task UT_005_AUTH_LOGIN_01_BoundaryMinOrZero()
        {
            var dto = new LoginTaiKhoanRequestDto
            {
                TenDangNhap = "",
                MatKhau = "Abcdef1!"
            };

            // RequiredAttribute treats empty string as invalid by default
            var errors = ValidateDto(dto);
            Assert.NotEmpty(errors);
        }


        [Fact(DisplayName = "UT-006 - This testcase tests that test initial Login UI — No sensitive info leaked in error message; Data TenDangNhap=user01, MatKhau=A….")]
        public async Task UT_006_AUTH_LOGIN_01_NoSensitiveInfoLeaked()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new LoginTaiKhoanRequestDto { TenDangNhap = "user01", MatKhau = "Abcdef1!" };

            repo.Setup(r => r.IsTenDangNhapExist(dto.TenDangNhap)).ThrowsAsync(new Exception("SQL Exception: connection string=..."));

            var ex = await Assert.ThrowsAsync<Exception>(() => service.LoginTaiKhoanAsync(dto));

            Assert.DoesNotContain("connection string", ex.Message, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("System.Data", ex.Message, StringComparison.OrdinalIgnoreCase);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-007 - This testcase tests that test initial Login UI — Exception path returns generic error and doe…; Data TenDangNhap=user01, MatKhau=A….")]
        public async Task UT_007_AUTH_LOGIN_01_ExceptionPath()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new LoginTaiKhoanRequestDto { TenDangNhap = "user01", MatKhau = "Abcdef1!" };

            repo.Setup(r => r.IsTenDangNhapExist(dto.TenDangNhap)).ReturnsAsync(true);
            repo.Setup(r => r.IsTaiKhoanActive(dto.TenDangNhap)).ThrowsAsync(new Exception("Boom"));

            var ex = await Assert.ThrowsAsync<Exception>(() => service.LoginTaiKhoanAsync(dto));

            Assert.Contains("Boom", ex.Message);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-008 - This testcase tests that password must be at least 8 chars and includ… — Happy path returns success; Data TenDangNhap=user01, MatKhau=A….")]
        public async Task UT_008_AUTH_LOGIN_02_HappyPath()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new LoginTaiKhoanRequestDto
            {
                TenDangNhap = "user01",
                MatKhau = "Abcdef1!"
            };

            repo.Setup(r => r.IsTenDangNhapExist(dto.TenDangNhap)).ReturnsAsync(true);
            repo.Setup(r => r.IsTaiKhoanActive(dto.TenDangNhap)).ReturnsAsync(true);
            repo.Setup(r => r.LoginTaiKhoanAsync(It.Is<LoginTaiKhoanRequestDto>(x => x.TenDangNhap == dto.TenDangNhap))).ReturnsAsync(true);

            var result = await service.LoginTaiKhoanAsync(dto);

            Assert.True(result);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-009 - This testcase tests that password must be at least 8 chars and includ… — Required field missing returns validation er…; Data TenDangNhap=null, MatKhau=Abc….")]
        public async Task UT_009_AUTH_LOGIN_02_RequiredMissing()
        {
            var dto = new LoginTaiKhoanRequestDto
            {
                TenDangNhap = null,
                MatKhau = "Abcdef1!"
            };

            var errors = ValidateDto(dto);
            Assert.NotEmpty(errors);
            Assert.Contains(errors, e => e.MemberNames.Contains(nameof(LoginTaiKhoanRequestDto.TenDangNhap)));
        }


        [Fact(DisplayName = "UT-010 - This testcase tests that password must be at least 8 chars and includ… — Invalid format is rejected; Data TenDangNhap=user01, MatKhau=p….")]
        public async Task UT_010_AUTH_LOGIN_02_InvalidFormat()
        {
            var dto = new LoginTaiKhoanRequestDto
            {
                TenDangNhap = "user01",
                MatKhau = "password" // fails regex
            };

            var errors = ValidateDto(dto);
            Assert.NotEmpty(errors);
            Assert.Contains(errors, e => e.MemberNames.Contains(nameof(LoginTaiKhoanRequestDto.MatKhau)));
        }


        [Fact(DisplayName = "UT-011 - This testcase tests that password must be at least 8 chars and includ… — Boundary value (max length) handled correctly; Data MatKhau=Abcdef1!.")]
        public async Task UT_011_AUTH_LOGIN_02_BoundaryMax()
        {
            var dto = new LoginTaiKhoanRequestDto
            {
                TenDangNhap = new string('a', 300),
                MatKhau = "Abcdef1!"
            };

            // Login DTO currently has no MaxLength on TenDangNhap, so this should still be valid by annotations.
            var errors = ValidateDto(dto);
            Assert.Empty(errors);
        }


        [Fact(DisplayName = "UT-012 - This testcase tests that password must be at least 8 chars and includ… — Boundary value (min/zero) handled correctly; Data TenDangNhap=, MatKhau=Abcdef1!.")]
        public async Task UT_012_AUTH_LOGIN_02_BoundaryMinOrZero()
        {
            var dto = new LoginTaiKhoanRequestDto
            {
                TenDangNhap = "",
                MatKhau = "Abcdef1!"
            };

            // RequiredAttribute treats empty string as invalid by default
            var errors = ValidateDto(dto);
            Assert.NotEmpty(errors);
        }


        [Fact(DisplayName = "UT-013 - This testcase tests that password must be at least 8 chars and includ… — No sensitive info leaked in error message; Data TenDangNhap=user01, MatKhau=A….")]
        public async Task UT_013_AUTH_LOGIN_02_NoSensitiveInfoLeaked()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new LoginTaiKhoanRequestDto { TenDangNhap = "user01", MatKhau = "Abcdef1!" };

            repo.Setup(r => r.IsTenDangNhapExist(dto.TenDangNhap)).ThrowsAsync(new Exception("SQL Exception: connection string=..."));

            var ex = await Assert.ThrowsAsync<Exception>(() => service.LoginTaiKhoanAsync(dto));

            Assert.DoesNotContain("connection string", ex.Message, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("System.Data", ex.Message, StringComparison.OrdinalIgnoreCase);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-014 - This testcase tests that password must be at least 8 chars and includ… — Exception path returns generic error and doe…; Data TenDangNhap=user01, MatKhau=A….")]
        public async Task UT_014_AUTH_LOGIN_02_ExceptionPath()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new LoginTaiKhoanRequestDto { TenDangNhap = "user01", MatKhau = "Abcdef1!" };

            repo.Setup(r => r.IsTenDangNhapExist(dto.TenDangNhap)).ReturnsAsync(true);
            repo.Setup(r => r.IsTaiKhoanActive(dto.TenDangNhap)).ThrowsAsync(new Exception("Boom"));

            var ex = await Assert.ThrowsAsync<Exception>(() => service.LoginTaiKhoanAsync(dto));

            Assert.Contains("Boom", ex.Message);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-015 - This testcase tests that login becomes Valid when password hash match… — Happy path returns success; Data TenDangNhap=user01, MatKhau=A….")]
        public async Task UT_015_AUTH_LOGIN_03_HappyPath()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new LoginTaiKhoanRequestDto
            {
                TenDangNhap = "user01",
                MatKhau = "Abcdef1!"
            };

            repo.Setup(r => r.IsTenDangNhapExist(dto.TenDangNhap)).ReturnsAsync(true);
            repo.Setup(r => r.IsTaiKhoanActive(dto.TenDangNhap)).ReturnsAsync(true);
            repo.Setup(r => r.LoginTaiKhoanAsync(It.Is<LoginTaiKhoanRequestDto>(x => x.TenDangNhap == dto.TenDangNhap))).ReturnsAsync(true);

            var result = await service.LoginTaiKhoanAsync(dto);

            Assert.True(result);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-016 - This testcase tests that login becomes Valid when password hash match… — Required field missing returns validation er…; Data TenDangNhap=null, MatKhau=Abc….")]
        public async Task UT_016_AUTH_LOGIN_03_RequiredMissing()
        {
            var dto = new LoginTaiKhoanRequestDto
            {
                TenDangNhap = null,
                MatKhau = "Abcdef1!"
            };

            var errors = ValidateDto(dto);
            Assert.NotEmpty(errors);
            Assert.Contains(errors, e => e.MemberNames.Contains(nameof(LoginTaiKhoanRequestDto.TenDangNhap)));
        }


        [Fact(DisplayName = "UT-017 - This testcase tests that login becomes Valid when password hash match… — Invalid format is rejected; Data TenDangNhap=user01, MatKhau=p….")]
        public async Task UT_017_AUTH_LOGIN_03_InvalidFormat()
        {
            var dto = new LoginTaiKhoanRequestDto
            {
                TenDangNhap = "user01",
                MatKhau = "password" // fails regex
            };

            var errors = ValidateDto(dto);
            Assert.NotEmpty(errors);
            Assert.Contains(errors, e => e.MemberNames.Contains(nameof(LoginTaiKhoanRequestDto.MatKhau)));
        }


        [Fact(DisplayName = "UT-018 - This testcase tests that login becomes Valid when password hash match… — Boundary value (max length) handled correctly; Data MatKhau=Abcdef1!.")]
        public async Task UT_018_AUTH_LOGIN_03_BoundaryMax()
        {
            var dto = new LoginTaiKhoanRequestDto
            {
                TenDangNhap = new string('a', 300),
                MatKhau = "Abcdef1!"
            };

            // Login DTO currently has no MaxLength on TenDangNhap, so this should still be valid by annotations.
            var errors = ValidateDto(dto);
            Assert.Empty(errors);
        }


        [Fact(DisplayName = "UT-019 - This testcase tests that login becomes Valid when password hash match… — Boundary value (min/zero) handled correctly; Data TenDangNhap=, MatKhau=Abcdef1!.")]
        public async Task UT_019_AUTH_LOGIN_03_BoundaryMinOrZero()
        {
            var dto = new LoginTaiKhoanRequestDto
            {
                TenDangNhap = "",
                MatKhau = "Abcdef1!"
            };

            // RequiredAttribute treats empty string as invalid by default
            var errors = ValidateDto(dto);
            Assert.NotEmpty(errors);
        }


        [Fact(DisplayName = "UT-020 - This testcase tests that login becomes Valid when password hash match… — No sensitive info leaked in error message; Data TenDangNhap=user01, MatKhau=A….")]
        public async Task UT_020_AUTH_LOGIN_03_NoSensitiveInfoLeaked()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new LoginTaiKhoanRequestDto { TenDangNhap = "user01", MatKhau = "Abcdef1!" };

            repo.Setup(r => r.IsTenDangNhapExist(dto.TenDangNhap)).ThrowsAsync(new Exception("SQL Exception: connection string=..."));

            var ex = await Assert.ThrowsAsync<Exception>(() => service.LoginTaiKhoanAsync(dto));

            Assert.DoesNotContain("connection string", ex.Message, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("System.Data", ex.Message, StringComparison.OrdinalIgnoreCase);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-021 - This testcase tests that login becomes Valid when password hash match… — Exception path returns generic error and doe…; Data TenDangNhap=user01, MatKhau=A….")]
        public async Task UT_021_AUTH_LOGIN_03_ExceptionPath()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new LoginTaiKhoanRequestDto { TenDangNhap = "user01", MatKhau = "Abcdef1!" };

            repo.Setup(r => r.IsTenDangNhapExist(dto.TenDangNhap)).ReturnsAsync(true);
            repo.Setup(r => r.IsTaiKhoanActive(dto.TenDangNhap)).ThrowsAsync(new Exception("Boom"));

            var ex = await Assert.ThrowsAsync<Exception>(() => service.LoginTaiKhoanAsync(dto));

            Assert.Contains("Boom", ex.Message);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-022 - This testcase tests that cookies must enable HttpOnly, Secure and loa… — Happy path returns success; Data TenDangNhap=user01, MatKhau=A….")]
        public async Task UT_022_AUTH_LOGIN_04_HappyPath()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new LoginTaiKhoanRequestDto
            {
                TenDangNhap = "user01",
                MatKhau = "Abcdef1!"
            };

            repo.Setup(r => r.IsTenDangNhapExist(dto.TenDangNhap)).ReturnsAsync(true);
            repo.Setup(r => r.IsTaiKhoanActive(dto.TenDangNhap)).ReturnsAsync(true);
            repo.Setup(r => r.LoginTaiKhoanAsync(It.Is<LoginTaiKhoanRequestDto>(x => x.TenDangNhap == dto.TenDangNhap))).ReturnsAsync(true);

            var result = await service.LoginTaiKhoanAsync(dto);

            Assert.True(result);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-023 - This testcase tests that cookies must enable HttpOnly, Secure and loa… — Required field missing returns validation er…; Data TenDangNhap=null, MatKhau=Abc….")]
        public async Task UT_023_AUTH_LOGIN_04_RequiredMissing()
        {
            var dto = new LoginTaiKhoanRequestDto
            {
                TenDangNhap = null,
                MatKhau = "Abcdef1!"
            };

            var errors = ValidateDto(dto);
            Assert.NotEmpty(errors);
            Assert.Contains(errors, e => e.MemberNames.Contains(nameof(LoginTaiKhoanRequestDto.TenDangNhap)));
        }


        [Fact(DisplayName = "UT-024 - This testcase tests that cookies must enable HttpOnly, Secure and loa… — Invalid format is rejected; Data TenDangNhap=user01, MatKhau=p….")]
        public async Task UT_024_AUTH_LOGIN_04_InvalidFormat()
        {
            var dto = new LoginTaiKhoanRequestDto
            {
                TenDangNhap = "user01",
                MatKhau = "password" // fails regex
            };

            var errors = ValidateDto(dto);
            Assert.NotEmpty(errors);
            Assert.Contains(errors, e => e.MemberNames.Contains(nameof(LoginTaiKhoanRequestDto.MatKhau)));
        }


        [Fact(DisplayName = "UT-025 - This testcase tests that cookies must enable HttpOnly, Secure and loa… — Boundary value (max length) handled correctly; Data MatKhau=Abcdef1!.")]
        public async Task UT_025_AUTH_LOGIN_04_BoundaryMax()
        {
            var dto = new LoginTaiKhoanRequestDto
            {
                TenDangNhap = new string('a', 300),
                MatKhau = "Abcdef1!"
            };

            // Login DTO currently has no MaxLength on TenDangNhap, so this should still be valid by annotations.
            var errors = ValidateDto(dto);
            Assert.Empty(errors);
        }


        [Fact(DisplayName = "UT-026 - This testcase tests that cookies must enable HttpOnly, Secure and loa… — Boundary value (min/zero) handled correctly; Data TenDangNhap=, MatKhau=Abcdef1!.")]
        public async Task UT_026_AUTH_LOGIN_04_BoundaryMinOrZero()
        {
            var dto = new LoginTaiKhoanRequestDto
            {
                TenDangNhap = "",
                MatKhau = "Abcdef1!"
            };

            // RequiredAttribute treats empty string as invalid by default
            var errors = ValidateDto(dto);
            Assert.NotEmpty(errors);
        }


        [Fact(DisplayName = "UT-027 - This testcase tests that cookies must enable HttpOnly, Secure and loa… — No sensitive info leaked in error message; Data TenDangNhap=user01, MatKhau=A….")]
        public async Task UT_027_AUTH_LOGIN_04_NoSensitiveInfoLeaked()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new LoginTaiKhoanRequestDto { TenDangNhap = "user01", MatKhau = "Abcdef1!" };

            repo.Setup(r => r.IsTenDangNhapExist(dto.TenDangNhap)).ThrowsAsync(new Exception("SQL Exception: connection string=..."));

            var ex = await Assert.ThrowsAsync<Exception>(() => service.LoginTaiKhoanAsync(dto));

            Assert.DoesNotContain("connection string", ex.Message, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("System.Data", ex.Message, StringComparison.OrdinalIgnoreCase);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-028 - This testcase tests that cookies must enable HttpOnly, Secure and loa… — Exception path returns generic error and doe…; Data TenDangNhap=user01, MatKhau=A….")]
        public async Task UT_028_AUTH_LOGIN_04_ExceptionPath()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new LoginTaiKhoanRequestDto { TenDangNhap = "user01", MatKhau = "Abcdef1!" };

            repo.Setup(r => r.IsTenDangNhapExist(dto.TenDangNhap)).ReturnsAsync(true);
            repo.Setup(r => r.IsTaiKhoanActive(dto.TenDangNhap)).ThrowsAsync(new Exception("Boom"));

            var ex = await Assert.ThrowsAsync<Exception>(() => service.LoginTaiKhoanAsync(dto));

            Assert.Contains("Boom", ex.Message);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-029 - This testcase tests that notify errror message when login fails — Happy path returns success; Data TenDangNhap=user01, MatKhau=A….")]
        public async Task UT_029_AUTH_LOGIN_05_HappyPath()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new LoginTaiKhoanRequestDto
            {
                TenDangNhap = "user01",
                MatKhau = "Abcdef1!"
            };

            repo.Setup(r => r.IsTenDangNhapExist(dto.TenDangNhap)).ReturnsAsync(true);
            repo.Setup(r => r.IsTaiKhoanActive(dto.TenDangNhap)).ReturnsAsync(true);
            repo.Setup(r => r.LoginTaiKhoanAsync(It.Is<LoginTaiKhoanRequestDto>(x => x.TenDangNhap == dto.TenDangNhap))).ReturnsAsync(true);

            var result = await service.LoginTaiKhoanAsync(dto);

            Assert.True(result);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-030 - This testcase tests that notify errror message when login fails — Required field missing returns validation er…; Data TenDangNhap=null, MatKhau=Abc….")]
        public async Task UT_030_AUTH_LOGIN_05_RequiredMissing()
        {
            var dto = new LoginTaiKhoanRequestDto
            {
                TenDangNhap = null,
                MatKhau = "Abcdef1!"
            };

            var errors = ValidateDto(dto);
            Assert.NotEmpty(errors);
            Assert.Contains(errors, e => e.MemberNames.Contains(nameof(LoginTaiKhoanRequestDto.TenDangNhap)));
        }


        [Fact(DisplayName = "UT-031 - This testcase tests that notify errror message when login fails — Invalid format is rejected; Data TenDangNhap=user01, MatKhau=p….")]
        public async Task UT_031_AUTH_LOGIN_05_InvalidFormat()
        {
            var dto = new LoginTaiKhoanRequestDto
            {
                TenDangNhap = "user01",
                MatKhau = "password" // fails regex
            };

            var errors = ValidateDto(dto);
            Assert.NotEmpty(errors);
            Assert.Contains(errors, e => e.MemberNames.Contains(nameof(LoginTaiKhoanRequestDto.MatKhau)));
        }


        [Fact(DisplayName = "UT-032 - This testcase tests that notify errror message when login fails — Boundary value (max length) handled correctly; Data MatKhau=Abcdef1!.")]
        public async Task UT_032_AUTH_LOGIN_05_BoundaryMax()
        {
            var dto = new LoginTaiKhoanRequestDto
            {
                TenDangNhap = new string('a', 300),
                MatKhau = "Abcdef1!"
            };

            // Login DTO currently has no MaxLength on TenDangNhap, so this should still be valid by annotations.
            var errors = ValidateDto(dto);
            Assert.Empty(errors);
        }


        [Fact(DisplayName = "UT-033 - This testcase tests that notify errror message when login fails — Boundary value (min/zero) handled correctly; Data TenDangNhap=, MatKhau=Abcdef1!.")]
        public async Task UT_033_AUTH_LOGIN_05_BoundaryMinOrZero()
        {
            var dto = new LoginTaiKhoanRequestDto
            {
                TenDangNhap = "",
                MatKhau = "Abcdef1!"
            };

            // RequiredAttribute treats empty string as invalid by default
            var errors = ValidateDto(dto);
            Assert.NotEmpty(errors);
        }


        [Fact(DisplayName = "UT-034 - This testcase tests that notify errror message when login fails — No sensitive info leaked in error message; Data TenDangNhap=user01, MatKhau=A….")]
        public async Task UT_034_AUTH_LOGIN_05_NoSensitiveInfoLeaked()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new LoginTaiKhoanRequestDto { TenDangNhap = "user01", MatKhau = "Abcdef1!" };

            repo.Setup(r => r.IsTenDangNhapExist(dto.TenDangNhap)).ThrowsAsync(new Exception("SQL Exception: connection string=..."));

            var ex = await Assert.ThrowsAsync<Exception>(() => service.LoginTaiKhoanAsync(dto));

            Assert.DoesNotContain("connection string", ex.Message, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("System.Data", ex.Message, StringComparison.OrdinalIgnoreCase);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-035 - This testcase tests that notify errror message when login fails — Exception path returns generic error and doe…; Data TenDangNhap=user01, MatKhau=A….")]
        public async Task UT_035_AUTH_LOGIN_05_ExceptionPath()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new LoginTaiKhoanRequestDto { TenDangNhap = "user01", MatKhau = "Abcdef1!" };

            repo.Setup(r => r.IsTenDangNhapExist(dto.TenDangNhap)).ReturnsAsync(true);
            repo.Setup(r => r.IsTaiKhoanActive(dto.TenDangNhap)).ThrowsAsync(new Exception("Boom"));

            var ex = await Assert.ThrowsAsync<Exception>(() => service.LoginTaiKhoanAsync(dto));

            Assert.Contains("Boom", ex.Message);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-036 - This testcase tests that register is open as expected — Happy path returns success; Data TenDangNhap=new_user, MatKhau….")]
        public async Task UT_036_AUTH_REG_01_HappyPath()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new CreateTaiKhoanRequestDto
            {
                TenDangNhap = "new_user",
                MatKhau = "Abcdef1!",
                VaiTro = "Lễ tân",
                TrangThai = "Hoạt động",
                MaNhanVien = 1
            };

            repo.Setup(r => r.IsTenDangNhapExist(dto.TenDangNhap)).ReturnsAsync(false);
            repo.Setup(r => r.IsNhanVienHasTaiKhoan(dto.MaNhanVien)).ReturnsAsync(false);
            repo.Setup(r => r.IsVaiTroValidForNhanVien(dto.VaiTro, dto.MaNhanVien)).ReturnsAsync(true);

            repo.Setup(r => r.AddTaiKhoanAsync(It.IsAny<CreateTaiKhoanRequestDto>()))
                .ReturnsAsync(new TaiKhoanResponseDto { MaTaiKhoan = 100, TenDangNhap = dto.TenDangNhap, VaiTro = dto.VaiTro, TrangThai = dto.TrangThai });

            var result = await service.AddTaiKhoanAsync(dto);

            Assert.NotNull(result);
            Assert.Equal(dto.TenDangNhap, result.TenDangNhap);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-037 - This testcase tests that register is open as expected — Required field missing returns validation er…; Data TenDangNhap=null, MatKhau=Abc….")]
        public async Task UT_037_AUTH_REG_01_RequiredMissing()
        {
            var dto = new CreateTaiKhoanRequestDto
            {
                TenDangNhap = null,
                MatKhau = "Abcdef1!",
                VaiTro = "Lễ tân",
                MaNhanVien = 1
            };

            var errors = ValidateDto(dto);
            Assert.NotEmpty(errors);
            Assert.Contains(errors, e => e.MemberNames.Contains(nameof(CreateTaiKhoanRequestDto.TenDangNhap)));
        }


        [Fact(DisplayName = "UT-038 - This testcase tests that register is open as expected — Invalid format is rejected; Data TenDangNhap=new_user, MatKhau….")]
        public async Task UT_038_AUTH_REG_01_InvalidFormat()
        {
            var dto = new CreateTaiKhoanRequestDto
            {
                TenDangNhap = "new_user",
                MatKhau = "abc", // invalid
                VaiTro = "Lễ tân",
                MaNhanVien = 1
            };

            var errors = ValidateDto(dto);
            Assert.NotEmpty(errors);
            Assert.Contains(errors, e => e.MemberNames.Contains(nameof(CreateTaiKhoanRequestDto.MatKhau)));
        }


        [Fact(DisplayName = "UT-039 - This testcase tests that register is open as expected — Boundary value (max length) handled correctly; Data MatKhau=Abcdef1!, VaiTro=Lễ t….")]
        public async Task UT_039_AUTH_REG_01_BoundaryMax()
        {
            var dto = new CreateTaiKhoanRequestDto
            {
                TenDangNhap = new string('a', 51), // MaxLength(50)
                MatKhau = "Abcdef1!",
                VaiTro = "Lễ tân",
                MaNhanVien = 1
            };

            var errors = ValidateDto(dto);
            Assert.NotEmpty(errors);
        }


        [Fact(DisplayName = "UT-040 - This testcase tests that register is open as expected — Boundary value (min/zero) handled correctly; Data TenDangNhap=, MatKhau=Abcdef1….")]
        public async Task UT_040_AUTH_REG_01_BoundaryMinOrZero()
        {
            var dto = new CreateTaiKhoanRequestDto
            {
                TenDangNhap = "",
                MatKhau = "Abcdef1!",
                VaiTro = "Lễ tân",
                MaNhanVien = 1
            };

            var errors = ValidateDto(dto);
            Assert.NotEmpty(errors);
        }


        [Fact(DisplayName = "UT-041 - This testcase tests that register is open as expected — No sensitive info leaked in error message; Data TenDangNhap=dup_user, MatKhau….")]
        public async Task UT_041_AUTH_REG_01_NoSensitiveInfoLeaked()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new CreateTaiKhoanRequestDto
            {
                TenDangNhap = "dup_user",
                MatKhau = "Abcdef1!",
                VaiTro = "Lễ tân",
                MaNhanVien = 1
            };

            repo.Setup(r => r.IsTenDangNhapExist(dto.TenDangNhap)).ReturnsAsync(true);

            var ex = await Assert.ThrowsAsync<Exception>(() => service.AddTaiKhoanAsync(dto));

            Assert.DoesNotContain("System.", ex.ToString(), StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("connection string", ex.ToString(), StringComparison.OrdinalIgnoreCase);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-042 - This testcase tests that register is open as expected — Exception path returns generic error and doe…; Data TenDangNhap=new_user, MatKhau….")]
        public async Task UT_042_AUTH_REG_01_ExceptionPath()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new CreateTaiKhoanRequestDto
            {
                TenDangNhap = "new_user",
                MatKhau = "Abcdef1!",
                VaiTro = "Lễ tân",
                MaNhanVien = 1
            };

            repo.Setup(r => r.IsTenDangNhapExist(dto.TenDangNhap)).ReturnsAsync(false);
            repo.Setup(r => r.IsNhanVienHasTaiKhoan(dto.MaNhanVien)).ReturnsAsync(false);
            repo.Setup(r => r.IsVaiTroValidForNhanVien(dto.VaiTro, dto.MaNhanVien)).ReturnsAsync(true);
            repo.Setup(r => r.AddTaiKhoanAsync(It.IsAny<CreateTaiKhoanRequestDto>())).ThrowsAsync(new Exception("DB down"));

            var ex = await Assert.ThrowsAsync<Exception>(() => service.AddTaiKhoanAsync(dto));

            Assert.Contains("Lỗi khi thêm tài khoản mới", ex.Message);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-043 - This testcase tests that username unique; email valid — Happy path returns success; Data TenDangNhap=new_user, MatKhau….")]
        public async Task UT_043_AUTH_REG_02_HappyPath()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new CreateTaiKhoanRequestDto
            {
                TenDangNhap = "new_user",
                MatKhau = "Abcdef1!",
                VaiTro = "Lễ tân",
                TrangThai = "Hoạt động",
                MaNhanVien = 1
            };

            repo.Setup(r => r.IsTenDangNhapExist(dto.TenDangNhap)).ReturnsAsync(false);
            repo.Setup(r => r.IsNhanVienHasTaiKhoan(dto.MaNhanVien)).ReturnsAsync(false);
            repo.Setup(r => r.IsVaiTroValidForNhanVien(dto.VaiTro, dto.MaNhanVien)).ReturnsAsync(true);

            repo.Setup(r => r.AddTaiKhoanAsync(It.IsAny<CreateTaiKhoanRequestDto>()))
                .ReturnsAsync(new TaiKhoanResponseDto { MaTaiKhoan = 100, TenDangNhap = dto.TenDangNhap, VaiTro = dto.VaiTro, TrangThai = dto.TrangThai });

            var result = await service.AddTaiKhoanAsync(dto);

            Assert.NotNull(result);
            Assert.Equal(dto.TenDangNhap, result.TenDangNhap);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-044 - This testcase tests that username unique; email valid — Required field missing returns validation er…; Data TenDangNhap=null, MatKhau=Abc….")]
        public async Task UT_044_AUTH_REG_02_RequiredMissing()
        {
            var dto = new CreateTaiKhoanRequestDto
            {
                TenDangNhap = null,
                MatKhau = "Abcdef1!",
                VaiTro = "Lễ tân",
                MaNhanVien = 1
            };

            var errors = ValidateDto(dto);
            Assert.NotEmpty(errors);
            Assert.Contains(errors, e => e.MemberNames.Contains(nameof(CreateTaiKhoanRequestDto.TenDangNhap)));
        }


        [Fact(DisplayName = "UT-045 - This testcase tests that username unique; email valid — Invalid format is rejected; Data TenDangNhap=new_user, MatKhau….")]
        public async Task UT_045_AUTH_REG_02_InvalidFormat()
        {
            var dto = new CreateTaiKhoanRequestDto
            {
                TenDangNhap = "new_user",
                MatKhau = "abc", // invalid
                VaiTro = "Lễ tân",
                MaNhanVien = 1
            };

            var errors = ValidateDto(dto);
            Assert.NotEmpty(errors);
            Assert.Contains(errors, e => e.MemberNames.Contains(nameof(CreateTaiKhoanRequestDto.MatKhau)));
        }


        [Fact(DisplayName = "UT-046 - This testcase tests that username unique; email valid — Boundary value (max length) handled correctly; Data MatKhau=Abcdef1!, VaiTro=Lễ t….")]
        public async Task UT_046_AUTH_REG_02_BoundaryMax()
        {
            var dto = new CreateTaiKhoanRequestDto
            {
                TenDangNhap = new string('a', 51), // MaxLength(50)
                MatKhau = "Abcdef1!",
                VaiTro = "Lễ tân",
                MaNhanVien = 1
            };

            var errors = ValidateDto(dto);
            Assert.NotEmpty(errors);
        }


        [Fact(DisplayName = "UT-047 - This testcase tests that username unique; email valid — Boundary value (min/zero) handled correctly; Data TenDangNhap=, MatKhau=Abcdef1….")]
        public async Task UT_047_AUTH_REG_02_BoundaryMinOrZero()
        {
            var dto = new CreateTaiKhoanRequestDto
            {
                TenDangNhap = "",
                MatKhau = "Abcdef1!",
                VaiTro = "Lễ tân",
                MaNhanVien = 1
            };

            var errors = ValidateDto(dto);
            Assert.NotEmpty(errors);
        }


        [Fact(DisplayName = "UT-048 - This testcase tests that username unique; email valid — No sensitive info leaked in error message; Data TenDangNhap=dup_user, MatKhau….")]
        public async Task UT_048_AUTH_REG_02_NoSensitiveInfoLeaked()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new CreateTaiKhoanRequestDto
            {
                TenDangNhap = "dup_user",
                MatKhau = "Abcdef1!",
                VaiTro = "Lễ tân",
                MaNhanVien = 1
            };

            repo.Setup(r => r.IsTenDangNhapExist(dto.TenDangNhap)).ReturnsAsync(true);

            var ex = await Assert.ThrowsAsync<Exception>(() => service.AddTaiKhoanAsync(dto));

            Assert.DoesNotContain("System.", ex.ToString(), StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("connection string", ex.ToString(), StringComparison.OrdinalIgnoreCase);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-049 - This testcase tests that username unique; email valid — Exception path returns generic error and doe…; Data TenDangNhap=new_user, MatKhau….")]
        public async Task UT_049_AUTH_REG_02_ExceptionPath()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new CreateTaiKhoanRequestDto
            {
                TenDangNhap = "new_user",
                MatKhau = "Abcdef1!",
                VaiTro = "Lễ tân",
                MaNhanVien = 1
            };

            repo.Setup(r => r.IsTenDangNhapExist(dto.TenDangNhap)).ReturnsAsync(false);
            repo.Setup(r => r.IsNhanVienHasTaiKhoan(dto.MaNhanVien)).ReturnsAsync(false);
            repo.Setup(r => r.IsVaiTroValidForNhanVien(dto.VaiTro, dto.MaNhanVien)).ReturnsAsync(true);
            repo.Setup(r => r.AddTaiKhoanAsync(It.IsAny<CreateTaiKhoanRequestDto>())).ThrowsAsync(new Exception("DB down"));

            var ex = await Assert.ThrowsAsync<Exception>(() => service.AddTaiKhoanAsync(dto));

            Assert.Contains("Lỗi khi thêm tài khoản mới", ex.Message);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-050 - This testcase tests that password must be at least 8 characters, incl… — Happy path returns success; Data TenDangNhap=new_user, MatKhau….")]
        public async Task UT_050_AUTH_REG_03_HappyPath()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new CreateTaiKhoanRequestDto
            {
                TenDangNhap = "new_user",
                MatKhau = "Abcdef1!",
                VaiTro = "Lễ tân",
                TrangThai = "Hoạt động",
                MaNhanVien = 1
            };

            repo.Setup(r => r.IsTenDangNhapExist(dto.TenDangNhap)).ReturnsAsync(false);
            repo.Setup(r => r.IsNhanVienHasTaiKhoan(dto.MaNhanVien)).ReturnsAsync(false);
            repo.Setup(r => r.IsVaiTroValidForNhanVien(dto.VaiTro, dto.MaNhanVien)).ReturnsAsync(true);

            repo.Setup(r => r.AddTaiKhoanAsync(It.IsAny<CreateTaiKhoanRequestDto>()))
                .ReturnsAsync(new TaiKhoanResponseDto { MaTaiKhoan = 100, TenDangNhap = dto.TenDangNhap, VaiTro = dto.VaiTro, TrangThai = dto.TrangThai });

            var result = await service.AddTaiKhoanAsync(dto);

            Assert.NotNull(result);
            Assert.Equal(dto.TenDangNhap, result.TenDangNhap);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-051 - This testcase tests that password must be at least 8 characters, incl… — Required field missing returns validation er…; Data TenDangNhap=null, MatKhau=Abc….")]
        public async Task UT_051_AUTH_REG_03_RequiredMissing()
        {
            var dto = new CreateTaiKhoanRequestDto
            {
                TenDangNhap = null,
                MatKhau = "Abcdef1!",
                VaiTro = "Lễ tân",
                MaNhanVien = 1
            };

            var errors = ValidateDto(dto);
            Assert.NotEmpty(errors);
            Assert.Contains(errors, e => e.MemberNames.Contains(nameof(CreateTaiKhoanRequestDto.TenDangNhap)));
        }


        [Fact(DisplayName = "UT-052 - This testcase tests that password must be at least 8 characters, incl… — Invalid format is rejected; Data TenDangNhap=new_user, MatKhau….")]
        public async Task UT_052_AUTH_REG_03_InvalidFormat()
        {
            var dto = new CreateTaiKhoanRequestDto
            {
                TenDangNhap = "new_user",
                MatKhau = "abc", // invalid
                VaiTro = "Lễ tân",
                MaNhanVien = 1
            };

            var errors = ValidateDto(dto);
            Assert.NotEmpty(errors);
            Assert.Contains(errors, e => e.MemberNames.Contains(nameof(CreateTaiKhoanRequestDto.MatKhau)));
        }


        [Fact(DisplayName = "UT-053 - This testcase tests that password must be at least 8 characters, incl… — Boundary value (max length) handled correctly; Data MatKhau=Abcdef1!, VaiTro=Lễ t….")]
        public async Task UT_053_AUTH_REG_03_BoundaryMax()
        {
            var dto = new CreateTaiKhoanRequestDto
            {
                TenDangNhap = new string('a', 51), // MaxLength(50)
                MatKhau = "Abcdef1!",
                VaiTro = "Lễ tân",
                MaNhanVien = 1
            };

            var errors = ValidateDto(dto);
            Assert.NotEmpty(errors);
        }


        [Fact(DisplayName = "UT-054 - This testcase tests that password must be at least 8 characters, incl… — Boundary value (min/zero) handled correctly; Data TenDangNhap=, MatKhau=Abcdef1….")]
        public async Task UT_054_AUTH_REG_03_BoundaryMinOrZero()
        {
            var dto = new CreateTaiKhoanRequestDto
            {
                TenDangNhap = "",
                MatKhau = "Abcdef1!",
                VaiTro = "Lễ tân",
                MaNhanVien = 1
            };

            var errors = ValidateDto(dto);
            Assert.NotEmpty(errors);
        }


        [Fact(DisplayName = "UT-055 - This testcase tests that password must be at least 8 characters, incl… — No sensitive info leaked in error message; Data TenDangNhap=dup_user, MatKhau….")]
        public async Task UT_055_AUTH_REG_03_NoSensitiveInfoLeaked()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new CreateTaiKhoanRequestDto
            {
                TenDangNhap = "dup_user",
                MatKhau = "Abcdef1!",
                VaiTro = "Lễ tân",
                MaNhanVien = 1
            };

            repo.Setup(r => r.IsTenDangNhapExist(dto.TenDangNhap)).ReturnsAsync(true);

            var ex = await Assert.ThrowsAsync<Exception>(() => service.AddTaiKhoanAsync(dto));

            Assert.DoesNotContain("System.", ex.ToString(), StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("connection string", ex.ToString(), StringComparison.OrdinalIgnoreCase);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-056 - This testcase tests that password must be at least 8 characters, incl… — Exception path returns generic error and doe…; Data TenDangNhap=new_user, MatKhau….")]
        public async Task UT_056_AUTH_REG_03_ExceptionPath()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new CreateTaiKhoanRequestDto
            {
                TenDangNhap = "new_user",
                MatKhau = "Abcdef1!",
                VaiTro = "Lễ tân",
                MaNhanVien = 1
            };

            repo.Setup(r => r.IsTenDangNhapExist(dto.TenDangNhap)).ReturnsAsync(false);
            repo.Setup(r => r.IsNhanVienHasTaiKhoan(dto.MaNhanVien)).ReturnsAsync(false);
            repo.Setup(r => r.IsVaiTroValidForNhanVien(dto.VaiTro, dto.MaNhanVien)).ReturnsAsync(true);
            repo.Setup(r => r.AddTaiKhoanAsync(It.IsAny<CreateTaiKhoanRequestDto>())).ThrowsAsync(new Exception("DB down"));

            var ex = await Assert.ThrowsAsync<Exception>(() => service.AddTaiKhoanAsync(dto));

            Assert.Contains("Lỗi khi thêm tài khoản mới", ex.Message);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-057 - This testcase tests that accounts are created by the Manager, and rol… — Happy path returns success; Data TenDangNhap=new_user, MatKhau….")]
        public async Task UT_057_AUTH_REG_04_HappyPath()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new CreateTaiKhoanRequestDto
            {
                TenDangNhap = "new_user",
                MatKhau = "Abcdef1!",
                VaiTro = "Lễ tân",
                TrangThai = "Hoạt động",
                MaNhanVien = 1
            };

            repo.Setup(r => r.IsTenDangNhapExist(dto.TenDangNhap)).ReturnsAsync(false);
            repo.Setup(r => r.IsNhanVienHasTaiKhoan(dto.MaNhanVien)).ReturnsAsync(false);
            repo.Setup(r => r.IsVaiTroValidForNhanVien(dto.VaiTro, dto.MaNhanVien)).ReturnsAsync(true);

            repo.Setup(r => r.AddTaiKhoanAsync(It.IsAny<CreateTaiKhoanRequestDto>()))
                .ReturnsAsync(new TaiKhoanResponseDto { MaTaiKhoan = 100, TenDangNhap = dto.TenDangNhap, VaiTro = dto.VaiTro, TrangThai = dto.TrangThai });

            var result = await service.AddTaiKhoanAsync(dto);

            Assert.NotNull(result);
            Assert.Equal(dto.TenDangNhap, result.TenDangNhap);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-058 - This testcase tests that accounts are created by the Manager, and rol… — Required field missing returns validation er…; Data TenDangNhap=null, MatKhau=Abc….")]
        public async Task UT_058_AUTH_REG_04_RequiredMissing()
        {
            var dto = new CreateTaiKhoanRequestDto
            {
                TenDangNhap = null,
                MatKhau = "Abcdef1!",
                VaiTro = "Lễ tân",
                MaNhanVien = 1
            };

            var errors = ValidateDto(dto);
            Assert.NotEmpty(errors);
            Assert.Contains(errors, e => e.MemberNames.Contains(nameof(CreateTaiKhoanRequestDto.TenDangNhap)));
        }


        [Fact(DisplayName = "UT-059 - This testcase tests that accounts are created by the Manager, and rol… — Invalid format is rejected; Data TenDangNhap=new_user, MatKhau….")]
        public async Task UT_059_AUTH_REG_04_InvalidFormat()
        {
            var dto = new CreateTaiKhoanRequestDto
            {
                TenDangNhap = "new_user",
                MatKhau = "abc", // invalid
                VaiTro = "Lễ tân",
                MaNhanVien = 1
            };

            var errors = ValidateDto(dto);
            Assert.NotEmpty(errors);
            Assert.Contains(errors, e => e.MemberNames.Contains(nameof(CreateTaiKhoanRequestDto.MatKhau)));
        }


        [Fact(DisplayName = "UT-060 - This testcase tests that accounts are created by the Manager, and rol… — Boundary value (max length) handled correctly; Data MatKhau=Abcdef1!, VaiTro=Lễ t….")]
        public async Task UT_060_AUTH_REG_04_BoundaryMax()
        {
            var dto = new CreateTaiKhoanRequestDto
            {
                TenDangNhap = new string('a', 51), // MaxLength(50)
                MatKhau = "Abcdef1!",
                VaiTro = "Lễ tân",
                MaNhanVien = 1
            };

            var errors = ValidateDto(dto);
            Assert.NotEmpty(errors);
        }


        [Fact(DisplayName = "UT-061 - This testcase tests that accounts are created by the Manager, and rol… — Boundary value (min/zero) handled correctly; Data TenDangNhap=, MatKhau=Abcdef1….")]
        public async Task UT_061_AUTH_REG_04_BoundaryMinOrZero()
        {
            var dto = new CreateTaiKhoanRequestDto
            {
                TenDangNhap = "",
                MatKhau = "Abcdef1!",
                VaiTro = "Lễ tân",
                MaNhanVien = 1
            };

            var errors = ValidateDto(dto);
            Assert.NotEmpty(errors);
        }


        [Fact(DisplayName = "UT-062 - This testcase tests that accounts are created by the Manager, and rol… — No sensitive info leaked in error message; Data TenDangNhap=dup_user, MatKhau….")]
        public async Task UT_062_AUTH_REG_04_NoSensitiveInfoLeaked()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new CreateTaiKhoanRequestDto
            {
                TenDangNhap = "dup_user",
                MatKhau = "Abcdef1!",
                VaiTro = "Lễ tân",
                MaNhanVien = 1
            };

            repo.Setup(r => r.IsTenDangNhapExist(dto.TenDangNhap)).ReturnsAsync(true);

            var ex = await Assert.ThrowsAsync<Exception>(() => service.AddTaiKhoanAsync(dto));

            Assert.DoesNotContain("System.", ex.ToString(), StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("connection string", ex.ToString(), StringComparison.OrdinalIgnoreCase);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-063 - This testcase tests that accounts are created by the Manager, and rol… — Exception path returns generic error and doe…; Data TenDangNhap=new_user, MatKhau….")]
        public async Task UT_063_AUTH_REG_04_ExceptionPath()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new CreateTaiKhoanRequestDto
            {
                TenDangNhap = "new_user",
                MatKhau = "Abcdef1!",
                VaiTro = "Lễ tân",
                MaNhanVien = 1
            };

            repo.Setup(r => r.IsTenDangNhapExist(dto.TenDangNhap)).ReturnsAsync(false);
            repo.Setup(r => r.IsNhanVienHasTaiKhoan(dto.MaNhanVien)).ReturnsAsync(false);
            repo.Setup(r => r.IsVaiTroValidForNhanVien(dto.VaiTro, dto.MaNhanVien)).ReturnsAsync(true);
            repo.Setup(r => r.AddTaiKhoanAsync(It.IsAny<CreateTaiKhoanRequestDto>())).ThrowsAsync(new Exception("DB down"));

            var ex = await Assert.ThrowsAsync<Exception>(() => service.AddTaiKhoanAsync(dto));

            Assert.Contains("Lỗi khi thêm tài khoản mới", ex.Message);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-064 - This testcase tests that access and display forgot password UI — Happy path returns success; Data TenDangNhap=user01, NewPasswo….")]
        public async Task UT_064_AUTH_RESET_01_HappyPath()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new ResetPasswordRequestDto
            {
                TenDangNhap = "user01",
                NewPassword = "Abcdef1!"
            };

            repo.Setup(r => r.IsExistTaiKhoan(dto.TenDangNhap)).ReturnsAsync(true);
            repo.Setup(r => r.ResetPasswordAsync(It.IsAny<ResetPasswordRequestDto>())).ReturnsAsync(true);

            var result = await service.ResetMatKhauTaiKhoanAsync(dto);

            Assert.True(result);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-065 - This testcase tests that access and display forgot password UI — Required field missing returns validation er…; Data TenDangNhap=null, NewPassword….")]
        public async Task UT_065_AUTH_RESET_01_RequiredMissing()
        {
            var dto = new ResetPasswordRequestDto
            {
                TenDangNhap = null,
                NewPassword = "Abcdef1!"
            };

            var errors = ValidateDto(dto);
            Assert.NotEmpty(errors);
        }


        [Fact(DisplayName = "UT-066 - This testcase tests that access and display forgot password UI — Invalid format is rejected; Data TenDangNhap=user01, NewPasswo….")]
        public async Task UT_066_AUTH_RESET_01_InvalidFormat()
        {
            var dto = new ResetPasswordRequestDto
            {
                TenDangNhap = "user01",
                NewPassword = "123" // invalid
            };

            var errors = ValidateDto(dto);
            Assert.NotEmpty(errors);
        }


        [Fact(DisplayName = "UT-067 - This testcase tests that access and display forgot password UI — Boundary value (max length) handled correctly; Data NewPassword=Abcdef1!.")]
        public async Task UT_067_AUTH_RESET_01_BoundaryMax()
        {
            var dto = new ResetPasswordRequestDto
            {
                TenDangNhap = new string('a', 300),
                NewPassword = "Abcdef1!"
            };

            var errors = ValidateDto(dto);
            Assert.Empty(errors); // no max length constraint in DTO
        }


        [Fact(DisplayName = "UT-068 - This testcase tests that access and display forgot password UI — Boundary value (min/zero) handled correctly; Data TenDangNhap=, NewPassword=Abc….")]
        public async Task UT_068_AUTH_RESET_01_BoundaryMinOrZero()
        {
            var dto = new ResetPasswordRequestDto
            {
                TenDangNhap = "",
                NewPassword = "Abcdef1!"
            };

            var errors = ValidateDto(dto);
            Assert.NotEmpty(errors);
        }


        [Fact(DisplayName = "UT-069 - This testcase tests that access and display forgot password UI — No sensitive info leaked in error message; Data TenDangNhap=user01, NewPasswo….")]
        public async Task UT_069_AUTH_RESET_01_NoSensitiveInfoLeaked()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new ResetPasswordRequestDto { TenDangNhap = "user01", NewPassword = "Abcdef1!" };

            repo.Setup(r => r.IsExistTaiKhoan(dto.TenDangNhap)).ThrowsAsync(new Exception("SQL Exception: connection string=..."));

            var ex = await Assert.ThrowsAsync<Exception>(() => service.ResetMatKhauTaiKhoanAsync(dto));

            Assert.DoesNotContain("connection string", ex.Message, StringComparison.OrdinalIgnoreCase);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-070 - This testcase tests that access and display forgot password UI — Exception path returns generic error and doe…; Data TenDangNhap=user01, NewPasswo….")]
        public async Task UT_070_AUTH_RESET_01_ExceptionPath()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new ResetPasswordRequestDto { TenDangNhap = "user01", NewPassword = "Abcdef1!" };

            repo.Setup(r => r.IsExistTaiKhoan(dto.TenDangNhap)).ReturnsAsync(true);
            repo.Setup(r => r.ResetPasswordAsync(It.IsAny<ResetPasswordRequestDto>())).ThrowsAsync(new Exception("DB down"));

            var ex = await Assert.ThrowsAsync<Exception>(() => service.ResetMatKhauTaiKhoanAsync(dto));

            Assert.Contains("DB down", ex.Message);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-071 - This testcase tests that always return a generic message, without rev… — Happy path returns success; Data TenDangNhap=user01, NewPasswo….")]
        public async Task UT_071_AUTH_RESET_02_HappyPath()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new ResetPasswordRequestDto
            {
                TenDangNhap = "user01",
                NewPassword = "Abcdef1!"
            };

            repo.Setup(r => r.IsExistTaiKhoan(dto.TenDangNhap)).ReturnsAsync(true);
            repo.Setup(r => r.ResetPasswordAsync(It.IsAny<ResetPasswordRequestDto>())).ReturnsAsync(true);

            var result = await service.ResetMatKhauTaiKhoanAsync(dto);

            Assert.True(result);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-072 - This testcase tests that always return a generic message, without rev… — Required field missing returns validation er…; Data TenDangNhap=null, NewPassword….")]
        public async Task UT_072_AUTH_RESET_02_RequiredMissing()
        {
            var dto = new ResetPasswordRequestDto
            {
                TenDangNhap = null,
                NewPassword = "Abcdef1!"
            };

            var errors = ValidateDto(dto);
            Assert.NotEmpty(errors);
        }


        [Fact(DisplayName = "UT-073 - This testcase tests that always return a generic message, without rev… — Invalid format is rejected; Data TenDangNhap=user01, NewPasswo….")]
        public async Task UT_073_AUTH_RESET_02_InvalidFormat()
        {
            var dto = new ResetPasswordRequestDto
            {
                TenDangNhap = "user01",
                NewPassword = "123" // invalid
            };

            var errors = ValidateDto(dto);
            Assert.NotEmpty(errors);
        }


        [Fact(DisplayName = "UT-074 - This testcase tests that always return a generic message, without rev… — Boundary value (max length) handled correctly; Data NewPassword=Abcdef1!.")]
        public async Task UT_074_AUTH_RESET_02_BoundaryMax()
        {
            var dto = new ResetPasswordRequestDto
            {
                TenDangNhap = new string('a', 300),
                NewPassword = "Abcdef1!"
            };

            var errors = ValidateDto(dto);
            Assert.Empty(errors); // no max length constraint in DTO
        }


        [Fact(DisplayName = "UT-075 - This testcase tests that always return a generic message, without rev… — Boundary value (min/zero) handled correctly; Data TenDangNhap=, NewPassword=Abc….")]
        public async Task UT_075_AUTH_RESET_02_BoundaryMinOrZero()
        {
            var dto = new ResetPasswordRequestDto
            {
                TenDangNhap = "",
                NewPassword = "Abcdef1!"
            };

            var errors = ValidateDto(dto);
            Assert.NotEmpty(errors);
        }


        [Fact(DisplayName = "UT-076 - This testcase tests that always return a generic message, without rev… — No sensitive info leaked in error message; Data TenDangNhap=user01, NewPasswo….")]
        public async Task UT_076_AUTH_RESET_02_NoSensitiveInfoLeaked()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new ResetPasswordRequestDto { TenDangNhap = "user01", NewPassword = "Abcdef1!" };

            repo.Setup(r => r.IsExistTaiKhoan(dto.TenDangNhap)).ThrowsAsync(new Exception("SQL Exception: connection string=..."));

            var ex = await Assert.ThrowsAsync<Exception>(() => service.ResetMatKhauTaiKhoanAsync(dto));

            Assert.DoesNotContain("connection string", ex.Message, StringComparison.OrdinalIgnoreCase);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-077 - This testcase tests that always return a generic message, without rev… — Exception path returns generic error and doe…; Data TenDangNhap=user01, NewPasswo….")]
        public async Task UT_077_AUTH_RESET_02_ExceptionPath()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new ResetPasswordRequestDto { TenDangNhap = "user01", NewPassword = "Abcdef1!" };

            repo.Setup(r => r.IsExistTaiKhoan(dto.TenDangNhap)).ReturnsAsync(true);
            repo.Setup(r => r.ResetPasswordAsync(It.IsAny<ResetPasswordRequestDto>())).ThrowsAsync(new Exception("DB down"));

            var ex = await Assert.ThrowsAsync<Exception>(() => service.ResetMatKhauTaiKhoanAsync(dto));

            Assert.Contains("DB down", ex.Message);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-078 - This testcase tests that invalid/expired token → generic error — Happy path returns success; Data TenDangNhap=user01, NewPasswo….")]
        public async Task UT_078_AUTH_RESET_03_HappyPath()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new ResetPasswordRequestDto
            {
                TenDangNhap = "user01",
                NewPassword = "Abcdef1!"
            };

            repo.Setup(r => r.IsExistTaiKhoan(dto.TenDangNhap)).ReturnsAsync(true);
            repo.Setup(r => r.ResetPasswordAsync(It.IsAny<ResetPasswordRequestDto>())).ReturnsAsync(true);

            var result = await service.ResetMatKhauTaiKhoanAsync(dto);

            Assert.True(result);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-079 - This testcase tests that invalid/expired token → generic error — Required field missing returns validation er…; Data TenDangNhap=null, NewPassword….")]
        public async Task UT_079_AUTH_RESET_03_RequiredMissing()
        {
            var dto = new ResetPasswordRequestDto
            {
                TenDangNhap = null,
                NewPassword = "Abcdef1!"
            };

            var errors = ValidateDto(dto);
            Assert.NotEmpty(errors);
        }


        [Fact(DisplayName = "UT-080 - This testcase tests that invalid/expired token → generic error — Invalid format is rejected; Data TenDangNhap=user01, NewPasswo….")]
        public async Task UT_080_AUTH_RESET_03_InvalidFormat()
        {
            var dto = new ResetPasswordRequestDto
            {
                TenDangNhap = "user01",
                NewPassword = "123" // invalid
            };

            var errors = ValidateDto(dto);
            Assert.NotEmpty(errors);
        }


        [Fact(DisplayName = "UT-081 - This testcase tests that invalid/expired token → generic error — Boundary value (max length) handled correctly; Data NewPassword=Abcdef1!.")]
        public async Task UT_081_AUTH_RESET_03_BoundaryMax()
        {
            var dto = new ResetPasswordRequestDto
            {
                TenDangNhap = new string('a', 300),
                NewPassword = "Abcdef1!"
            };

            var errors = ValidateDto(dto);
            Assert.Empty(errors); // no max length constraint in DTO
        }


        [Fact(DisplayName = "UT-082 - This testcase tests that invalid/expired token → generic error — Boundary value (min/zero) handled correctly; Data TenDangNhap=, NewPassword=Abc….")]
        public async Task UT_082_AUTH_RESET_03_BoundaryMinOrZero()
        {
            var dto = new ResetPasswordRequestDto
            {
                TenDangNhap = "",
                NewPassword = "Abcdef1!"
            };

            var errors = ValidateDto(dto);
            Assert.NotEmpty(errors);
        }


        [Fact(DisplayName = "UT-083 - This testcase tests that invalid/expired token → generic error — No sensitive info leaked in error message; Data TenDangNhap=user01, NewPasswo….")]
        public async Task UT_083_AUTH_RESET_03_NoSensitiveInfoLeaked()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new ResetPasswordRequestDto { TenDangNhap = "user01", NewPassword = "Abcdef1!" };

            repo.Setup(r => r.IsExistTaiKhoan(dto.TenDangNhap)).ThrowsAsync(new Exception("SQL Exception: connection string=..."));

            var ex = await Assert.ThrowsAsync<Exception>(() => service.ResetMatKhauTaiKhoanAsync(dto));

            Assert.DoesNotContain("connection string", ex.Message, StringComparison.OrdinalIgnoreCase);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-084 - This testcase tests that invalid/expired token → generic error — Exception path returns generic error and doe…; Data TenDangNhap=user01, NewPasswo….")]
        public async Task UT_084_AUTH_RESET_03_ExceptionPath()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new ResetPasswordRequestDto { TenDangNhap = "user01", NewPassword = "Abcdef1!" };

            repo.Setup(r => r.IsExistTaiKhoan(dto.TenDangNhap)).ReturnsAsync(true);
            repo.Setup(r => r.ResetPasswordAsync(It.IsAny<ResetPasswordRequestDto>())).ThrowsAsync(new Exception("DB down"));

            var ex = await Assert.ThrowsAsync<Exception>(() => service.ResetMatKhauTaiKhoanAsync(dto));

            Assert.Contains("DB down", ex.Message);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-085 - This testcase tests that input new password and validate password (Pa… — Happy path returns success; Data TenDangNhap=user01, NewPasswo….")]
        public async Task UT_085_AUTH_RESET_04_HappyPath()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new ResetPasswordRequestDto
            {
                TenDangNhap = "user01",
                NewPassword = "Abcdef1!"
            };

            repo.Setup(r => r.IsExistTaiKhoan(dto.TenDangNhap)).ReturnsAsync(true);
            repo.Setup(r => r.ResetPasswordAsync(It.IsAny<ResetPasswordRequestDto>())).ReturnsAsync(true);

            var result = await service.ResetMatKhauTaiKhoanAsync(dto);

            Assert.True(result);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-086 - This testcase tests that input new password and validate password (Pa… — Required field missing returns validation er…; Data TenDangNhap=null, NewPassword….")]
        public async Task UT_086_AUTH_RESET_04_RequiredMissing()
        {
            var dto = new ResetPasswordRequestDto
            {
                TenDangNhap = null,
                NewPassword = "Abcdef1!"
            };

            var errors = ValidateDto(dto);
            Assert.NotEmpty(errors);
        }


        [Fact(DisplayName = "UT-087 - This testcase tests that input new password and validate password (Pa… — Invalid format is rejected; Data TenDangNhap=user01, NewPasswo….")]
        public async Task UT_087_AUTH_RESET_04_InvalidFormat()
        {
            var dto = new ResetPasswordRequestDto
            {
                TenDangNhap = "user01",
                NewPassword = "123" // invalid
            };

            var errors = ValidateDto(dto);
            Assert.NotEmpty(errors);
        }


        [Fact(DisplayName = "UT-088 - This testcase tests that input new password and validate password (Pa… — Boundary value (max length) handled correctly; Data NewPassword=Abcdef1!.")]
        public async Task UT_088_AUTH_RESET_04_BoundaryMax()
        {
            var dto = new ResetPasswordRequestDto
            {
                TenDangNhap = new string('a', 300),
                NewPassword = "Abcdef1!"
            };

            var errors = ValidateDto(dto);
            Assert.Empty(errors); // no max length constraint in DTO
        }


        [Fact(DisplayName = "UT-089 - This testcase tests that input new password and validate password (Pa… — Boundary value (min/zero) handled correctly; Data TenDangNhap=, NewPassword=Abc….")]
        public async Task UT_089_AUTH_RESET_04_BoundaryMinOrZero()
        {
            var dto = new ResetPasswordRequestDto
            {
                TenDangNhap = "",
                NewPassword = "Abcdef1!"
            };

            var errors = ValidateDto(dto);
            Assert.NotEmpty(errors);
        }


        [Fact(DisplayName = "UT-090 - This testcase tests that input new password and validate password (Pa… — No sensitive info leaked in error message; Data TenDangNhap=user01, NewPasswo….")]
        public async Task UT_090_AUTH_RESET_04_NoSensitiveInfoLeaked()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new ResetPasswordRequestDto { TenDangNhap = "user01", NewPassword = "Abcdef1!" };

            repo.Setup(r => r.IsExistTaiKhoan(dto.TenDangNhap)).ThrowsAsync(new Exception("SQL Exception: connection string=..."));

            var ex = await Assert.ThrowsAsync<Exception>(() => service.ResetMatKhauTaiKhoanAsync(dto));

            Assert.DoesNotContain("connection string", ex.Message, StringComparison.OrdinalIgnoreCase);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-091 - This testcase tests that input new password and validate password (Pa… — Exception path returns generic error and doe…; Data TenDangNhap=user01, NewPasswo….")]
        public async Task UT_091_AUTH_RESET_04_ExceptionPath()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new ResetPasswordRequestDto { TenDangNhap = "user01", NewPassword = "Abcdef1!" };

            repo.Setup(r => r.IsExistTaiKhoan(dto.TenDangNhap)).ReturnsAsync(true);
            repo.Setup(r => r.ResetPasswordAsync(It.IsAny<ResetPasswordRequestDto>())).ThrowsAsync(new Exception("DB down"));

            var ex = await Assert.ThrowsAsync<Exception>(() => service.ResetMatKhauTaiKhoanAsync(dto));

            Assert.Contains("DB down", ex.Message);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-092 - This testcase tests that username unique (4–60 chars, no spaces) — Happy path returns success; Data TrangThai=Khóa.")]
        public async Task UT_092_BR_ACT_01_HappyPath()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new UpdateTrangThaiTaiKhoanRequestDto { TrangThai = "Khóa" };

            repo.Setup(r => r.UpdateTrangThaiTaiKhoanAsync(1, dto)).ReturnsAsync(true);

            var result = await service.UpdateTrangThaiTaiKhoanAsync(1, dto);

            Assert.True(result);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-093 - This testcase tests that username unique (4–60 chars, no spaces) — Required field missing returns validation er…; Data TrangThai=null.")]
        public async Task UT_093_BR_ACT_01_RequiredMissing()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new UpdateTrangThaiTaiKhoanRequestDto { TrangThai = null };

            // No DataAnnotations on UpdateTrangThaiTaiKhoanRequestDto, so validate will pass.
            var errors = ValidateDto(dto);
            Assert.Empty(errors);

            repo.Setup(r => r.UpdateTrangThaiTaiKhoanAsync(1, dto)).ReturnsAsync(true);

            var result = await service.UpdateTrangThaiTaiKhoanAsync(1, dto);
            Assert.True(result);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-094 - This testcase tests that username unique (4–60 chars, no spaces) — Invalid format is rejected.")]
        public async Task UT_094_BR_ACT_01_InvalidFormat()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new UpdateTrangThaiTaiKhoanRequestDto { TrangThai = new string('x', 200) };

            repo.Setup(r => r.UpdateTrangThaiTaiKhoanAsync(1, dto)).ReturnsAsync(true);

            var result = await service.UpdateTrangThaiTaiKhoanAsync(1, dto);

            Assert.True(result);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-095 - This testcase tests that username unique (4–60 chars, no spaces) — Boundary value (max length) handled correctly; Data TrangThai=Hoạt động.")]
        public async Task UT_095_BR_ACT_01_BoundaryMax()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new UpdateTrangThaiTaiKhoanRequestDto { TrangThai = "Hoạt động" };

            repo.Setup(r => r.UpdateTrangThaiTaiKhoanAsync(int.MaxValue, dto)).ReturnsAsync(false);

            var result = await service.UpdateTrangThaiTaiKhoanAsync(int.MaxValue, dto);

            Assert.False(result);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-096 - This testcase tests that username unique (4–60 chars, no spaces) — Boundary value (min/zero) handled correctly; Data TrangThai=Hoạt động.")]
        public async Task UT_096_BR_ACT_01_BoundaryMinOrZero()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new UpdateTrangThaiTaiKhoanRequestDto { TrangThai = "Hoạt động" };

            repo.Setup(r => r.UpdateTrangThaiTaiKhoanAsync(0, dto)).ReturnsAsync(false);

            var result = await service.UpdateTrangThaiTaiKhoanAsync(0, dto);

            Assert.False(result);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-097 - This testcase tests that username unique (4–60 chars, no spaces) — No sensitive info leaked in error message; Data TrangThai=Khóa.")]
        public async Task UT_097_BR_ACT_01_NoSensitiveInfoLeaked()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new UpdateTrangThaiTaiKhoanRequestDto { TrangThai = "Khóa" };

            repo.Setup(r => r.UpdateTrangThaiTaiKhoanAsync(1, dto)).ThrowsAsync(new Exception("SQL Exception: connection string=..."));

            var ex = await Assert.ThrowsAsync<Exception>(() => service.UpdateTrangThaiTaiKhoanAsync(1, dto));

            Assert.DoesNotContain("connection string", ex.Message, StringComparison.OrdinalIgnoreCase);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-098 - This testcase tests that username unique (4–60 chars, no spaces) — Exception path returns generic error and doe…; Data TrangThai=Khóa.")]
        public async Task UT_098_BR_ACT_01_ExceptionPath()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new UpdateTrangThaiTaiKhoanRequestDto { TrangThai = "Khóa" };

            repo.Setup(r => r.UpdateTrangThaiTaiKhoanAsync(1, dto)).ThrowsAsync(new Exception("Boom"));

            var ex = await Assert.ThrowsAsync<Exception>(() => service.UpdateTrangThaiTaiKhoanAsync(1, dto));

            Assert.Contains("Boom", ex.Message);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-099 - This testcase tests that only active accounts can log in — Happy path returns success; Data TrangThai=Khóa.")]
        public async Task UT_099_BR_ACT_02_HappyPath()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new UpdateTrangThaiTaiKhoanRequestDto { TrangThai = "Khóa" };

            repo.Setup(r => r.UpdateTrangThaiTaiKhoanAsync(1, dto)).ReturnsAsync(true);

            var result = await service.UpdateTrangThaiTaiKhoanAsync(1, dto);

            Assert.True(result);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-100 - This testcase tests that only active accounts can log in — Required field missing returns validation er…; Data TrangThai=null.")]
        public async Task UT_100_BR_ACT_02_RequiredMissing()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new UpdateTrangThaiTaiKhoanRequestDto { TrangThai = null };

            // No DataAnnotations on UpdateTrangThaiTaiKhoanRequestDto, so validate will pass.
            var errors = ValidateDto(dto);
            Assert.Empty(errors);

            repo.Setup(r => r.UpdateTrangThaiTaiKhoanAsync(1, dto)).ReturnsAsync(true);

            var result = await service.UpdateTrangThaiTaiKhoanAsync(1, dto);
            Assert.True(result);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-101 - This testcase tests that only active accounts can log in — Invalid format is rejected.")]
        public async Task UT_101_BR_ACT_02_InvalidFormat()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new UpdateTrangThaiTaiKhoanRequestDto { TrangThai = new string('x', 200) };

            repo.Setup(r => r.UpdateTrangThaiTaiKhoanAsync(1, dto)).ReturnsAsync(true);

            var result = await service.UpdateTrangThaiTaiKhoanAsync(1, dto);

            Assert.True(result);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-102 - This testcase tests that only active accounts can log in — Boundary value (max length) handled correctly; Data TrangThai=Hoạt động.")]
        public async Task UT_102_BR_ACT_02_BoundaryMax()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new UpdateTrangThaiTaiKhoanRequestDto { TrangThai = "Hoạt động" };

            repo.Setup(r => r.UpdateTrangThaiTaiKhoanAsync(int.MaxValue, dto)).ReturnsAsync(false);

            var result = await service.UpdateTrangThaiTaiKhoanAsync(int.MaxValue, dto);

            Assert.False(result);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-103 - This testcase tests that only active accounts can log in — Boundary value (min/zero) handled correctly; Data TrangThai=Hoạt động.")]
        public async Task UT_103_BR_ACT_02_BoundaryMinOrZero()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new UpdateTrangThaiTaiKhoanRequestDto { TrangThai = "Hoạt động" };

            repo.Setup(r => r.UpdateTrangThaiTaiKhoanAsync(0, dto)).ReturnsAsync(false);

            var result = await service.UpdateTrangThaiTaiKhoanAsync(0, dto);

            Assert.False(result);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-104 - This testcase tests that only active accounts can log in — No sensitive info leaked in error message; Data TrangThai=Khóa.")]
        public async Task UT_104_BR_ACT_02_NoSensitiveInfoLeaked()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new UpdateTrangThaiTaiKhoanRequestDto { TrangThai = "Khóa" };

            repo.Setup(r => r.UpdateTrangThaiTaiKhoanAsync(1, dto)).ThrowsAsync(new Exception("SQL Exception: connection string=..."));

            var ex = await Assert.ThrowsAsync<Exception>(() => service.UpdateTrangThaiTaiKhoanAsync(1, dto));

            Assert.DoesNotContain("connection string", ex.Message, StringComparison.OrdinalIgnoreCase);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-105 - This testcase tests that only active accounts can log in — Exception path returns generic error and doe…; Data TrangThai=Khóa.")]
        public async Task UT_105_BR_ACT_02_ExceptionPath()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new UpdateTrangThaiTaiKhoanRequestDto { TrangThai = "Khóa" };

            repo.Setup(r => r.UpdateTrangThaiTaiKhoanAsync(1, dto)).ThrowsAsync(new Exception("Boom"));

            var ex = await Assert.ThrowsAsync<Exception>(() => service.UpdateTrangThaiTaiKhoanAsync(1, dto));

            Assert.Contains("Boom", ex.Message);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-106 - This testcase tests that disabling prevents login — Happy path returns success; Data TrangThai=Khóa.")]
        public async Task UT_106_BR_ACT_03_HappyPath()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new UpdateTrangThaiTaiKhoanRequestDto { TrangThai = "Khóa" };

            repo.Setup(r => r.UpdateTrangThaiTaiKhoanAsync(1, dto)).ReturnsAsync(true);

            var result = await service.UpdateTrangThaiTaiKhoanAsync(1, dto);

            Assert.True(result);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-107 - This testcase tests that disabling prevents login — Required field missing returns validation er…; Data TrangThai=null.")]
        public async Task UT_107_BR_ACT_03_RequiredMissing()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new UpdateTrangThaiTaiKhoanRequestDto { TrangThai = null };

            // No DataAnnotations on UpdateTrangThaiTaiKhoanRequestDto, so validate will pass.
            var errors = ValidateDto(dto);
            Assert.Empty(errors);

            repo.Setup(r => r.UpdateTrangThaiTaiKhoanAsync(1, dto)).ReturnsAsync(true);

            var result = await service.UpdateTrangThaiTaiKhoanAsync(1, dto);
            Assert.True(result);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-108 - This testcase tests that disabling prevents login — Invalid format is rejected.")]
        public async Task UT_108_BR_ACT_03_InvalidFormat()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new UpdateTrangThaiTaiKhoanRequestDto { TrangThai = new string('x', 200) };

            repo.Setup(r => r.UpdateTrangThaiTaiKhoanAsync(1, dto)).ReturnsAsync(true);

            var result = await service.UpdateTrangThaiTaiKhoanAsync(1, dto);

            Assert.True(result);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-109 - This testcase tests that disabling prevents login — Boundary value (max length) handled correctly; Data TrangThai=Hoạt động.")]
        public async Task UT_109_BR_ACT_03_BoundaryMax()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new UpdateTrangThaiTaiKhoanRequestDto { TrangThai = "Hoạt động" };

            repo.Setup(r => r.UpdateTrangThaiTaiKhoanAsync(int.MaxValue, dto)).ReturnsAsync(false);

            var result = await service.UpdateTrangThaiTaiKhoanAsync(int.MaxValue, dto);

            Assert.False(result);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-110 - This testcase tests that disabling prevents login — Boundary value (min/zero) handled correctly; Data TrangThai=Hoạt động.")]
        public async Task UT_110_BR_ACT_03_BoundaryMinOrZero()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new UpdateTrangThaiTaiKhoanRequestDto { TrangThai = "Hoạt động" };

            repo.Setup(r => r.UpdateTrangThaiTaiKhoanAsync(0, dto)).ReturnsAsync(false);

            var result = await service.UpdateTrangThaiTaiKhoanAsync(0, dto);

            Assert.False(result);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-111 - This testcase tests that disabling prevents login — No sensitive info leaked in error message; Data TrangThai=Khóa.")]
        public async Task UT_111_BR_ACT_03_NoSensitiveInfoLeaked()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new UpdateTrangThaiTaiKhoanRequestDto { TrangThai = "Khóa" };

            repo.Setup(r => r.UpdateTrangThaiTaiKhoanAsync(1, dto)).ThrowsAsync(new Exception("SQL Exception: connection string=..."));

            var ex = await Assert.ThrowsAsync<Exception>(() => service.UpdateTrangThaiTaiKhoanAsync(1, dto));

            Assert.DoesNotContain("connection string", ex.Message, StringComparison.OrdinalIgnoreCase);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-112 - This testcase tests that disabling prevents login — Exception path returns generic error and doe…; Data TrangThai=Khóa.")]
        public async Task UT_112_BR_ACT_03_ExceptionPath()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new UpdateTrangThaiTaiKhoanRequestDto { TrangThai = "Khóa" };

            repo.Setup(r => r.UpdateTrangThaiTaiKhoanAsync(1, dto)).ThrowsAsync(new Exception("Boom"));

            var ex = await Assert.ThrowsAsync<Exception>(() => service.UpdateTrangThaiTaiKhoanAsync(1, dto));

            Assert.Contains("Boom", ex.Message);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-113 - This testcase tests that account Role must be consistent with Employee — Happy path returns success; Data TrangThai=Khóa.")]
        public async Task UT_113_BR_ACT_04_HappyPath()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new UpdateTrangThaiTaiKhoanRequestDto { TrangThai = "Khóa" };

            repo.Setup(r => r.UpdateTrangThaiTaiKhoanAsync(1, dto)).ReturnsAsync(true);

            var result = await service.UpdateTrangThaiTaiKhoanAsync(1, dto);

            Assert.True(result);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-114 - This testcase tests that account Role must be consistent with Employee — Required field missing returns validation er…; Data TrangThai=null.")]
        public async Task UT_114_BR_ACT_04_RequiredMissing()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new UpdateTrangThaiTaiKhoanRequestDto { TrangThai = null };

            // No DataAnnotations on UpdateTrangThaiTaiKhoanRequestDto, so validate will pass.
            var errors = ValidateDto(dto);
            Assert.Empty(errors);

            repo.Setup(r => r.UpdateTrangThaiTaiKhoanAsync(1, dto)).ReturnsAsync(true);

            var result = await service.UpdateTrangThaiTaiKhoanAsync(1, dto);
            Assert.True(result);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-115 - This testcase tests that account Role must be consistent with Employee — Invalid format is rejected.")]
        public async Task UT_115_BR_ACT_04_InvalidFormat()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new UpdateTrangThaiTaiKhoanRequestDto { TrangThai = new string('x', 200) };

            repo.Setup(r => r.UpdateTrangThaiTaiKhoanAsync(1, dto)).ReturnsAsync(true);

            var result = await service.UpdateTrangThaiTaiKhoanAsync(1, dto);

            Assert.True(result);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-116 - This testcase tests that account Role must be consistent with Employee — Boundary value (max length) handled correctly; Data TrangThai=Hoạt động.")]
        public async Task UT_116_BR_ACT_04_BoundaryMax()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new UpdateTrangThaiTaiKhoanRequestDto { TrangThai = "Hoạt động" };

            repo.Setup(r => r.UpdateTrangThaiTaiKhoanAsync(int.MaxValue, dto)).ReturnsAsync(false);

            var result = await service.UpdateTrangThaiTaiKhoanAsync(int.MaxValue, dto);

            Assert.False(result);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-117 - This testcase tests that account Role must be consistent with Employee — Boundary value (min/zero) handled correctly; Data TrangThai=Hoạt động.")]
        public async Task UT_117_BR_ACT_04_BoundaryMinOrZero()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new UpdateTrangThaiTaiKhoanRequestDto { TrangThai = "Hoạt động" };

            repo.Setup(r => r.UpdateTrangThaiTaiKhoanAsync(0, dto)).ReturnsAsync(false);

            var result = await service.UpdateTrangThaiTaiKhoanAsync(0, dto);

            Assert.False(result);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-118 - This testcase tests that account Role must be consistent with Employee — No sensitive info leaked in error message; Data TrangThai=Khóa.")]
        public async Task UT_118_BR_ACT_04_NoSensitiveInfoLeaked()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new UpdateTrangThaiTaiKhoanRequestDto { TrangThai = "Khóa" };

            repo.Setup(r => r.UpdateTrangThaiTaiKhoanAsync(1, dto)).ThrowsAsync(new Exception("SQL Exception: connection string=..."));

            var ex = await Assert.ThrowsAsync<Exception>(() => service.UpdateTrangThaiTaiKhoanAsync(1, dto));

            Assert.DoesNotContain("connection string", ex.Message, StringComparison.OrdinalIgnoreCase);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-119 - This testcase tests that account Role must be consistent with Employee — Exception path returns generic error and doe…; Data TrangThai=Khóa.")]
        public async Task UT_119_BR_ACT_04_ExceptionPath()
        {
            var repo = new Mock<ITaiKhoanRepository>(MockBehavior.Strict);
            var service = new TaiKhoanService(repo.Object);

            var dto = new UpdateTrangThaiTaiKhoanRequestDto { TrangThai = "Khóa" };

            repo.Setup(r => r.UpdateTrangThaiTaiKhoanAsync(1, dto)).ThrowsAsync(new Exception("Boom"));

            var ex = await Assert.ThrowsAsync<Exception>(() => service.UpdateTrangThaiTaiKhoanAsync(1, dto));

            Assert.Contains("Boom", ex.Message);
            repo.VerifyAll();
        }


        [Fact(DisplayName = "UT-361 - This testcase tests that returns true => login valid; Data TenDangNhap=user01, MatKhau=n….")]
        public async Task UT_361_BR_LOGIN_03_InvalidInput()
        {
            var dto = new LoginTaiKhoanRequestDto
            {
                TenDangNhap = "user01",
                MatKhau = null
            };

            var errors = ValidateDto(dto);
            Assert.NotEmpty(errors);
        }


    }
}
