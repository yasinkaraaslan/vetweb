using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VetWeb.Controllers.Api;
using VetWeb.Data;
using VetWeb.DTOs;
using VetWeb.Models;
using VetWeb.Services;

namespace VetWeb.Tests;

public class ReportAndApiTests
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

        services.AddScoped<IVeterinarianService, VetService>();
        services.AddScoped<IVaccinationService, VaccinationService>();
        services.AddScoped<IAppointmentService, AppointmentService>();
        services.AddScoped<IReportService, ReportService>();

        var provider = services.BuildServiceProvider();
        await DbInitializer.SeedAsync(provider);
        return (connection, provider);
    }

    private static ControllerContext BuildContext(string userId, string role)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId),
            new Claim(ClaimTypes.Role, role)
        };
        return new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test")) }
        };
    }

    [Fact]
    public async Task VetsAndPetsApi_ReturnExpectedDtosAndStatusCodes()
    {
        var (connection, provider) = await CreateServicesAsync();
        await using var _ = connection;
        await using var __ = provider;

        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var vetsApi = new VetsApiController(
            scope.ServiceProvider.GetRequiredService<IVeterinarianService>(),
            scope.ServiceProvider.GetRequiredService<IAppointmentService>());

        var allVets = await vetsApi.GetAll(null, null);
        var okVets = Assert.IsType<OkObjectResult>(allVets.Result);
        var list = Assert.IsType<List<VeterinarianDto>>(okVets.Value);
        Assert.Single(list);

        var missingVet = await vetsApi.GetById(9999);
        Assert.IsType<NotFoundObjectResult>(missingVet.Result);

        var badSlots = await vetsApi.GetAvailable(0, DateOnly.FromDateTime(DateTime.Today.AddDays(1)));
        Assert.IsType<BadRequestObjectResult>(badSlots.Result);

        var pet = await context.Pets.FirstAsync();
        var petsApi = new PetsApiController(scope.ServiceProvider.GetRequiredService<IVaccinationService>())
        {
            ControllerContext = BuildContext(pet.OwnerId, RoleNames.Uye)
        };

        var ownerVacResult = await petsApi.GetVaccinations(pet.Id, onlyUpcoming: true);
        var okVac = Assert.IsType<OkObjectResult>(ownerVacResult.Result);
        var vacs = Assert.IsType<List<VaccinationDto>>(okVac.Value);
        Assert.Single(vacs);

        petsApi.ControllerContext = BuildContext("other-user-id", RoleNames.Uye);
        var intruderVacResult = await petsApi.GetVaccinations(pet.Id);
        Assert.IsType<ForbidResult>(intruderVacResult.Result);
    }

    [Fact]
    public async Task AppointmentsAndReportsApi_Create201_Conflict400_AndRevenueReportWorks()
    {
        var (connection, provider) = await CreateServicesAsync();
        await using var _ = connection;
        await using var __ = provider;

        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var appointmentService = scope.ServiceProvider.GetRequiredService<IAppointmentService>();
        var reportService = scope.ServiceProvider.GetRequiredService<IReportService>();

        var pet = await context.Pets.FirstAsync();
        var vet = await context.Veterinarians.FirstAsync();
        var service = await context.ServiceItems.FirstAsync(s => s.Name == "Genel Muayene");

        var nextWednesday = DateOnly.FromDateTime(DateTime.Today.AddDays(1));
        while (nextWednesday.DayOfWeek != DayOfWeek.Wednesday)
        {
            nextWednesday = nextWednesday.AddDays(1);
        }

        var appointmentsApi = new AppointmentsApiController(appointmentService)
        {
            ControllerContext = BuildContext(pet.OwnerId, RoleNames.Uye)
        };

        var dto = new AppointmentCreateDto
        {
            PetId = pet.Id,
            ServiceItemId = service.Id,
            VeterinarianId = vet.Id,
            StartTime = nextWednesday.ToDateTime(new TimeOnly(10, 0))
        };

        var created = await appointmentsApi.Create(dto);
        var createdResult = Assert.IsType<CreatedAtActionResult>(created.Result);
        var createdDto = Assert.IsType<AppointmentDto>(createdResult.Value);
        Assert.Equal(AppointmentStatus.Pending, createdDto.Status);

        // Second identical request conflicts -> 400 BadRequest
        var conflict = await appointmentsApi.Create(dto);
        Assert.IsType<BadRequestObjectResult>(conflict.Result);

        // Approve appointment so it counts toward revenue
        await appointmentService.ApproveAsync(createdDto.Id, vet.UserId, isAdmin: false);

        var reportsApi = new ReportsApiController(reportService);

        var invalidRange = await reportsApi.GetRevenueByService(nextWednesday.AddDays(2), nextWednesday);
        Assert.IsType<BadRequestObjectResult>(invalidRange.Result);

        var reportResult = await reportsApi.GetRevenueByService(nextWednesday, nextWednesday);
        var okReport = Assert.IsType<OkObjectResult>(reportResult.Result);
        var report = Assert.IsType<RevenueReportDto>(okReport.Value);
        Assert.Equal(1, report.TotalAppointments);
        Assert.Equal(service.Price, report.TotalRevenue);
        Assert.Single(report.ByService);
    }
}
