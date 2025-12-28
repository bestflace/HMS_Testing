using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using ManagementHotel.DTOs.BaoCaoDoanhThu;
using ManagementHotel.Services;
using ManagementHotel.Services.IServices;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

namespace ManagementHotel.UnitTests.Reports
{
    /// <summary>
    /// Unit tests for BaoCaoDoanhThu (monthly revenue report).
    /// Mapped from HMS_TestCases_CoverAllSRS_828_Updated.xlsx:
    /// - BR-RPT-01: Monthly revenue report (paid invoices only, grouped by year/month, ordered).
    /// Notes:
    /// - Service layer is thin (delegates to repository).
    /// - Controller wraps the service call in try/catch and returns 500 on exception.
    /// </summary>
    public class BaoCaoDoanhThu_UnitTests_All_Improved
    {
        // -------------------------
        // SERVICE UNIT TESTS
        // -------------------------

        [Fact(DisplayName = "UT-281 (BR-RPT-01): Service happy path returns repo result and calls repo once")]
        public async Task UT_281_Service_GetAllReportByMonthly_ShouldReturnRepoResult_AndCallRepoOnce()
        {
            var expected = new List<BaoCaoDoanhThuResponseDto>
            {
                new() { Nam = 2025, Thang = 1, DoanhThu = 1_000_000 },
                new() { Nam = 2025, Thang = 2, DoanhThu = 2_500_000 },
            };

            var repoMock = new Mock<Repositories.IRepositories.IBaoCaoDoanhThuRepository>(MockBehavior.Strict);
            repoMock.Setup(r => r.GetAllReportByMonthly()).ReturnsAsync(expected);

            var service = new BaoCaoDoanhThuService(repoMock.Object);

            var result = (await service.GetAllReportByMonthly()).ToList();

            result.Should().BeEquivalentTo(expected);
            repoMock.Verify(r => r.GetAllReportByMonthly(), Times.Once);
            repoMock.VerifyNoOtherCalls();
        }

        [Fact(DisplayName = "UT-282 (BR-RPT-01): Service empty repo result returns empty list")]
        public async Task UT_282_Service_GetAllReportByMonthly_WhenRepoReturnsEmpty_ShouldReturnEmpty()
        {
            var repoMock = new Mock<Repositories.IRepositories.IBaoCaoDoanhThuRepository>(MockBehavior.Strict);
            repoMock.Setup(r => r.GetAllReportByMonthly()).ReturnsAsync(new List<BaoCaoDoanhThuResponseDto>());

            var service = new BaoCaoDoanhThuService(repoMock.Object);

            var result = (await service.GetAllReportByMonthly()).ToList();

            result.Should().NotBeNull();
            result.Should().BeEmpty();

            repoMock.Verify(r => r.GetAllReportByMonthly(), Times.Once);
            repoMock.VerifyNoOtherCalls();
        }

        [Fact(DisplayName = "UT-284 (BR-RPT-01): Service boundary - large revenue values are preserved")]
        public async Task UT_284_Service_GetAllReportByMonthly_LargeValues_ShouldBePreserved()
        {
            var expected = new List<BaoCaoDoanhThuResponseDto>
            {
                new() { Nam = 2099, Thang = 12, DoanhThu = int.MaxValue }
            };

            var repoMock = new Mock<Repositories.IRepositories.IBaoCaoDoanhThuRepository>(MockBehavior.Strict);
            repoMock.Setup(r => r.GetAllReportByMonthly()).ReturnsAsync(expected);

            var service = new BaoCaoDoanhThuService(repoMock.Object);

            var result = (await service.GetAllReportByMonthly()).Single();

            result.Nam.Should().Be(2099);
            result.Thang.Should().Be(12);
            result.DoanhThu.Should().Be(int.MaxValue);

            repoMock.Verify(r => r.GetAllReportByMonthly(), Times.Once);
            repoMock.VerifyNoOtherCalls();
        }

        [Fact(DisplayName = "UT-285 (BR-RPT-01): Service boundary - zero revenue is allowed")]
        public async Task UT_285_Service_GetAllReportByMonthly_ZeroRevenue_ShouldBeAllowed()
        {
            var expected = new List<BaoCaoDoanhThuResponseDto>
            {
                new() { Nam = 2025, Thang = 3, DoanhThu = 0 }
            };

            var repoMock = new Mock<Repositories.IRepositories.IBaoCaoDoanhThuRepository>(MockBehavior.Strict);
            repoMock.Setup(r => r.GetAllReportByMonthly()).ReturnsAsync(expected);

            var service = new BaoCaoDoanhThuService(repoMock.Object);

            var result = (await service.GetAllReportByMonthly()).Single();

            result.DoanhThu.Should().Be(0);

            repoMock.Verify(r => r.GetAllReportByMonthly(), Times.Once);
            repoMock.VerifyNoOtherCalls();
        }

        [Fact(DisplayName = "UT-287 (BR-RPT-01): Service - when repo throws, exception is propagated (thin service)")]
        public async Task UT_287_Service_GetAllReportByMonthly_WhenRepoThrows_ShouldPropagateException()
        {
            var repoMock = new Mock<Repositories.IRepositories.IBaoCaoDoanhThuRepository>(MockBehavior.Strict);
            repoMock.Setup(r => r.GetAllReportByMonthly()).ThrowsAsync(new Exception("DB error"));

            var service = new BaoCaoDoanhThuService(repoMock.Object);

            Func<Task> act = async () => _ = (await service.GetAllReportByMonthly()).ToList();

            // Service is thin => should bubble original exception. If your service wraps, change to .Contain("DB error").
            await act.Should().ThrowAsync<Exception>().Where(e => e.Message.Contains("DB error"));

            repoMock.Verify(r => r.GetAllReportByMonthly(), Times.Once);
            repoMock.VerifyNoOtherCalls();
        }

        // -------------------------
        // CONTROLLER UNIT TESTS
        // -------------------------

        [Fact(DisplayName = "UT-283 (BR-RPT-01): Controller returns 200 OK + payload when service succeeds")]
        public async Task UT_283_Controller_GetAllBaoCaoDoanhThus_ShouldReturnOk()
        {
            var expected = new List<BaoCaoDoanhThuResponseDto>
            {
                new() { Nam = 2025, Thang = 1, DoanhThu = 100 }
            };

            var serviceMock = new Mock<IBaoCaoDoanhThuService>(MockBehavior.Strict);
            serviceMock.Setup(s => s.GetAllReportByMonthly()).ReturnsAsync(expected);

            var controller = new ManagementHotel.Controllers.BaoCaoDoanhThusController(serviceMock.Object);

            var action = await controller.GetAllBaoCaoDoanhThus();

            action.Should().BeOfType<OkObjectResult>();
            var ok = (OkObjectResult)action;
            ok.StatusCode.Should().Be(200);
            ok.Value.Should().BeEquivalentTo(expected);

            serviceMock.Verify(s => s.GetAllReportByMonthly(), Times.Once);
            serviceMock.VerifyNoOtherCalls();
        }

        [Fact(DisplayName = "UT-286 (BR-RPT-01): Controller returns 500 + friendly message when service throws")]
        public async Task UT_286_Controller_GetAllBaoCaoDoanhThus_WhenServiceThrows_ShouldReturn500()
        {
            var serviceMock = new Mock<IBaoCaoDoanhThuService>(MockBehavior.Strict);
            serviceMock.Setup(s => s.GetAllReportByMonthly()).ThrowsAsync(new Exception("Simulated failure"));

            var controller = new ManagementHotel.Controllers.BaoCaoDoanhThusController(serviceMock.Object);

            var action = await controller.GetAllBaoCaoDoanhThus();

            action.Should().BeAssignableTo<IActionResult>();

            // Accept either ObjectResult or StatusCodeResult variants.
            action.Should().BeOfType<ObjectResult>();
            var obj = (ObjectResult)action;

            obj.StatusCode.Should().Be(500);

            // Some controllers return string; some return anonymous { message = ... }
            var payload = obj.Value;
            payload.Should().NotBeNull();

            var payloadText = payload switch
            {
                string s => s,
                _ => payload!.ToString() ?? ""
            };

            payloadText.Should().Contain("Lỗi khi lấy báo cáo doanh thu");

            serviceMock.Verify(s => s.GetAllReportByMonthly(), Times.Once);
            serviceMock.VerifyNoOtherCalls();
        }

        // -------------------------
        // PLACEHOLDERS (traceability to Excel)
        // -------------------------

        [Fact(DisplayName = "UT-288 - BR-RPT-02 | HappyPath", Skip = "BR-RPT-02 (range report) chưa có API/Service/DTO trong code hiện tại")]
        public void UT_288_BR_RPT_02_HappyPath() { }

        [Fact(DisplayName = "UT-289 - BR-RPT-02 | RequiredMissing", Skip = "BR-RPT-02 (range report) chưa có API/Service/DTO trong code hiện tại")]
        public void UT_289_BR_RPT_02_RequiredMissing() { }

        [Fact(DisplayName = "UT-290 - BR-RPT-02 | InvalidFormat", Skip = "BR-RPT-02 (range report) chưa có API/Service/DTO trong code hiện tại")]
        public void UT_290_BR_RPT_02_InvalidFormat() { }

        [Fact(DisplayName = "UT-291 - BR-RPT-02 | BoundaryMax", Skip = "BR-RPT-02 (range report) chưa có API/Service/DTO trong code hiện tại")]
        public void UT_291_BR_RPT_02_BoundaryMax() { }

        [Fact(DisplayName = "UT-292 - BR-RPT-02 | BoundaryMinOrZero", Skip = "BR-RPT-02 (range report) chưa có API/Service/DTO trong code hiện tại")]
        public void UT_292_BR_RPT_02_BoundaryMinOrZero() { }

        [Fact(DisplayName = "UT-293 - BR-RPT-02 | NoSensitiveInfoLeaked", Skip = "BR-RPT-02 (range report) chưa có API/Service/DTO trong code hiện tại")]
        public void UT_293_BR_RPT_02_NoSensitiveInfoLeaked() { }

        [Fact(DisplayName = "UT-294 - BR-RPT-02 | ExceptionPath", Skip = "BR-RPT-02 (range report) chưa có API/Service/DTO trong code hiện tại")]
        public void UT_294_BR_RPT_02_ExceptionPath() { }

        [Fact(DisplayName = "UT-295 - BR-RPT-03 | HappyPath", Skip = "BR-RPT-03 (receptionist view/export) chưa có API/Service/DTO trong code hiện tại")]
        public void UT_295_BR_RPT_03_HappyPath() { }

        [Fact(DisplayName = "UT-296 - BR-RPT-03 | RequiredMissing", Skip = "BR-RPT-03 (receptionist view/export) chưa có API/Service/DTO trong code hiện tại")]
        public void UT_296_BR_RPT_03_RequiredMissing() { }

        [Fact(DisplayName = "UT-297 - BR-RPT-03 | InvalidFormat", Skip = "BR-RPT-03 (receptionist view/export) chưa có API/Service/DTO trong code hiện tại")]
        public void UT_297_BR_RPT_03_InvalidFormat() { }

        [Fact(DisplayName = "UT-298 - BR-RPT-03 | BoundaryMax", Skip = "BR-RPT-03 (receptionist view/export) chưa có API/Service/DTO trong code hiện tại")]
        public void UT_298_BR_RPT_03_BoundaryMax() { }

        [Fact(DisplayName = "UT-299 - BR-RPT-03 | BoundaryMinOrZero", Skip = "BR-RPT-03 (receptionist view/export) chưa có API/Service/DTO trong code hiện tại")]
        public void UT_299_BR_RPT_03_BoundaryMinOrZero() { }

        [Fact(DisplayName = "UT-300 - BR-RPT-03 | NoSensitiveInfoLeaked", Skip = "BR-RPT-03 (receptionist view/export) chưa có API/Service/DTO trong code hiện tại")]
        public void UT_300_BR_RPT_03_NoSensitiveInfoLeaked() { }

        [Fact(DisplayName = "UT-301 - BR-RPT-03 | ExceptionPath", Skip = "BR-RPT-03 (receptionist view/export) chưa có API/Service/DTO trong code hiện tại")]
        public void UT_301_BR_RPT_03_ExceptionPath() { }
    }
}
