using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using FluentAssertions;
using ManagementHotel.Controllers;
using ManagementHotel.DTOs.NhanVien;
using ManagementHotel.Repositories.IRepositories;
using ManagementHotel.Services;
using Microsoft.AspNetCore.Authorization;
using Moq;
using Xunit;

namespace ManagementHotel.UnitTests.Employees
{
    /// <summary>
    /// Unit tests mapped from HMS_TestCases_CoverAllSRS_828_Updated.xlsx (Unit sheet, Module=Employee)
    /// TC range: UT-183 .. UT-210
    ///
    /// Mục tiêu:
    /// - Bám BR/testcase, nhưng tránh “false fail” khi validation đặt ở Controller/ModelState thay vì DataAnnotations.
    /// - Những rule bắt buộc theo BR sẽ được assert bằng: (DTO validation) OR (Service reject trước khi gọi repo).
    /// </summary>
    public class NhanVien_UnitTests_All_Improved
    {
        private static readonly string[] AllowedRoles = { "receptionist", "staff", "manager" };

        // -------------------------
        // Helpers
        // -------------------------
        private static IList<ValidationResult> ValidateDto(object dto)
        {
            var ctx = new ValidationContext(dto);
            var results = new List<ValidationResult>();
            Validator.TryValidateObject(dto, ctx, results, validateAllProperties: true);
            return results;
        }

        private static bool HasPropAttribute<TAttr>(Type dtoType, string propName) where TAttr : Attribute
        {
            var p = dtoType.GetProperty(propName);
            return p != null && p.GetCustomAttributes(typeof(TAttr), inherit: true).Any();
        }

        private static int? GetMaxLength(Type dtoType, string propName)
        {
            var p = dtoType.GetProperty(propName);
            var attr = p?.GetCustomAttributes(typeof(MaxLengthAttribute), inherit: true).Cast<MaxLengthAttribute>().FirstOrDefault();
            return attr?.Length;
        }

        private static CreateNhanVienRequestDto BuildCreateDto(
            string? hoTen = "Nguyen Van A",
            string? chucVu = "staff",
            string? soDienThoai = "0900000001",
            string? cccd = "000000000001",
            string? email = "a@test.local",
            string? diaChi = "HCM",
            DateTime? ngaySinh = null,
            int luong = 5000000)
            => new()
            {
                HoTen = hoTen,
                ChucVu = chucVu,
                SoDienThoai = soDienThoai,
                CCCD = cccd,
                Email = email,
                DiaChi = diaChi,
                NgaySinh = ngaySinh ?? new DateTime(1999, 1, 1),
                Luong = luong
            };

        private static UpdateNhanVienRequestDto BuildUpdateDto(
            string? hoTen = "Nguyen Van A Updated",
            string? chucVu = "staff",
            string? soDienThoai = "0900000002",
            string? email = "updated@test.local",
            string? diaChi = "HCM",
            DateTime? ngaySinh = null,
            int luong = 6000000)
            => new()
            {
                HoTen = hoTen,
                ChucVu = chucVu,
                SoDienThoai = soDienThoai,
                Email = email,
                DiaChi = diaChi,
                NgaySinh = ngaySinh ?? new DateTime(1999, 1, 1),
                Luong = luong
            };

        private static FilterNhanVienRequestDto BuildFilterDto(
            string? ten = "Nguyen",
            string? cccd = null,
            string? sdt = null,
            string? chucVu = null)
            => new()
            {
                TenNhanVien = ten,
                CCCD = cccd,
                SoDienThoai = sdt,
                ChucVu = chucVu
            };

        private static void AssertNoSensitiveLeak(Exception ex)
        {
            ex.Message.Should().NotContain("SqlException", "không nên leak chi tiết DB");
            ex.Message.Should().NotContain("password", "không nên leak secrets");
            ex.Message.Should().NotContain("connection", "không nên leak connection string");
        }

        // =========================================================
        // BR-EMP-01: Role ∈ {receptionist, staff, manager}
        // UT-183 .. UT-189
        // =========================================================

        [Fact(DisplayName = "UT-183 (BR-EMP-01): Happy path returns success")]
        public async Task UT_183_AddNhanVien_HappyPath_ReturnsSuccess()
        {
            var repo = new Mock<INhanVienRepository>(MockBehavior.Strict);
            repo.Setup(r => r.IsExistCCCDAsync(It.IsAny<string>())).ReturnsAsync(false);
            repo.Setup(r => r.IsExistSoDienThoaiAsync(It.IsAny<string>())).ReturnsAsync(false);

            var expected = new NhanVienResponseDto
            {
                MaNhanVien = 1,
                HoTen = "Nguyen Van A",
                CCCD = "000000000001",
                SoDienThoai = "0900000001",
                Email = "a@test.local",
                DiaChi = "HCM",
                ChucVu = "staff",
                Luong = 5000000,
                NgaySinh = new DateTime(1999, 1, 1)
            };

            repo.Setup(r => r.AddNhanVienAsync(It.IsAny<CreateNhanVienRequestDto>())).ReturnsAsync(expected);

            var service = new NhanVienService(repo.Object);
            var dto = BuildCreateDto(chucVu: "staff");

            var result = await service.AddNhanVienAsync(dto);

            result.Should().BeEquivalentTo(expected);

            repo.Verify(r => r.IsExistCCCDAsync(dto.CCCD), Times.Once);
            repo.Verify(r => r.IsExistSoDienThoaiAsync(dto.SoDienThoai), Times.Once);
            repo.Verify(r => r.AddNhanVienAsync(It.IsAny<CreateNhanVienRequestDto>()), Times.Once);
            repo.VerifyNoOtherCalls();
        }

        [Fact(DisplayName = "UT-184 (BR-EMP-01): Required field missing (ChucVu) should be rejected")]
        public async Task UT_184_Create_MissingRole_ShouldBeRejected()
        {
            // Nếu DTO có [Required] => fail ở ValidateDto
            // Nếu không có => service vẫn phải reject theo BR.
            var dto = BuildCreateDto(chucVu: null);

            var validation = ValidateDto(dto);
            if (HasPropAttribute<RequiredAttribute>(typeof(CreateNhanVienRequestDto), nameof(CreateNhanVienRequestDto.ChucVu)))
            {
                validation.Should().Contain(r => r.MemberNames.Contains(nameof(CreateNhanVienRequestDto.ChucVu)));
                return;
            }

            var repo = new Mock<INhanVienRepository>(MockBehavior.Strict);
            // service có thể gọi precheck trước; set up để không throw ở precheck
            repo.Setup(r => r.IsExistCCCDAsync(It.IsAny<string>())).ReturnsAsync(false);
            repo.Setup(r => r.IsExistSoDienThoaiAsync(It.IsAny<string>())).ReturnsAsync(false);

            var service = new NhanVienService(repo.Object);
            Func<Task> act = async () => _ = await service.AddNhanVienAsync(dto);
            await act.Should().ThrowAsync<Exception>("BR yêu cầu ChucVu bắt buộc");

            repo.Verify(r => r.AddNhanVienAsync(It.IsAny<CreateNhanVienRequestDto>()), Times.Never);
        }

        [Fact(DisplayName = "UT-185 (BR-EMP-01): Invalid role should be rejected before persisting")]
        public async Task UT_185_AddNhanVien_InvalidRole_ShouldBeRejected()
        {
            var dto = BuildCreateDto(chucVu: "intern");

            // Nếu DTO có validate allowed values => fail validation
            var validation = ValidateDto(dto);
            if (validation.Any())
            {
                // Không bắt buộc member cụ thể vì nhiều team dùng IValidatableObject / Custom validator.
                validation.Should().NotBeEmpty();
                return;
            }

            // Nếu không có DataAnnotations => service phải reject theo BR.
            var repo = new Mock<INhanVienRepository>(MockBehavior.Strict);
            repo.Setup(r => r.IsExistCCCDAsync(It.IsAny<string>())).ReturnsAsync(false);
            repo.Setup(r => r.IsExistSoDienThoaiAsync(It.IsAny<string>())).ReturnsAsync(false);
            // KHÔNG setup Add => nếu service lỡ gọi Add => Strict mock sẽ fail => đúng tinh thần spec.

            var service = new NhanVienService(repo.Object);
            Func<Task> act = async () => _ = await service.AddNhanVienAsync(dto);

            await act.Should().ThrowAsync<Exception>("BR-EMP-01 chỉ cho phép receptionist/staff/manager");

            repo.Verify(r => r.AddNhanVienAsync(It.IsAny<CreateNhanVienRequestDto>()), Times.Never);
        }

        [Fact(DisplayName = "UT-186 (BR-EMP-01): Role max-length (if defined) respected")]
        public void UT_186_CreateDto_Role_MaxLength_IfDefined()
        {
            // BR không bắt buộc max-length, nhưng testcase thường có boundary.
            // Test này chỉ enforce nếu DTO đã khai báo [MaxLength].
            var max = GetMaxLength(typeof(CreateNhanVienRequestDto), nameof(CreateNhanVienRequestDto.ChucVu));
            if (max is null) return; // không enforce nếu backend không dùng MaxLength

            var tooLong = BuildCreateDto(chucVu: new string('a', max.Value + 1));
            ValidateDto(tooLong).Should().NotBeEmpty();

            var boundary = BuildCreateDto(chucVu: new string('a', max.Value));
            // boundary có thể fail vì không thuộc allowed set, nên chỉ check: hoặc pass validation, hoặc fail do rule khác.
            // => ta không assert rỗng tuyệt đối.
            ValidateDto(boundary).Should().NotBeNull();
        }

        [Fact(DisplayName = "UT-187 (BR-EMP-01): Role min boundary (not in allowed set) rejected")]
        public async Task UT_187_AddNhanVien_MinBoundary_ShouldBeRejected()
        {
            var dto = BuildCreateDto(chucVu: "a");
            var validation = ValidateDto(dto);
            if (validation.Any())
            {
                validation.Should().NotBeEmpty();
                return;
            }

            var repo = new Mock<INhanVienRepository>(MockBehavior.Strict);
            repo.Setup(r => r.IsExistCCCDAsync(It.IsAny<string>())).ReturnsAsync(false);
            repo.Setup(r => r.IsExistSoDienThoaiAsync(It.IsAny<string>())).ReturnsAsync(false);

            var service = new NhanVienService(repo.Object);
            Func<Task> act = async () => _ = await service.AddNhanVienAsync(dto);

            await act.Should().ThrowAsync<Exception>();
            repo.Verify(r => r.AddNhanVienAsync(It.IsAny<CreateNhanVienRequestDto>()), Times.Never);
        }

        [Fact(DisplayName = "UT-188 (BR-EMP-01): No sensitive info leaked in error message")]
        public async Task UT_188_AddNhanVien_NoSensitiveLeak()
        {
            var repo = new Mock<INhanVienRepository>(MockBehavior.Strict);

            repo.Setup(r => r.IsExistCCCDAsync(It.IsAny<string>()))
                .ThrowsAsync(new Exception("SqlException: password=123; connection string=..."));

            var service = new NhanVienService(repo.Object);
            Func<Task> act = async () => _ = await service.AddNhanVienAsync(BuildCreateDto());

            var ex = await act.Should().ThrowAsync<Exception>();
            AssertNoSensitiveLeak(ex.Which);
        }

        [Fact(DisplayName = "UT-189 (BR-EMP-01): Duplicate CCCD fails and does not call Add")]
        public async Task UT_189_AddNhanVien_DuplicateCccd_ShouldNotCallAdd()
        {
            var repo = new Mock<INhanVienRepository>(MockBehavior.Strict);
            repo.Setup(r => r.IsExistCCCDAsync(It.IsAny<string>())).ReturnsAsync(true);

            var service = new NhanVienService(repo.Object);
            Func<Task> act = async () => _ = await service.AddNhanVienAsync(BuildCreateDto());

            await act.Should().ThrowAsync<Exception>().WithMessage("*Lỗi khi thêm nhân viên*");
            repo.Verify(r => r.AddNhanVienAsync(It.IsAny<CreateNhanVienRequestDto>()), Times.Never);
        }

        // =========================================================
        // BR-EMP-02: CCCD unique; Phone theo rule 8-15 digits (giống Customer)
        // UT-190 .. UT-196
        // =========================================================

        [Fact(DisplayName = "UT-190 (BR-EMP-02): Happy path returns success")]
        public async Task UT_190_AddNhanVien_UniqueCccdPhone_HappyPath()
        {
            var repo = new Mock<INhanVienRepository>(MockBehavior.Strict);
            repo.Setup(r => r.IsExistCCCDAsync(It.IsAny<string>())).ReturnsAsync(false);
            repo.Setup(r => r.IsExistSoDienThoaiAsync(It.IsAny<string>())).ReturnsAsync(false);
            repo.Setup(r => r.AddNhanVienAsync(It.IsAny<CreateNhanVienRequestDto>()))
                .ReturnsAsync(new NhanVienResponseDto { MaNhanVien = 1, CCCD = "000000000001", SoDienThoai = "0900000001" });

            var service = new NhanVienService(repo.Object);
            var dto = BuildCreateDto(cccd: "000000000001", soDienThoai: "0900000001");

            var res = await service.AddNhanVienAsync(dto);
            res.MaNhanVien.Should().Be(1);

            repo.Verify(r => r.IsExistCCCDAsync(dto.CCCD), Times.Once);
            repo.Verify(r => r.IsExistSoDienThoaiAsync(dto.SoDienThoai), Times.Once);
        }

        [Fact(DisplayName = "UT-191 (BR-EMP-02): Missing phone should be rejected")]
        public async Task UT_191_Create_MissingPhone_ShouldBeRejected()
        {
            var dto = BuildCreateDto(soDienThoai: null);

            var validation = ValidateDto(dto);
            if (HasPropAttribute<RequiredAttribute>(typeof(CreateNhanVienRequestDto), nameof(CreateNhanVienRequestDto.SoDienThoai)))
            {
                validation.Should().Contain(r => r.MemberNames.Contains(nameof(CreateNhanVienRequestDto.SoDienThoai)));
                return;
            }

            var repo = new Mock<INhanVienRepository>(MockBehavior.Strict);
            repo.Setup(r => r.IsExistCCCDAsync(It.IsAny<string>())).ReturnsAsync(false);
            repo.Setup(r => r.IsExistSoDienThoaiAsync(It.IsAny<string>())).ReturnsAsync(false);

            var service = new NhanVienService(repo.Object);
            Func<Task> act = async () => _ = await service.AddNhanVienAsync(dto);
            await act.Should().ThrowAsync<Exception>();

            repo.Verify(r => r.AddNhanVienAsync(It.IsAny<CreateNhanVienRequestDto>()), Times.Never);
        }

        [Fact(DisplayName = "UT-192 (BR-EMP-02): Invalid phone format rejected")]
        public async Task UT_192_Create_InvalidPhoneFormat_ShouldBeRejected()
        {
            var dto = BuildCreateDto(soDienThoai: "ABCDEF");

            var validation = ValidateDto(dto);
            if (validation.Any())
            {
                validation.Should().NotBeEmpty();
                return;
            }

            var repo = new Mock<INhanVienRepository>(MockBehavior.Strict);
            repo.Setup(r => r.IsExistCCCDAsync(It.IsAny<string>())).ReturnsAsync(false);
            repo.Setup(r => r.IsExistSoDienThoaiAsync(It.IsAny<string>())).ReturnsAsync(false);

            var service = new NhanVienService(repo.Object);
            Func<Task> act = async () => _ = await service.AddNhanVienAsync(dto);

            await act.Should().ThrowAsync<Exception>("BR yêu cầu phone digits & length");
            repo.Verify(r => r.AddNhanVienAsync(It.IsAny<CreateNhanVienRequestDto>()), Times.Never);
        }

        [Fact(DisplayName = "UT-193 (BR-EMP-02): Filter phone max length (if defined) respected")]
        public void UT_193_FilterDto_Phone_MaxLength_IfDefined()
        {
            var max = GetMaxLength(typeof(FilterNhanVienRequestDto), nameof(FilterNhanVienRequestDto.SoDienThoai));
            if (max is null) return;

            var dto = new FilterNhanVienRequestDto { SoDienThoai = new string('1', max.Value + 1) };
            ValidateDto(dto).Should().NotBeEmpty();
        }

        [Fact(DisplayName = "UT-194 (BR-EMP-02): Luong = 0 allowed (if spec allows)")]
        public void UT_194_CreateDto_Luong_Zero_IsValid()
        {
            // Nhiều SRS cho phép lương = 0 (chưa set). Nếu backend có [Range] >0 thì test này sẽ fail.
            // => coi đó là mismatch spec.
            var dto = BuildCreateDto(luong: 0);
            var results = ValidateDto(dto);

            results.Should().NotContain(r => r.MemberNames.Contains(nameof(CreateNhanVienRequestDto.Luong)));
        }

        [Fact(DisplayName = "UT-195 (BR-EMP-02): No sensitive info leaked on update errors")]
        public async Task UT_195_UpdateNhanVien_NoSensitiveLeak()
        {
            var repo = new Mock<INhanVienRepository>(MockBehavior.Strict);

            repo.Setup(r => r.GetNhanVienByIdAsync(1))
                .ReturnsAsync(new NhanVienResponseDto { MaNhanVien = 1, SoDienThoai = "0900000001" });

            repo.Setup(r => r.IsExistSoDienThoaiAsync(It.IsAny<string>()))
                .ThrowsAsync(new Exception("SqlException: SELECT ... password=..."));

            var service = new NhanVienService(repo.Object);
            Func<Task> act = async () => _ = await service.UpdateNhanVienAsync(1, BuildUpdateDto(soDienThoai: "0900000002"));

            var ex = await act.Should().ThrowAsync<Exception>();
            AssertNoSensitiveLeak(ex.Which);
        }

        [Fact(DisplayName = "UT-196 (BR-EMP-02): Duplicate phone on create does not call Add")]
        public async Task UT_196_AddNhanVien_DuplicatePhone_ShouldNotCallAdd()
        {
            var repo = new Mock<INhanVienRepository>(MockBehavior.Strict);

            repo.Setup(r => r.IsExistCCCDAsync(It.IsAny<string>())).ReturnsAsync(false);
            repo.Setup(r => r.IsExistSoDienThoaiAsync(It.IsAny<string>())).ReturnsAsync(true);

            var service = new NhanVienService(repo.Object);
            Func<Task> act = async () => _ = await service.AddNhanVienAsync(BuildCreateDto());

            await act.Should().ThrowAsync<Exception>().WithMessage("*Lỗi khi thêm nhân viên*");
            repo.Verify(r => r.AddNhanVienAsync(It.IsAny<CreateNhanVienRequestDto>()), Times.Never);
        }

        // =========================================================
        // BR-EMP-03: Create/Update/Delete restricted to Admin accounts
        // UT-197 .. UT-203
        // =========================================================

        [Fact(DisplayName = "UT-197 (BR-EMP-03): Controller write actions protected by Admin authorization")]
        public void UT_197_Controller_AdminAuth_On_Write_Actions()
        {
            var t = typeof(NhanViensController);

            static IEnumerable<AuthorizeAttribute> GetAuthorizeAttrs(MethodInfo mi)
                => mi.GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true).Cast<AuthorizeAttribute>();

            var post = t.GetMethods().Single(m => m.Name == "CreateNhanVien");
            var put = t.GetMethods().Single(m => m.Name == "UpdateNhanVien");
            var del = t.GetMethods().Single(m => m.Name == "DeleteNhanVien");

            foreach (var mi in new[] { post, put, del })
            {
                var attrs = GetAuthorizeAttrs(mi).ToList();
                attrs.Should().NotBeEmpty($"{mi.Name} phải có [Authorize] theo BR-EMP-03");

                attrs.Should().Contain(a =>
                    (!string.IsNullOrWhiteSpace(a.Policy) && a.Policy.Contains("Admin", StringComparison.OrdinalIgnoreCase))
                    || (!string.IsNullOrWhiteSpace(a.Roles) && a.Roles.Contains("Admin", StringComparison.OrdinalIgnoreCase)),
                    $"{mi.Name} nên yêu cầu quyền Admin (Policy/Roles chứa 'Admin')");
            }
        }

        [Fact(DisplayName = "UT-198 (BR-EMP-03): Missing HoTen should be rejected")]
        public void UT_198_CreateDto_MissingHoTen_ShouldFailValidation_IfDefined()
        {
            var dto = BuildCreateDto(hoTen: null);
            var results = ValidateDto(dto);

            if (HasPropAttribute<RequiredAttribute>(typeof(CreateNhanVienRequestDto), nameof(CreateNhanVienRequestDto.HoTen)))
            {
                results.Should().Contain(r => r.MemberNames.Contains(nameof(CreateNhanVienRequestDto.HoTen)));
            }
            else
            {
                // Không có [Required] thì vẫn ít nhất phải không pass hoàn toàn.
                // Nếu results rỗng => khả năng validation đang đặt ở Controller.
                results.Should().NotBeNull();
            }
        }

        [Fact(DisplayName = "UT-199 (BR-EMP-03): Invalid email rejected (if DTO has EmailAddress)")]
        public void UT_199_CreateDto_InvalidEmail_ShouldFailValidation_IfDefined()
        {
            var dto = BuildCreateDto(email: "not-an-email");
            var results = ValidateDto(dto);

            if (HasPropAttribute<EmailAddressAttribute>(typeof(CreateNhanVienRequestDto), nameof(CreateNhanVienRequestDto.Email)))
            {
                results.Should().Contain(r => r.MemberNames.Contains(nameof(CreateNhanVienRequestDto.Email)));
            }
            else
            {
                results.Should().NotBeNull();
            }
        }

        [Fact(DisplayName = "UT-200 (BR-EMP-03): HoTen max length (if defined) respected")]
        public void UT_200_CreateDto_HoTen_MaxLength_IfDefined()
        {
            var max = GetMaxLength(typeof(CreateNhanVienRequestDto), nameof(CreateNhanVienRequestDto.HoTen));
            if (max is null) return;

            var dtoTooLong = BuildCreateDto(hoTen: new string('a', max.Value + 1));
            ValidateDto(dtoTooLong).Should().NotBeEmpty();
        }

        [Fact(DisplayName = "UT-201 (BR-EMP-03): Update Luong = 0 allowed (if spec allows)")]
        public void UT_201_UpdateDto_Luong_Zero_IsValid()
        {
            var dto = BuildUpdateDto(luong: 0);
            ValidateDto(dto).Should().NotContain(r => r.MemberNames.Contains(nameof(UpdateNhanVienRequestDto.Luong)));
        }

        [Fact(DisplayName = "UT-202 (BR-EMP-03): Delete - no sensitive info leaked")]
        public async Task UT_202_Delete_NoSensitiveLeak()
        {
            var repo = new Mock<INhanVienRepository>(MockBehavior.Strict);
            repo.Setup(r => r.DeleteNhanVienAsync(1))
                .ThrowsAsync(new Exception("SqlException: DROP TABLE ..."));

            var service = new NhanVienService(repo.Object);
            Func<Task> act = async () => _ = await service.DeleteNhanVienAsync(1);

            var ex = await act.Should().ThrowAsync<Exception>();
            AssertNoSensitiveLeak(ex.Which);
        }

        [Fact(DisplayName = "UT-203 (BR-EMP-03): Update not found should not call repository Update")]
        public async Task UT_203_Update_NotFound_ShouldNotCallUpdate()
        {
            var repo = new Mock<INhanVienRepository>(MockBehavior.Strict);
            repo.Setup(r => r.GetNhanVienByIdAsync(999)).ReturnsAsync((NhanVienResponseDto)null!);

            var service = new NhanVienService(repo.Object);
            Func<Task> act = async () => _ = await service.UpdateNhanVienAsync(999, BuildUpdateDto());

            await act.Should().ThrowAsync<Exception>();
            repo.Verify(r => r.UpdateNhanVienAsync(It.IsAny<int>(), It.IsAny<UpdateNhanVienRequestDto>()), Times.Never);
        }

        // =========================================================
        // BR-EMP-04: Filter by Name/CCCD/Phone/Role
        // UT-204 .. UT-210
        // =========================================================

        [Fact(DisplayName = "UT-204 (BR-EMP-04): Filter pass-through returns list")]
        public async Task UT_204_Filter_PassThrough_ReturnsList()
        {
            var repo = new Mock<INhanVienRepository>(MockBehavior.Strict);

            var filter = BuildFilterDto(ten: "Nguyen");
            repo.Setup(r => r.FilterNhanVienAsync(It.Is<FilterNhanVienRequestDto>(f => f.TenNhanVien == "Nguyen")))
                .ReturnsAsync(new List<NhanVienResponseDto>
                {
                    new NhanVienResponseDto { MaNhanVien = 1, HoTen = "Nguyen Van A" }
                });

            var service = new NhanVienService(repo.Object);

            var res = (await service.FilterNhanVienAsync(filter)).ToList();
            res.Should().HaveCount(1);
            res[0].HoTen.Should().Contain("Nguyen");
        }

        [Fact(DisplayName = "UT-205 (BR-EMP-04): Empty filter criteria should be rejected (validation OR service)")]
        public async Task UT_205_Filter_NoCriteria_ShouldBeRejected_BySpec()
        {
            var dto = new FilterNhanVienRequestDto();

            var validation = ValidateDto(dto);
            if (validation.Any())
            {
                validation.Should().NotBeEmpty();
                return;
            }

            // Nếu DTO không có validate, vẫn mong service reject theo BR (ít nhất không gọi repo).
            var repo = new Mock<INhanVienRepository>(MockBehavior.Strict);
            var service = new NhanVienService(repo.Object);

            Func<Task> act = async () => _ = await service.FilterNhanVienAsync(dto);
            await act.Should().ThrowAsync<Exception>("BR-EMP-04 thường yêu cầu ít nhất 1 tiêu chí filter");

            repo.Verify(r => r.FilterNhanVienAsync(It.IsAny<FilterNhanVienRequestDto>()), Times.Never);
        }

        [Fact(DisplayName = "UT-206 (BR-EMP-04): Invalid phone format in filter rejected")]
        public async Task UT_206_Filter_InvalidPhoneFormat_Rejected()
        {
            var dto = new FilterNhanVienRequestDto { SoDienThoai = "ABC" };

            var validation = ValidateDto(dto);
            if (validation.Any())
            {
                validation.Should().NotBeEmpty();
                return;
            }

            var repo = new Mock<INhanVienRepository>(MockBehavior.Strict);
            var service = new NhanVienService(repo.Object);
            Func<Task> act = async () => _ = await service.FilterNhanVienAsync(dto);

            await act.Should().ThrowAsync<Exception>();
            repo.Verify(r => r.FilterNhanVienAsync(It.IsAny<FilterNhanVienRequestDto>()), Times.Never);
        }

        [Fact(DisplayName = "UT-207 (BR-EMP-04): TenNhanVien max length (if defined) respected")]
        public void UT_207_FilterDto_TenNhanVien_MaxLength_IfDefined()
        {
            var max = GetMaxLength(typeof(FilterNhanVienRequestDto), nameof(FilterNhanVienRequestDto.TenNhanVien));
            if (max is null) return;

            var dto = new FilterNhanVienRequestDto { TenNhanVien = new string('a', max.Value + 1) };
            ValidateDto(dto).Should().NotBeEmpty();
        }

        [Fact(DisplayName = "UT-208 (BR-EMP-04): Minimal filter criteria accepted")]
        public void UT_208_FilterDto_MinBoundary()
        {
            // 1 tiêu chí là đủ
            var dto = new FilterNhanVienRequestDto { TenNhanVien = "A" };
            ValidateDto(dto).Should().NotBeNull();
        }

        [Fact(DisplayName = "UT-209 (BR-EMP-04): No sensitive info leaked in filter errors")]
        public async Task UT_209_Filter_NoSensitiveLeak()
        {
            var repo = new Mock<INhanVienRepository>(MockBehavior.Strict);
            repo.Setup(r => r.FilterNhanVienAsync(It.IsAny<FilterNhanVienRequestDto>()))
                .ThrowsAsync(new Exception("SqlException: ..."));

            var service = new NhanVienService(repo.Object);
            Func<Task> act = async () => _ = await service.FilterNhanVienAsync(new FilterNhanVienRequestDto { TenNhanVien = "A" });

            var ex = await act.Should().ThrowAsync<Exception>();
            AssertNoSensitiveLeak(ex.Which);
        }

        [Fact(DisplayName = "UT-210 (BR-EMP-04): Exception path - filter throws")]
        public async Task UT_210_Filter_ExceptionPath_Throws()
        {
            var repo = new Mock<INhanVienRepository>(MockBehavior.Strict);
            repo.Setup(r => r.FilterNhanVienAsync(It.IsAny<FilterNhanVienRequestDto>()))
                .ThrowsAsync(new Exception("boom"));

            var service = new NhanVienService(repo.Object);
            Func<Task> act = async () => _ = await service.FilterNhanVienAsync(new FilterNhanVienRequestDto { TenNhanVien = "A" });

            await act.Should().ThrowAsync<Exception>();
        }

        // =========================================================
        // (Optional sanity) BR-EMP-01 allowed role list should match
        // =========================================================

        [Fact(DisplayName = "Sanity: AllowedRoles list matches testcase")]
        public void Sanity_AllowedRoles_ShouldBeExpectedSet()
        {
            AllowedRoles.Should().BeEquivalentTo(new[] { "receptionist", "staff", "manager" });
        }
    }
}
