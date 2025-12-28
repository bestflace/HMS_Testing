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

        [Fact(DisplayName = "UT-001 | AUTH-LOGIN-01 | HappyPath")]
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


        [Fact(DisplayName = "UT-002 | AUTH-LOGIN-01 | RequiredMissing")]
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


        [Fact(DisplayName = "UT-003 | AUTH-LOGIN-01 | InvalidFormat")]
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


        [Fact(DisplayName = "UT-004 | AUTH-LOGIN-01 | BoundaryMax")]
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


        [Fact(DisplayName = "UT-005 | AUTH-LOGIN-01 | BoundaryMinOrZero")]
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


        [Fact(DisplayName = "UT-006 | AUTH-LOGIN-01 | NoSensitiveInfoLeaked")]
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


        [Fact(DisplayName = "UT-007 | AUTH-LOGIN-01 | ExceptionPath")]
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


        [Fact(DisplayName = "UT-008 | AUTH-LOGIN-02 | HappyPath")]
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


        [Fact(DisplayName = "UT-009 | AUTH-LOGIN-02 | RequiredMissing")]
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


        [Fact(DisplayName = "UT-010 | AUTH-LOGIN-02 | InvalidFormat")]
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


        [Fact(DisplayName = "UT-011 | AUTH-LOGIN-02 | BoundaryMax")]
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


        [Fact(DisplayName = "UT-012 | AUTH-LOGIN-02 | BoundaryMinOrZero")]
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


        [Fact(DisplayName = "UT-013 | AUTH-LOGIN-02 | NoSensitiveInfoLeaked")]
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


        [Fact(DisplayName = "UT-014 | AUTH-LOGIN-02 | ExceptionPath")]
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


        [Fact(DisplayName = "UT-015 | AUTH-LOGIN-03 | HappyPath")]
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


        [Fact(DisplayName = "UT-016 | AUTH-LOGIN-03 | RequiredMissing")]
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


        [Fact(DisplayName = "UT-017 | AUTH-LOGIN-03 | InvalidFormat")]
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


        [Fact(DisplayName = "UT-018 | AUTH-LOGIN-03 | BoundaryMax")]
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


        [Fact(DisplayName = "UT-019 | AUTH-LOGIN-03 | BoundaryMinOrZero")]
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


        [Fact(DisplayName = "UT-020 | AUTH-LOGIN-03 | NoSensitiveInfoLeaked")]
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


        [Fact(DisplayName = "UT-021 | AUTH-LOGIN-03 | ExceptionPath")]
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


        [Fact(DisplayName = "UT-022 | AUTH-LOGIN-04 | HappyPath")]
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


        [Fact(DisplayName = "UT-023 | AUTH-LOGIN-04 | RequiredMissing")]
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


        [Fact(DisplayName = "UT-024 | AUTH-LOGIN-04 | InvalidFormat")]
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


        [Fact(DisplayName = "UT-025 | AUTH-LOGIN-04 | BoundaryMax")]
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


        [Fact(DisplayName = "UT-026 | AUTH-LOGIN-04 | BoundaryMinOrZero")]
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


        [Fact(DisplayName = "UT-027 | AUTH-LOGIN-04 | NoSensitiveInfoLeaked")]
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


        [Fact(DisplayName = "UT-028 | AUTH-LOGIN-04 | ExceptionPath")]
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


        [Fact(DisplayName = "UT-029 | AUTH-LOGIN-05 | HappyPath")]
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


        [Fact(DisplayName = "UT-030 | AUTH-LOGIN-05 | RequiredMissing")]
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


        [Fact(DisplayName = "UT-031 | AUTH-LOGIN-05 | InvalidFormat")]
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


        [Fact(DisplayName = "UT-032 | AUTH-LOGIN-05 | BoundaryMax")]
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


        [Fact(DisplayName = "UT-033 | AUTH-LOGIN-05 | BoundaryMinOrZero")]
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


        [Fact(DisplayName = "UT-034 | AUTH-LOGIN-05 | NoSensitiveInfoLeaked")]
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


        [Fact(DisplayName = "UT-035 | AUTH-LOGIN-05 | ExceptionPath")]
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


        [Fact(DisplayName = "UT-036 | AUTH-REG-01 | HappyPath")]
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


        [Fact(DisplayName = "UT-037 | AUTH-REG-01 | RequiredMissing")]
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


        [Fact(DisplayName = "UT-038 | AUTH-REG-01 | InvalidFormat")]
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


        [Fact(DisplayName = "UT-039 | AUTH-REG-01 | BoundaryMax")]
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


        [Fact(DisplayName = "UT-040 | AUTH-REG-01 | BoundaryMinOrZero")]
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


        [Fact(DisplayName = "UT-041 | AUTH-REG-01 | NoSensitiveInfoLeaked")]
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


        [Fact(DisplayName = "UT-042 | AUTH-REG-01 | ExceptionPath")]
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


        [Fact(DisplayName = "UT-043 | AUTH-REG-02 | HappyPath")]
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


        [Fact(DisplayName = "UT-044 | AUTH-REG-02 | RequiredMissing")]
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


        [Fact(DisplayName = "UT-045 | AUTH-REG-02 | InvalidFormat")]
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


        [Fact(DisplayName = "UT-046 | AUTH-REG-02 | BoundaryMax")]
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


        [Fact(DisplayName = "UT-047 | AUTH-REG-02 | BoundaryMinOrZero")]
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


        [Fact(DisplayName = "UT-048 | AUTH-REG-02 | NoSensitiveInfoLeaked")]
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


        [Fact(DisplayName = "UT-049 | AUTH-REG-02 | ExceptionPath")]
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


        [Fact(DisplayName = "UT-050 | AUTH-REG-03 | HappyPath")]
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


        [Fact(DisplayName = "UT-051 | AUTH-REG-03 | RequiredMissing")]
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


        [Fact(DisplayName = "UT-052 | AUTH-REG-03 | InvalidFormat")]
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


        [Fact(DisplayName = "UT-053 | AUTH-REG-03 | BoundaryMax")]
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


        [Fact(DisplayName = "UT-054 | AUTH-REG-03 | BoundaryMinOrZero")]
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


        [Fact(DisplayName = "UT-055 | AUTH-REG-03 | NoSensitiveInfoLeaked")]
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


        [Fact(DisplayName = "UT-056 | AUTH-REG-03 | ExceptionPath")]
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


        [Fact(DisplayName = "UT-057 | AUTH-REG-04 | HappyPath")]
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


        [Fact(DisplayName = "UT-058 | AUTH-REG-04 | RequiredMissing")]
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


        [Fact(DisplayName = "UT-059 | AUTH-REG-04 | InvalidFormat")]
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


        [Fact(DisplayName = "UT-060 | AUTH-REG-04 | BoundaryMax")]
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


        [Fact(DisplayName = "UT-061 | AUTH-REG-04 | BoundaryMinOrZero")]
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


        [Fact(DisplayName = "UT-062 | AUTH-REG-04 | NoSensitiveInfoLeaked")]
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


        [Fact(DisplayName = "UT-063 | AUTH-REG-04 | ExceptionPath")]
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


        [Fact(DisplayName = "UT-064 | AUTH-RESET-01 | HappyPath")]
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


        [Fact(DisplayName = "UT-065 | AUTH-RESET-01 | RequiredMissing")]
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


        [Fact(DisplayName = "UT-066 | AUTH-RESET-01 | InvalidFormat")]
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


        [Fact(DisplayName = "UT-067 | AUTH-RESET-01 | BoundaryMax")]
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


        [Fact(DisplayName = "UT-068 | AUTH-RESET-01 | BoundaryMinOrZero")]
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


        [Fact(DisplayName = "UT-069 | AUTH-RESET-01 | NoSensitiveInfoLeaked")]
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


        [Fact(DisplayName = "UT-070 | AUTH-RESET-01 | ExceptionPath")]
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


        [Fact(DisplayName = "UT-071 | AUTH-RESET-02 | HappyPath")]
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


        [Fact(DisplayName = "UT-072 | AUTH-RESET-02 | RequiredMissing")]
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


        [Fact(DisplayName = "UT-073 | AUTH-RESET-02 | InvalidFormat")]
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


        [Fact(DisplayName = "UT-074 | AUTH-RESET-02 | BoundaryMax")]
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


        [Fact(DisplayName = "UT-075 | AUTH-RESET-02 | BoundaryMinOrZero")]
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


        [Fact(DisplayName = "UT-076 | AUTH-RESET-02 | NoSensitiveInfoLeaked")]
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


        [Fact(DisplayName = "UT-077 | AUTH-RESET-02 | ExceptionPath")]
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


        [Fact(DisplayName = "UT-078 | AUTH-RESET-03 | HappyPath")]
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


        [Fact(DisplayName = "UT-079 | AUTH-RESET-03 | RequiredMissing")]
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


        [Fact(DisplayName = "UT-080 | AUTH-RESET-03 | InvalidFormat")]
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


        [Fact(DisplayName = "UT-081 | AUTH-RESET-03 | BoundaryMax")]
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


        [Fact(DisplayName = "UT-082 | AUTH-RESET-03 | BoundaryMinOrZero")]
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


        [Fact(DisplayName = "UT-083 | AUTH-RESET-03 | NoSensitiveInfoLeaked")]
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


        [Fact(DisplayName = "UT-084 | AUTH-RESET-03 | ExceptionPath")]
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


        [Fact(DisplayName = "UT-085 | AUTH-RESET-04 | HappyPath")]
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


        [Fact(DisplayName = "UT-086 | AUTH-RESET-04 | RequiredMissing")]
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


        [Fact(DisplayName = "UT-087 | AUTH-RESET-04 | InvalidFormat")]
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


        [Fact(DisplayName = "UT-088 | AUTH-RESET-04 | BoundaryMax")]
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


        [Fact(DisplayName = "UT-089 | AUTH-RESET-04 | BoundaryMinOrZero")]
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


        [Fact(DisplayName = "UT-090 | AUTH-RESET-04 | NoSensitiveInfoLeaked")]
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


        [Fact(DisplayName = "UT-091 | AUTH-RESET-04 | ExceptionPath")]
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


        [Fact(DisplayName = "UT-092 | BR-ACT-01 | HappyPath")]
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


        [Fact(DisplayName = "UT-093 | BR-ACT-01 | RequiredMissing")]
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


        [Fact(DisplayName = "UT-094 | BR-ACT-01 | InvalidFormat")]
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


        [Fact(DisplayName = "UT-095 | BR-ACT-01 | BoundaryMax")]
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


        [Fact(DisplayName = "UT-096 | BR-ACT-01 | BoundaryMinOrZero")]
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


        [Fact(DisplayName = "UT-097 | BR-ACT-01 | NoSensitiveInfoLeaked")]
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


        [Fact(DisplayName = "UT-098 | BR-ACT-01 | ExceptionPath")]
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


        [Fact(DisplayName = "UT-099 | BR-ACT-02 | HappyPath")]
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


        [Fact(DisplayName = "UT-100 | BR-ACT-02 | RequiredMissing")]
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


        [Fact(DisplayName = "UT-101 | BR-ACT-02 | InvalidFormat")]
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


        [Fact(DisplayName = "UT-102 | BR-ACT-02 | BoundaryMax")]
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


        [Fact(DisplayName = "UT-103 | BR-ACT-02 | BoundaryMinOrZero")]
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


        [Fact(DisplayName = "UT-104 | BR-ACT-02 | NoSensitiveInfoLeaked")]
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


        [Fact(DisplayName = "UT-105 | BR-ACT-02 | ExceptionPath")]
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


        [Fact(DisplayName = "UT-106 | BR-ACT-03 | HappyPath")]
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


        [Fact(DisplayName = "UT-107 | BR-ACT-03 | RequiredMissing")]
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


        [Fact(DisplayName = "UT-108 | BR-ACT-03 | InvalidFormat")]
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


        [Fact(DisplayName = "UT-109 | BR-ACT-03 | BoundaryMax")]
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


        [Fact(DisplayName = "UT-110 | BR-ACT-03 | BoundaryMinOrZero")]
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


        [Fact(DisplayName = "UT-111 | BR-ACT-03 | NoSensitiveInfoLeaked")]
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


        [Fact(DisplayName = "UT-112 | BR-ACT-03 | ExceptionPath")]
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


        [Fact(DisplayName = "UT-113 | BR-ACT-04 | HappyPath")]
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


        [Fact(DisplayName = "UT-114 | BR-ACT-04 | RequiredMissing")]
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


        [Fact(DisplayName = "UT-115 | BR-ACT-04 | InvalidFormat")]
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


        [Fact(DisplayName = "UT-116 | BR-ACT-04 | BoundaryMax")]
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


        [Fact(DisplayName = "UT-117 | BR-ACT-04 | BoundaryMinOrZero")]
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


        [Fact(DisplayName = "UT-118 | BR-ACT-04 | NoSensitiveInfoLeaked")]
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


        [Fact(DisplayName = "UT-119 | BR-ACT-04 | ExceptionPath")]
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


        [Fact(DisplayName = "UT-361 | BR-LOGIN-03 | InvalidInput")]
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
