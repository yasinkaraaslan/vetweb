using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VetWeb.Data;
using VetWeb.DTOs;
using VetWeb.Models;
using VetWeb.Services;

namespace VetWeb.Tests;

public class VeterinarianServiceTests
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

        services.AddScoped<IClinicService, ClinicService>();
        services.AddScoped<IServiceCatalogService, ServiceCatalogService>();
        services.AddScoped<ISpecialtyService, SpecialtyService>();
        services.AddScoped<IVeterinarianService, VetService>();

        var provider = services.BuildServiceProvider();
        await DbInitializer.SeedAsync(provider);
        return (connection, provider);
    }

    [Fact]
    public async Task SpecialtyService_Crud_PreventsDuplicateNames()
    {
        var (connection, provider) = await CreateServicesAsync();
        await using var _ = connection;
        await using var __ = provider;

        using var scope = provider.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<ISpecialtyService>();

        var duplicate = await service.CreateAsync(new SpecialtyFormDto { Name = "Cerrahi" });
        Assert.False(duplicate.Success);

        var created = await service.CreateAsync(new SpecialtyFormDto
        {
            Name = "Kardiyoloji",
            Description = "Kalp hastalıkları"
        });
        Assert.True(created.Success);

        var deleted = await service.DeleteAsync(created.Id!.Value);
        Assert.True(deleted.Success);
    }

    [Fact]
    public async Task VeterinarianService_CreateFilterAndAvailabilityOverlap_Works()
    {
        var (connection, provider) = await CreateServicesAsync();
        await using var _ = connection;
        await using var __ = provider;

        using var scope = provider.CreateScope();
        var clinics = scope.ServiceProvider.GetRequiredService<IClinicService>();
        var specialties = scope.ServiceProvider.GetRequiredService<ISpecialtyService>();
        var catalog = scope.ServiceProvider.GetRequiredService<IServiceCatalogService>();
        var vetService = scope.ServiceProvider.GetRequiredService<IVeterinarianService>();

        var clinic = (await clinics.GetAllAsync()).First();
        var surgery = (await specialties.GetAllAsync()).First(s => s.Name == "Cerrahi");
        var exam = (await catalog.GetAllAsync(clinic.Id)).First();

        var created = await vetService.CreateAsync(new VeterinarianCreateDto
        {
            FullName = "Dr. Mehmet Demir",
            Email = "mehmet@vetweb.local",
            Password = "vet123",
            ClinicId = clinic.Id,
            LicenseNumber = "TR-VET-2002",
            SpecialtyIds = [surgery.Id],
            ServiceIds = [exam.Id]
        });
        Assert.True(created.Success);

        var filtered = await vetService.GetAllAsync(specialtyId: surgery.Id);
        Assert.Single(filtered);
        Assert.Equal("Dr. Mehmet Demir", filtered[0].FullName);

        var slot1 = await vetService.AddAvailabilityAsync(created.Id!.Value, new VetAvailabilityFormDto
        {
            DayOfWeek = DayOfWeek.Monday,
            StartTime = new TimeOnly(9, 0),
            EndTime = new TimeOnly(12, 0)
        });
        Assert.True(slot1.Success);

        var overlapping = await vetService.AddAvailabilityAsync(created.Id.Value, new VetAvailabilityFormDto
        {
            DayOfWeek = DayOfWeek.Monday,
            StartTime = new TimeOnly(11, 30),
            EndTime = new TimeOnly(14, 0)
        });
        Assert.False(overlapping.Success);
    }
}
