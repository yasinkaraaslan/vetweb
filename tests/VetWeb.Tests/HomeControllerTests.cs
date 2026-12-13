using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VetWeb.Controllers;
using VetWeb.Data;
using VetWeb.Models;
using VetWeb.Services;

namespace VetWeb.Tests;

public class HomeControllerTests
{
    private static async Task<(SqliteConnection Connection, ServiceProvider Provider)> CreateServicesAsync()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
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

        services.AddScoped<IServiceCatalogService, ServiceCatalogService>();
        services.AddScoped<IVeterinarianService, VetService>();

        var provider = services.BuildServiceProvider();
        await DbInitializer.SeedAsync(provider);
        return (connection, provider);
    }

    [Fact]
    public async Task Index_ReturnsViewResult_WithSeededCatalog()
    {
        var (connection, provider) = await CreateServicesAsync();
        await using var _ = connection;
        await using var __ = provider;

        using var scope = provider.CreateScope();
        var controller = new HomeController(
            scope.ServiceProvider.GetRequiredService<IServiceCatalogService>(),
            scope.ServiceProvider.GetRequiredService<IVeterinarianService>());

        var result = await controller.Index();

        Assert.IsType<ViewResult>(result);
    }

    [Fact]
    public async Task Privacy_ReturnsViewResult()
    {
        var (connection, provider) = await CreateServicesAsync();
        await using var _ = connection;
        await using var __ = provider;

        using var scope = provider.CreateScope();
        var controller = new HomeController(
            scope.ServiceProvider.GetRequiredService<IServiceCatalogService>(),
            scope.ServiceProvider.GetRequiredService<IVeterinarianService>());

        var result = controller.Privacy();

        Assert.IsType<ViewResult>(result);
    }
}
