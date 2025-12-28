using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using ManagementHotel.Data;

namespace ManagementHotel.IntegrationTests.TestInfra;

public class ApiFactory : WebApplicationFactory<Program>
{
    private SqliteConnection? _conn;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // Replace DbContext -> SQLite InMemory
            services.RemoveAll(typeof(DbContextOptions<ManagementHotelContext>));

            _conn = new SqliteConnection("DataSource=:memory:");
            _conn.Open();

            services.AddDbContext<ManagementHotelContext>(opt => opt.UseSqlite(_conn));

            // Fake auth + simplify policies
            services.AddAuthentication(o =>
            {
                o.DefaultAuthenticateScheme = TestAuthHandler.TestScheme;
                o.DefaultChallengeScheme = TestAuthHandler.TestScheme;
            }).AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.TestScheme, _ => { });

            services.AddAuthorization(o =>
            {
                // Override policies used in controller
                o.AddPolicy("ActiveUser", p => p.RequireAuthenticatedUser());
                o.AddPolicy("AdminActive", p => p.RequireAuthenticatedUser());
            });

            var sp = services.BuildServiceProvider();
            using var scope = sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ManagementHotelContext>();
            db.Database.EnsureCreated();
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) _conn?.Dispose();
    }
}
