using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VetWeb.Data;
using VetWeb.DTOs;
using VetWeb.Models;
using VetWeb.Services;

namespace VetWeb.Tests;

public class PetServiceTests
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

        services.AddScoped<IPetService, PetService>();

        var provider = services.BuildServiceProvider();
        await DbInitializer.SeedAsync(provider);
        return (connection, provider);
    }

    [Fact]
    public async Task PetService_EnforcesOwnership_PreventsIdorBetweenMembers()
    {
        var (connection, provider) = await CreateServicesAsync();
        await using var _ = connection;
        await using var __ = provider;

        using var scope = provider.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var petService = scope.ServiceProvider.GetRequiredService<IPetService>();

        var ownerA = (await userManager.FindByEmailAsync("uye@vetweb.local"))!;
        var ownerB = new ApplicationUser { UserName = "uye2@vetweb.local", Email = "uye2@vetweb.local", FullName = "Zeynep Can" };
        await userManager.CreateAsync(ownerB, "uye123");
        await userManager.AddToRoleAsync(ownerB, RoleNames.Uye);

        var created = await petService.CreateAsync(ownerA.Id, new PetFormDto
        {
            Name = "Boncuk",
            Species = "Köpek",
            Breed = "Golden Retriever",
            WeightKg = 24.5m
        }, "/uploads/pets/sample.jpg");
        Assert.True(created.Success);

        // Owner A can view their pet
        var ownerView = await petService.GetByIdAsync(created.Id!.Value, ownerA.Id, canViewAll: false);
        Assert.NotNull(ownerView.Pet);
        Assert.False(ownerView.Forbidden);

        // Owner B is blocked (IDOR protection) from viewing, updating, or deleting Owner A's pet
        var otherView = await petService.GetByIdAsync(created.Id.Value, ownerB.Id, canViewAll: false);
        Assert.Null(otherView.Pet);
        Assert.True(otherView.Forbidden);

        var otherUpdate = await petService.UpdateAsync(created.Id.Value, ownerB.Id, isAdmin: false, new PetFormDto
        {
            Name = "Hacked",
            Species = "Köpek"
        }, null);
        Assert.False(otherUpdate.Success);
        Assert.True(otherUpdate.Forbidden);

        var otherDelete = await petService.DeleteAsync(created.Id.Value, ownerB.Id, isAdmin: false);
        Assert.False(otherDelete.Success);
        Assert.True(otherDelete.Forbidden);

        // Admin/Vet can view all pets
        var vetView = await petService.GetByIdAsync(created.Id.Value, ownerB.Id, canViewAll: true);
        Assert.NotNull(vetView.Pet);
        Assert.False(vetView.Forbidden);

        // Owner A can delete their own pet
        var ownerDelete = await petService.DeleteAsync(created.Id.Value, ownerA.Id, isAdmin: false);
        Assert.True(ownerDelete.Success);
    }

    [Fact]
    public async Task PetService_RejectsFutureBirthDate()
    {
        var (connection, provider) = await CreateServicesAsync();
        await using var _ = connection;
        await using var __ = provider;

        using var scope = provider.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var petService = scope.ServiceProvider.GetRequiredService<IPetService>();
        var owner = (await userManager.FindByEmailAsync("uye@vetweb.local"))!;

        var result = await petService.CreateAsync(owner.Id, new PetFormDto
        {
            Name = "Minnoş",
            Species = "Kedi",
            BirthDate = DateOnly.FromDateTime(DateTime.Today.AddDays(5))
        }, null);

        Assert.False(result.Success);
    }
}
