using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VetWeb.Data;
using VetWeb.DTOs;
using VetWeb.Models;
using VetWeb.Services;

namespace VetWeb.Tests;

public class VaccinationAndExamNoteTests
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

        services.AddScoped<IVaccinationService, VaccinationService>();
        services.AddScoped<IExaminationNoteService, ExaminationNoteService>();

        var provider = services.BuildServiceProvider();
        await DbInitializer.SeedAsync(provider);
        return (connection, provider);
    }

    [Fact]
    public async Task VaccinationService_Crud_DateValidation_AndIdorGuard_Works()
    {
        var (connection, provider) = await CreateServicesAsync();
        await using var _ = connection;
        await using var __ = provider;

        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var service = scope.ServiceProvider.GetRequiredService<IVaccinationService>();

        var pet = await context.Pets.FirstAsync();
        var owner = (await userManager.FindByIdAsync(pet.OwnerId))!;
        var otherUser = new ApplicationUser { UserName = "other@vetweb.local", Email = "other@vetweb.local", FullName = "Başka Üye" };
        await userManager.CreateAsync(otherUser, "uye123");

        // Rejects NextDueDate earlier than AdministeredDate
        var invalid = await service.CreateAsync(new VaccinationFormDto
        {
            PetId = pet.Id,
            VaccineName = "Karma Aşı",
            AdministeredDate = new DateOnly(2026, 6, 10),
            NextDueDate = new DateOnly(2026, 6, 1)
        });
        Assert.False(invalid.Success);

        var created = await service.CreateAsync(new VaccinationFormDto
        {
            PetId = pet.Id,
            VaccineName = "Karma Aşı",
            AdministeredDate = new DateOnly(2026, 6, 10),
            NextDueDate = new DateOnly(2027, 6, 10)
        });
        Assert.True(created.Success);

        // IDOR check: another member cannot read Pamuk's vaccinations
        var otherRead = await service.GetAllAsync(pet.Id, otherUser.Id, canViewAll: false);
        Assert.True(otherRead.Forbidden);
        Assert.Empty(otherRead.Items);

        // Pet name schedule query scoped to owner
        var ownerSchedule = await service.GetScheduleByPetNameAsync("Pamuk", owner.Id, canViewAll: false);
        Assert.Equal(2, ownerSchedule.Count);

        var otherSchedule = await service.GetScheduleByPetNameAsync("Pamuk", otherUser.Id, canViewAll: false);
        Assert.Empty(otherSchedule);
    }

    [Fact]
    public async Task ExaminationNoteService_RequiresCompletedStatus_AndAssignedVet()
    {
        var (connection, provider) = await CreateServicesAsync();
        await using var _ = connection;
        await using var __ = provider;

        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var examService = scope.ServiceProvider.GetRequiredService<IExaminationNoteService>();

        var pet = await context.Pets.FirstAsync();
        var vet = await context.Veterinarians.FirstAsync();
        var serviceItem = await context.ServiceItems.FirstAsync();

        var appointment = new Appointment
        {
            PetId = pet.Id,
            VeterinarianId = vet.Id,
            ServiceItemId = serviceItem.Id,
            ClinicId = vet.ClinicId,
            StartTime = new DateTime(2026, 12, 10, 10, 0, 0),
            EndTime = new DateTime(2026, 12, 10, 10, 30, 0),
            DurationMinutesSnapshot = 30,
            PriceSnapshot = serviceItem.Price,
            Status = AppointmentStatus.Pending
        };
        context.Appointments.Add(appointment);
        await context.SaveChangesAsync();

        var otherVetUser = new ApplicationUser { UserName = "vet2@vetweb.local", Email = "vet2@vetweb.local", FullName = "Dr. Başka" };
        await userManager.CreateAsync(otherVetUser, "vet123");

        // Fails if appointment is not Completed
        var pendingAttempt = await examService.UpsertForAppointmentAsync(
            appointment.Id, vet.UserId, isAdmin: false, new ExaminationNoteFormDto { Diagnosis = "Sağlıklı" });
        Assert.False(pendingAttempt.Success);
        Assert.False(pendingAttempt.Forbidden);

        // Complete the appointment
        appointment.Status = AppointmentStatus.Completed;
        await context.SaveChangesAsync();

        // Fails with Forbidden for another veterinarian
        var wrongVetAttempt = await examService.UpsertForAppointmentAsync(
            appointment.Id, otherVetUser.Id, isAdmin: false, new ExaminationNoteFormDto { Diagnosis = "Sağlıklı" });
        Assert.False(wrongVetAttempt.Success);
        Assert.True(wrongVetAttempt.Forbidden);

        // Succeeds for assigned veterinarian
        var okAttempt = await examService.UpsertForAppointmentAsync(
            appointment.Id, vet.UserId, isAdmin: false, new ExaminationNoteFormDto
            {
                Diagnosis = "Genel durum iyi",
                Treatment = "Vitamin takviyesi"
            });
        Assert.True(okAttempt.Success);

        var (notes, forbidden, notFound) = await examService.GetByPetIdAsync(pet.Id, pet.OwnerId, canViewAll: false);
        Assert.False(forbidden);
        Assert.False(notFound);
        Assert.Single(notes);
        Assert.Equal("Genel durum iyi", notes[0].Diagnosis);
    }
}
