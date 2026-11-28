using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetWeb.Models;

namespace VetWeb.Data;

/// <summary>
/// Applies pending migrations and seeds default roles, users, and sample clinic data.
/// </summary>
public static class DbInitializer
{
    public const string AdminEmail = "b251210355@sakarya.edu.tr";
    public const string AdminPassword = "sau";

    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        await context.Database.MigrateAsync();

        foreach (var role in RoleNames.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        await EnsureUserAsync(userManager, AdminEmail, AdminPassword, "Sistem Yöneticisi", RoleNames.Admin);
        var vetUser = await EnsureUserAsync(userManager, "vet@vetweb.local", "vet123", "Dr. Ayşe Yılmaz", RoleNames.Veteriner);
        var memberUser = await EnsureUserAsync(userManager, "uye@vetweb.local", "uye123", "Ali Kaya", RoleNames.Uye);

        if (await context.Clinics.AnyAsync())
        {
            return;
        }

        var clinic = new Clinic
        {
            Name = "Sakarya Merkez Veteriner Kliniği",
            Address = "Serdivan, Sakarya",
            Phone = "0264 555 0101",
            Email = "info@vetweb.local",
            OpeningTime = new TimeOnly(9, 0),
            ClosingTime = new TimeOnly(18, 0),
            WorkingDays = WorkingDaysMask.MondayToSaturday
        };
        context.Clinics.Add(clinic);

        var specialties = new[]
        {
            new Specialty { Name = "Küçük Hayvan", Description = "Kedi ve köpek genel sağlık hizmetleri" },
            new Specialty { Name = "Cerrahi", Description = "Yumuşak doku ve ortopedik cerrahi" },
            new Specialty { Name = "Dermatoloji", Description = "Deri ve tüy hastalıkları" },
            new Specialty { Name = "Egzotik Hayvan", Description = "Kuş, kemirgen ve sürüngen bakımı" }
        };
        context.Specialties.AddRange(specialties);
        await context.SaveChangesAsync();

        var servicesList = new[]
        {
            new ServiceItem { ClinicId = clinic.Id, Name = "Genel Muayene", Description = "Kapsamlı fiziksel kontrol", DurationMinutes = 30, Price = 500m },
            new ServiceItem { ClinicId = clinic.Id, Name = "Aşı Uygulaması", Description = "Rutin koruyucu aşı uygulaması", DurationMinutes = 20, Price = 400m },
            new ServiceItem { ClinicId = clinic.Id, Name = "Diş Temizliği", Description = "Ultrasonik diş taşı temizliği", DurationMinutes = 45, Price = 1200m },
            new ServiceItem { ClinicId = clinic.Id, Name = "Tıraş ve Bakım", Description = "Hijyenik tıraş ve tırnak bakımı", DurationMinutes = 60, Price = 750m }
        };
        context.ServiceItems.AddRange(servicesList);
        await context.SaveChangesAsync();

        var vet = new Veterinarian
        {
            UserId = vetUser.Id,
            ClinicId = clinic.Id,
            LicenseNumber = "TR-VET-1001",
            Bio = "Küçük hayvan iç hastalıkları ve koruyucu hekimlik alanında uzman."
        };
        context.Veterinarians.Add(vet);
        await context.SaveChangesAsync();

        context.VeterinarianSpecialties.AddRange(
            new VeterinarianSpecialty { VeterinarianId = vet.Id, SpecialtyId = specialties[0].Id },
            new VeterinarianSpecialty { VeterinarianId = vet.Id, SpecialtyId = specialties[2].Id }
        );

        foreach (var service in servicesList)
        {
            context.VeterinarianServices.Add(new VeterinarianService
            {
                VeterinarianId = vet.Id,
                ServiceItemId = service.Id
            });
        }

        DayOfWeek[] workDays = [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday];
        foreach (var day in workDays)
        {
            context.VetAvailabilities.Add(new VetAvailability
            {
                VeterinarianId = vet.Id,
                DayOfWeek = day,
                StartTime = new TimeOnly(9, 0),
                EndTime = new TimeOnly(17, 0)
            });
        }

        var pet = new Pet
        {
            OwnerId = memberUser.Id,
            Name = "Pamuk",
            Species = "Kedi",
            Breed = "Tekir",
            BirthDate = new DateOnly(2023, 5, 10),
            WeightKg = 4.2m
        };
        context.Pets.Add(pet);
        await context.SaveChangesAsync();

        context.VaccinationRecords.Add(new VaccinationRecord
        {
            PetId = pet.Id,
            VeterinarianId = vet.Id,
            VaccineName = "Kuduz Aşısı",
            AdministeredDate = DateOnly.FromDateTime(DateTime.Today.AddMonths(-6)),
            NextDueDate = DateOnly.FromDateTime(DateTime.Today.AddMonths(6)),
            Notes = "Yıllık tekrar dozu planlandı."
        });

        await context.SaveChangesAsync();
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string password,
        string fullName,
        string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = fullName,
                EmailConfirmed = true
            };

            var createResult = await userManager.CreateAsync(user, password);
            if (!createResult.Succeeded)
            {
                var errors = string.Join(", ", createResult.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Kullanıcı oluşturulamadı ({email}): {errors}");
            }
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            await userManager.AddToRoleAsync(user, role);
        }

        return user;
    }
}
