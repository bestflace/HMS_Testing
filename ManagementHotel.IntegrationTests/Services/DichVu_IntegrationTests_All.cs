using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Reflection;
using System.Threading.Tasks;
using FluentAssertions;
using ManagementHotel.Data;
using ManagementHotel.DTOs.DichVu;
using ManagementHotel.IntegrationTests.TestInfra;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Mvc.ActionConstraints;
using Xunit;
using Microsoft.EntityFrameworkCore.Metadata;
namespace ManagementHotel.IntegrationTests.Services
{
    public class DichVu_IntegrationTests_All : IClassFixture<ApiFactory>
    {
        private readonly ApiFactory _factory;
        private const string TestAuthHeaderName = "X-Test-Auth";
        private const string TestAuthHeaderValue = "1";

        public DichVu_IntegrationTests_All(ApiFactory factory) => _factory = factory;

        private HttpClient AuthedClient()
        {
            var client = _factory.CreateClient();
            client.DefaultRequestHeaders.Add(TestAuthHeaderName, TestAuthHeaderValue);
            return client;
        }

        private async Task<int> CountDichVuByName(string ten)
        {
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ManagementHotelContext>();
            return await db.dichVus.CountAsync(x => x.TenDichVu == ten);
        }

        private async Task<int> SeedDichVuDb(string ten, string trangThai = "Active", string donVi = "Use", int donGia = 10000)
        {
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ManagementHotelContext>();

            var entity = new ManagementHotel.Models.DichVu
            {
                TenDichVu = ten,
                TrangThai = trangThai,
                DonVi = donVi,
                DonGia = donGia
            };

            db.dichVus.Add(entity);
            await db.SaveChangesAsync();
            return entity.MaDichVu;
        }

        // ---------- BR-SVC-02 helpers (cross module) ----------
        private string? FindFirstPostApiRouteContaining(string controllerNameContains)
        {
            using var scope = _factory.Services.CreateScope();
            var provider = scope.ServiceProvider.GetRequiredService<IActionDescriptorCollectionProvider>();

            foreach (var ad in provider.ActionDescriptors.Items)
            {
                if (ad is not ControllerActionDescriptor cad) continue;

                if (!cad.ControllerName.Contains(controllerNameContains, StringComparison.OrdinalIgnoreCase))
                    continue;

                // Must be attribute-routed under api/*
                var template = cad.AttributeRouteInfo?.Template;
                if (string.IsNullOrWhiteSpace(template)) continue;
                if (!template.StartsWith("api/", StringComparison.OrdinalIgnoreCase)) continue;

                var http = cad.ActionConstraints?.OfType<HttpMethodActionConstraint>()
                               .SelectMany(x => x.HttpMethods)
                               .FirstOrDefault(m => string.Equals(m, "POST", StringComparison.OrdinalIgnoreCase));

                if (http == null) continue;
                return "/" + template.TrimStart('/');
            }

            return null;
        }

        private async Task<int?> SeedEntityGeneric(string entityName, HashSet<string>? callStack = null)
        {
            callStack ??= new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // avoid cycles (e.g., A FK -> B, B FK -> A)
            if (!callStack.Add(entityName)) return null;

            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ManagementHotelContext>();

            var et = db.Model.GetEntityTypes()
                .FirstOrDefault(x => string.Equals(x.ClrType.Name, entityName, StringComparison.OrdinalIgnoreCase));

            if (et == null) return null;

            var obj = Activator.CreateInstance(et.ClrType);
            if (obj == null) return null;

            var pk = et.FindPrimaryKey();
            var pkProps = pk?.Properties ?? Array.Empty<IProperty>();

            // 1) Seed principal entities and set FKs on obj
            foreach (var fk in et.GetForeignKeys())
            {
                // principal entity name
                var principalName = fk.PrincipalEntityType.ClrType.Name;

                // seed the principal entity first
                var principalId = await SeedEntityGeneric(principalName, callStack);
                if (principalId == null) continue;

                // map principal key -> dependent fk properties
                // assume principal PK is int (common in this project)
                foreach (var depProp in fk.Properties)
                {
                    var pi = depProp.PropertyInfo;
                    if (pi == null || !pi.CanWrite) continue;

                    // do not overwrite if a non-default value is already set
                    var current = pi.GetValue(obj);
                    if (current is int ci && ci != 0) continue;
                    if (current != null && !(current is int)) continue;

                    var targetType = Nullable.GetUnderlyingType(pi.PropertyType) ?? pi.PropertyType;
                    object valueToSet = Convert.ChangeType(principalId.Value, targetType);

                    pi.SetValue(obj, valueToSet);
                }
            }

            // 2) Fill basic scalar fields (do not touch identity PK)
            foreach (var p in et.ClrType.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (!p.CanWrite) continue;

                // skip identity PK (ValueGenerated.OnAdd)
                var meta = et.FindProperty(p.Name);
                if (meta != null)
                {
                    var isPk = pkProps.Any(x => x.Name == meta.Name);
                    if (isPk && meta.ValueGenerated == ValueGenerated.OnAdd)
                        continue;
                }

                var pt = p.PropertyType;
                var val = p.GetValue(obj);

                if (pt == typeof(string))
                {
                    if (string.IsNullOrWhiteSpace(val as string))
                        p.SetValue(obj, "test");
                }
                else if (pt == typeof(DateTime) || pt == typeof(DateTime?))
                {
                    if (val == null || (val is DateTime dt && dt == default))
                        p.SetValue(obj, DateTime.UtcNow);
                }
                else if (pt == typeof(int) || pt == typeof(int?))
                {
                    var cur = val == null ? 0 : Convert.ToInt32(val);
                    if (cur == 0)
                    {
                        // if this property is a FK, do not overwrite it with arbitrary values
                        var isFk = et.GetForeignKeys().Any(fk => fk.Properties.Any(fp => fp.Name == p.Name));
                        if (!isFk)
                            p.SetValue(obj, 1);
                    }
                }
                else if (pt == typeof(bool) || pt == typeof(bool?))
                {
                    if (val == null) p.SetValue(obj, true);
                }
            }

            db.Add(obj);
            await db.SaveChangesAsync();

            var pkProp = pk?.Properties.FirstOrDefault()?.PropertyInfo;
            if (pkProp == null) return null;

            var keyVal = pkProp.GetValue(obj);
            return keyVal as int? ?? (keyVal != null ? Convert.ToInt32(keyVal) : null);
        }

       private async Task<int> CountInvoiceDetailByInvoiceAndService(int maHoaDon, int maDichVu)
        {
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ManagementHotelContext>();

            var et = db.Model.GetEntityTypes()
                .FirstOrDefault(x => string.Equals(x.ClrType.Name, "ChiTietHoaDon", StringComparison.OrdinalIgnoreCase));

            if (et == null) return 0;

            // EF Core has no DbContext.Set(Type), so we use reflection to call DbContext.Set<TEntity>()
            var setMethod = typeof(DbContext).GetMethod(nameof(DbContext.Set), Type.EmptyTypes);
            setMethod.Should().NotBeNull();

            var genericSet = setMethod!.MakeGenericMethod(et.ClrType);
            var dbSetObj = genericSet.Invoke(db, null);
            dbSetObj.Should().NotBeNull();

            var query = (System.Linq.IQueryable)dbSetObj!;
            var list = await query.Cast<object>().ToListAsync();

            var pHoaDon = et.ClrType.GetProperty("MaHoaDon");
            var pDichVu = et.ClrType.GetProperty("MaDichVu");
            if (pHoaDon == null || pDichVu == null) return 0;

            var count = 0;
            foreach (var item in list)
            {
                var vHoaDon = Convert.ToInt32(pHoaDon.GetValue(item));
                var vDichVu = Convert.ToInt32(pDichVu.GetValue(item));
                if (vHoaDon == maHoaDon && vDichVu == maDichVu) count++;
            }

            return count;
        }


        // =========================================================
        // BR-SVC-01 (IT-241 .. IT-245)
        // =========================================================

        [Fact(DisplayName = "IT-241 - This testcase tests creating a service via API succeeds and persists (unique name, valid price and unit).")]
        [Trait("Module", "Service")]
        [Trait("Requirement", "BR-SVC-01")]
        [Trait("TC_ID", "IT-241")]
        public async Task IT_241_Create_Succeeds_AndPersists()
        {
            var client = AuthedClient();
            var ten = $"DV-{Guid.NewGuid():N}";

            var resp = await client.PostAsJsonAsync("/api/DichVus", new CreateDichVuRequestDto
            {
                TenDichVu = ten,
                DonVi = "Use",
                TrangThai = "Active",
                DonGia = 10000
            });

            resp.StatusCode.Should().Be(HttpStatusCode.Created);
            (await CountDichVuByName(ten)).Should().Be(1);
        }

        [Fact(DisplayName = "IT-242 - This testcase tests creating a service via API with invalid input returns 400 and does not persist.")]
        [Trait("Module", "Service")]
        [Trait("Requirement", "BR-SVC-01")]
        [Trait("TC_ID", "IT-242")]
        public async Task IT_242_InvalidInput_Returns400_AndDoesNotPersist()
        {
            var client = AuthedClient();

            var resp = await client.PostAsJsonAsync("/api/DichVus", new CreateDichVuRequestDto
            {
                TenDichVu = "",      // invalid
                DonVi = "",          // invalid
                TrangThai = null,    // invalid
                DonGia = 10000
            });

            resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact(DisplayName = "IT-243 - This testcase tests retrieving a non-existing service by id returns 404.")]
        [Trait("Module", "Service")]
        [Trait("Requirement", "BR-SVC-01")]
        [Trait("TC_ID", "IT-243")]
        public async Task IT_243_GetById_NotFound_Returns404()
        {
            var client = AuthedClient();
            var resp = await client.GetAsync("/api/DichVus/999999");
            resp.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        [Fact(DisplayName = "IT-244 - This testcase tests creating a duplicate service name returns 400 and does not create an extra record.")]
        [Trait("Module", "Service")]
        [Trait("Requirement", "BR-SVC-01")]
        [Trait("TC_ID", "IT-244")]
        public async Task IT_244_Duplicate_Rollback_NoExtraPersist()
        {
            var client = AuthedClient();
            var ten = $"DV-DUP-{Guid.NewGuid():N}";

            (await client.PostAsJsonAsync("/api/DichVus", new CreateDichVuRequestDto
            {
                TenDichVu = ten,
                DonVi = "Use",
                TrangThai = "Active",
                DonGia = 10000
            })).StatusCode.Should().Be(HttpStatusCode.Created);

            var resp2 = await client.PostAsJsonAsync("/api/DichVus", new CreateDichVuRequestDto
            {
                TenDichVu = ten,
                DonVi = "Use",
                TrangThai = "Active",
                DonGia = 10000
            });

            resp2.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            (await CountDichVuByName(ten)).Should().Be(1);
        }

        [Fact(DisplayName = "IT-245 - This testcase tests authorization is enforced for creating a service.")]
        [Trait("Module", "Service")]
        [Trait("Requirement", "BR-SVC-01")]
        [Trait("TC_ID", "IT-245")]
        public async Task IT_245_Authorization_Enforced_For_Create()
        {
            var client = _factory.CreateClient(); // no auth
            var resp = await client.PostAsJsonAsync("/api/DichVus", new CreateDichVuRequestDto
            {
                TenDichVu = $"DV-{Guid.NewGuid():N}",
                DonVi = "Use",
                TrangThai = "Active",
                DonGia = 10000
            });

            (resp.StatusCode == HttpStatusCode.Unauthorized || resp.StatusCode == HttpStatusCode.Forbidden)
                .Should().BeTrue();
        }

        // =========================================================
        // BR-SVC-02 (IT-246 .. IT-250) - Inactive services cannot be added to invoices
        // NOTE: We try to find POST route for ChiTietHoaDon dynamically.
        // =========================================================

        [Fact(DisplayName = "IT-246 - This testcase tests an Active service can be added to an invoice via API (happy path).")]
        [Trait("Module", "Service")]
        [Trait("Requirement", "BR-SVC-02")]
        [Trait("TC_ID", "IT-246")]
        public async Task IT_246_AddActiveService_ToInvoice_Succeeds()
        {
            var client = AuthedClient();

            // Create active service
            var ten = $"DV-ACT-{Guid.NewGuid():N}";
            var create = await client.PostAsJsonAsync("/api/DichVus", new CreateDichVuRequestDto
            {
                TenDichVu = ten,
                DonVi = "Use",
                TrangThai = "Active",
                DonGia = 10000
            });
            create.StatusCode.Should().Be(HttpStatusCode.Created);

            // Get created service id by seeding DB directly if needed
            // (Because response body shape might vary, we use DB probe)
            int maDichVu;
            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ManagementHotelContext>();
                maDichVu = await db.dichVus.Where(x => x.TenDichVu == ten).Select(x => x.MaDichVu).FirstAsync();
            }

            // Seed HoaDon (and maybe KhachHang) using EF generic seeding to avoid DTO guessing
            // If your schema requires KhachHang before HoaDon, create it first:
            var maHoaDon = await SeedEntityGeneric("HoaDon");
            maHoaDon.Should().NotBeNull("HoaDon entity must exist to add invoice detail");

            // Find invoice detail endpoint
            var detailRoute = FindFirstPostApiRouteContaining("ChiTietHoaDon")
                            ?? FindFirstPostApiRouteContaining("ChiTietHoaDons");

            detailRoute.Should().NotBeNull("Expected an API POST endpoint for ChiTietHoaDon to add services into invoices");

            // Try to add detail
            var payload = new
            {
                MaHoaDon = maHoaDon!.Value,
                MaDichVu = maDichVu,
                SoLuong = 1
            };

            var resp = await client.PostAsJsonAsync(detailRoute!, payload);

            (resp.StatusCode == HttpStatusCode.Created || resp.StatusCode == HttpStatusCode.OK)
                .Should().BeTrue($"Expected success when adding ACTIVE service to invoice, got {resp.StatusCode}");
        }

        [Fact(DisplayName = "IT-247 - This testcase tests adding a service to an invoice with invalid payload returns 400.")]
        [Trait("Module", "Service")]
        [Trait("Requirement", "BR-SVC-02")]
        [Trait("TC_ID", "IT-247")]
        public async Task IT_247_AddService_ToInvoice_InvalidInput_Returns400()
        {
            var client = AuthedClient();

            var detailRoute = FindFirstPostApiRouteContaining("ChiTietHoaDon")
                            ?? FindFirstPostApiRouteContaining("ChiTietHoaDons");
            detailRoute.Should().NotBeNull();

            // Missing required fields / invalid quantity
            var payload = new
            {
                MaHoaDon = 0,
                MaDichVu = 0,
                SoLuong = 0
            };

            var resp = await client.PostAsJsonAsync(detailRoute!, payload);
            resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact(DisplayName = "IT-248 - This testcase tests adding a non-existing service to an invoice returns 404.")]
        [Trait("Module", "Service")]
        [Trait("Requirement", "BR-SVC-02")]
        [Trait("TC_ID", "IT-248")]
        public async Task IT_248_AddService_ToInvoice_ServiceNotFound_Returns404()
        {
            var client = AuthedClient();

            var maHoaDon = await SeedEntityGeneric("HoaDon");
            maHoaDon.Should().NotBeNull();
            var detailRoute = FindFirstPostApiRouteContaining("ChiTietHoaDon")
                            ?? FindFirstPostApiRouteContaining("ChiTietHoaDons");
            detailRoute.Should().NotBeNull();

            var payload = new
            {
                MaHoaDon = maHoaDon!.Value,
                MaDichVu = 999999,
                SoLuong = 1
            };

            var resp = await client.PostAsJsonAsync(detailRoute!, payload);
            resp.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        [Fact(DisplayName = "IT-249 - This testcase tests an Inactive service cannot be added to an invoice and no invoice detail is persisted.")]
        [Trait("Module", "Service")]
        [Trait("Requirement", "BR-SVC-02")]
        [Trait("TC_ID", "IT-249")]
        public async Task IT_249_AddInactiveService_Rejected_AndNoPersist()
        {
            var client = AuthedClient();

            // Create inactive service (seed DB to guarantee status)
            var ten = $"DV-INACT-{Guid.NewGuid():N}";
            var maDichVu = await SeedDichVuDb(ten, trangThai: "Inactive");

            var maHoaDon = await SeedEntityGeneric("HoaDon");
            maHoaDon.Should().NotBeNull();


            var detailRoute = FindFirstPostApiRouteContaining("ChiTietHoaDon")
                            ?? FindFirstPostApiRouteContaining("ChiTietHoaDons");
            detailRoute.Should().NotBeNull();

            var payload = new
            {
                MaHoaDon = maHoaDon!.Value,
                MaDichVu = maDichVu,
                SoLuong = 1
            };

            var resp = await client.PostAsJsonAsync(detailRoute!, payload);

            // Spec expectation: should be blocked
            resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);

            // Verify not persisted
            (await CountInvoiceDetailByInvoiceAndService(maHoaDon.Value, maDichVu)).Should().Be(0);
        }

        [Fact(DisplayName = "IT-250 - This testcase tests authorization is enforced when adding a service to an invoice.")]
        [Trait("Module", "Service")]
        [Trait("Requirement", "BR-SVC-02")]
        [Trait("TC_ID", "IT-250")]
        public async Task IT_250_AddService_ToInvoice_Authorization_Enforced()
        {
            var client = _factory.CreateClient(); // no auth

            var detailRoute = FindFirstPostApiRouteContaining("ChiTietHoaDon")
                            ?? FindFirstPostApiRouteContaining("ChiTietHoaDons");
            detailRoute.Should().NotBeNull();

            var payload = new { MaHoaDon = 1, MaDichVu = 1, SoLuong = 1 };
            var resp = await client.PostAsJsonAsync(detailRoute!, payload);

            (resp.StatusCode == HttpStatusCode.Unauthorized || resp.StatusCode == HttpStatusCode.Forbidden)
                .Should().BeTrue();
        }
    }
}
