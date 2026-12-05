using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VetWeb.Controllers;
using VetWeb.Data;
using VetWeb.DTOs;
using VetWeb.Models;
using VetWeb.Services;

namespace VetWeb.Tests;

public class AppointmentsControllerTests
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
        services.AddScoped<IPetService, PetService>();
        services.AddScoped<IVaccinationService, VaccinationService>();
        services.AddScoped<IExaminationNoteService, ExaminationNoteService>();
        services.AddScoped<IAppointmentService, AppointmentService>();

        var provider = services.BuildServiceProvider();
        await DbInitializer.SeedAsync(provider);
        return (connection, provider);
    }

    private static AppointmentsController CreateController(IServiceProvider sp, string userId, string role)
    {
        var controller = new AppointmentsController(
            sp.GetRequiredService<IAppointmentService>(),
            sp.GetRequiredService<IPetService>(),
            sp.GetRequiredService<IServiceCatalogService>(),
            sp.GetRequiredService<IVeterinarianService>(),
            sp.GetRequiredService<IExaminationNoteService>());

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId),
            new Claim(ClaimTypes.Role, role)
        };
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test")) }
        };

        return controller;
    }

    [Fact]
    public async Task AvailableSlots_ReturnsJson_AndDetailsForbidsOtherMembers()
    {
        var (connection, provider) = await CreateServicesAsync();
        await using var _ = connection;
        await using var __ = provider;

        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var appointmentService = scope.ServiceProvider.GetRequiredService<IAppointmentService>();

        var pet = await context.Pets.FirstAsync();
        var vet = await context.Veterinarians.FirstAsync();
        var service = await context.ServiceItems.FirstAsync();

        var nextMonday = DateOnly.FromDateTime(DateTime.Today.AddDays(1));
        while (nextMonday.DayOfWeek != DayOfWeek.Monday)
        {
            nextMonday = nextMonday.AddDays(1);
        }

        var created = await appointmentService.CreateAsync(pet.OwnerId, isAdmin: false, new AppointmentCreateDto
        {
            PetId = pet.Id,
            ServiceItemId = service.Id,
            VeterinarianId = vet.Id,
            StartTime = nextMonday.ToDateTime(new TimeOnly(10, 0))
        });
        Assert.True(created.Success);

        var ownerController = CreateController(scope.ServiceProvider, pet.OwnerId, RoleNames.Uye);
        var slotsResult = await ownerController.AvailableSlots(service.Id, nextMonday);
        Assert.IsType<JsonResult>(slotsResult);

        var ownerDetails = await ownerController.Details(created.Id!.Value);
        Assert.IsType<ViewResult>(ownerDetails);

        var intruderController = CreateController(scope.ServiceProvider, "other-member-id", RoleNames.Uye);
        var intruderDetails = await intruderController.Details(created.Id.Value);
        Assert.IsType<ForbidResult>(intruderDetails);
    }
}
