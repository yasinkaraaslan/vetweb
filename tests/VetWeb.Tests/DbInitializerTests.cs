using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VetWeb.Data;
using VetWeb.Models;

namespace VetWeb.Tests;

public class DbInitializerTests
{
    [Fact]
    public async Task SeedAsync_CreatesRolesAdminAndSampleData_Idempotently()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(connection));
        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.Password.RequiredLength = 3;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>();

        await using var provider = services.BuildServiceProvider();

        await DbInitializer.SeedAsync(provider);
        await DbInitializer.SeedAsync(provider); // Verify idempotency

        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var role in RoleNames.All)
        {
            Assert.True(await roleManager.RoleExistsAsync(role));
        }

        var admin = await userManager.FindByEmailAsync(DbInitializer.AdminEmail);
        Assert.NotNull(admin);
        Assert.True(await userManager.IsInRoleAsync(admin, RoleNames.Admin));
        Assert.True(await userManager.CheckPasswordAsync(admin, DbInitializer.AdminPassword));

        Assert.Equal(1, await context.Clinics.CountAsync());
        Assert.Equal(4, await context.ServiceItems.CountAsync());
        Assert.Equal(1, await context.Pets.CountAsync());
    }
}
