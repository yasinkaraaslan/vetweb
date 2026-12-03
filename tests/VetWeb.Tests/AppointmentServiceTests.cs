using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VetWeb.Data;
using VetWeb.DTOs;
using VetWeb.Models;
using VetWeb.Services;

namespace VetWeb.Tests;

public class AppointmentServiceTests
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

        services.AddScoped<IAppointmentService, AppointmentService>();

        var provider = services.BuildServiceProvider();
        await DbInitializer.SeedAsync(provider);
        return (connection, provider);
    }

    private static DateOnly NextDayOfWeek(DayOfWeek target)
    {
        var date = DateOnly.FromDateTime(DateTime.Today.AddDays(1));
        while (date.DayOfWeek != target)
        {
            date = date.AddDays(1);
        }

        return date;
    }

    [Fact]
    public async Task GetAvailableSlots_RespectsClosedDays_AndServiceDurationOverlaps()
    {
        var (connection, provider) = await CreateServicesAsync();
        await using var _ = connection;
        await using var __ = provider;

        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var appointmentService = scope.ServiceProvider.GetRequiredService<IAppointmentService>();

        var pet = await context.Pets.FirstAsync();
        var vet = await context.Veterinarians.FirstAsync();
        var dentalService = await context.ServiceItems.FirstAsync(s => s.DurationMinutes == 45); // Diş Temizliği (45 dk)

        // Clinic is closed on Sunday -> 0 slots
        var nextSunday = NextDayOfWeek(DayOfWeek.Sunday);
        var sundaySlots = await appointmentService.GetAvailableSlotsAsync(dentalService.Id, nextSunday);
        Assert.Empty(sundaySlots);

        // Next Monday -> slots available between 09:00 and 17:00
        var nextMonday = NextDayOfWeek(DayOfWeek.Monday);
        var mondaySlotsBefore = await appointmentService.GetAvailableSlotsAsync(dentalService.Id, nextMonday);
        Assert.NotEmpty(mondaySlotsBefore);
        Assert.Contains(mondaySlotsBefore, s => s.StartTime == nextMonday.ToDateTime(new TimeOnly(10, 0)));
        Assert.Contains(mondaySlotsBefore, s => s.StartTime == nextMonday.ToDateTime(new TimeOnly(10, 30)));

        // Book 10:00 - 10:45 (45 min)
        var booking = await appointmentService.CreateAsync(pet.OwnerId, isAdmin: false, new AppointmentCreateDto
        {
            PetId = pet.Id,
            ServiceItemId = dentalService.Id,
            VeterinarianId = vet.Id,
            StartTime = nextMonday.ToDateTime(new TimeOnly(10, 0))
        });
        Assert.True(booking.Success);

        // Overlapping booking at 10:30 must be rejected due to 45-minute duration
        var overlap = await appointmentService.CreateAsync(pet.OwnerId, isAdmin: false, new AppointmentCreateDto
        {
            PetId = pet.Id,
            ServiceItemId = dentalService.Id,
            VeterinarianId = vet.Id,
            StartTime = nextMonday.ToDateTime(new TimeOnly(10, 30))
        });
        Assert.False(overlap.Success);
        Assert.Contains("çakışmaktadır", overlap.Error);

        // Available slots should no longer include 10:00 or 10:30, while 11:00 remains available
        var mondaySlotsAfter = await appointmentService.GetAvailableSlotsAsync(dentalService.Id, nextMonday);
        Assert.DoesNotContain(mondaySlotsAfter, s => s.StartTime == nextMonday.ToDateTime(new TimeOnly(10, 0)));
        Assert.DoesNotContain(mondaySlotsAfter, s => s.StartTime == nextMonday.ToDateTime(new TimeOnly(10, 30)));
        Assert.Contains(mondaySlotsAfter, s => s.StartTime == nextMonday.ToDateTime(new TimeOnly(11, 0)));

        // Rejecting the booking frees the 10:00 slot again
        var rejected = await appointmentService.RejectAsync(booking.Id!.Value, vet.UserId, isAdmin: false, "Uygun değil");
        Assert.True(rejected.Success);

        var mondaySlotsFreed = await appointmentService.GetAvailableSlotsAsync(dentalService.Id, nextMonday);
        Assert.Contains(mondaySlotsFreed, s => s.StartTime == nextMonday.ToDateTime(new TimeOnly(10, 0)));
    }

    [Fact]
    public async Task AppointmentWorkflow_EnforcesOwnership_AndVetAuthorization()
    {
        var (connection, provider) = await CreateServicesAsync();
        await using var _ = connection;
        await using var __ = provider;

        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var appointmentService = scope.ServiceProvider.GetRequiredService<IAppointmentService>();

        var pet = await context.Pets.FirstAsync();
        var vet = await context.Veterinarians.FirstAsync();
        var examService = await context.ServiceItems.FirstAsync(s => s.DurationMinutes == 30);

        var otherMember = new ApplicationUser { UserName = "other@vetweb.local", Email = "other@vetweb.local", FullName = "Diğer Üye" };
        await userManager.CreateAsync(otherMember, "uye123");

        var otherVet = new ApplicationUser { UserName = "othervet@vetweb.local", Email = "othervet@vetweb.local", FullName = "Dr. Diğer" };
        await userManager.CreateAsync(otherVet, "vet123");

        var nextTuesday = NextDayOfWeek(DayOfWeek.Tuesday);
        var start = nextTuesday.ToDateTime(new TimeOnly(11, 0));

        // Other member cannot book for someone else's pet (IDOR)
        var stolenPetBooking = await appointmentService.CreateAsync(otherMember.Id, isAdmin: false, new AppointmentCreateDto
        {
            PetId = pet.Id,
            ServiceItemId = examService.Id,
            VeterinarianId = vet.Id,
            StartTime = start
        });
        Assert.False(stolenPetBooking.Success);
        Assert.True(stolenPetBooking.Forbidden);

        // Owner books successfully -> Pending
        var created = await appointmentService.CreateAsync(pet.OwnerId, isAdmin: false, new AppointmentCreateDto
        {
            PetId = pet.Id,
            ServiceItemId = examService.Id,
            VeterinarianId = vet.Id,
            StartTime = start
        });
        Assert.True(created.Success);

        // Other member cannot view or cancel the appointment (IDOR)
        var otherView = await appointmentService.GetByIdAsync(created.Id!.Value, otherMember.Id, isAdmin: false);
        Assert.True(otherView.Forbidden);
        var otherCancel = await appointmentService.CancelAsync(created.Id.Value, otherMember.Id, isAdmin: false);
        Assert.True(otherCancel.Forbidden);

        // Another vet cannot approve this vet's appointment
        var wrongVetApprove = await appointmentService.ApproveAsync(created.Id.Value, otherVet.Id, isAdmin: false);
        Assert.True(wrongVetApprove.Forbidden);

        // Assigned vet approves -> completes
        var approved = await appointmentService.ApproveAsync(created.Id.Value, vet.UserId, isAdmin: false, "Onaylandı");
        Assert.True(approved.Success);

        var completed = await appointmentService.CompleteAsync(created.Id.Value, vet.UserId, isAdmin: false);
        Assert.True(completed.Success);

        var (finalDto, _) = await appointmentService.GetByIdAsync(created.Id.Value, pet.OwnerId, isAdmin: false);
        Assert.NotNull(finalDto);
        Assert.Equal(AppointmentStatus.Completed, finalDto.Status);
        Assert.Equal(examService.Price, finalDto.Price);
        Assert.Equal(examService.DurationMinutes, finalDto.DurationMinutes);
    }
}
