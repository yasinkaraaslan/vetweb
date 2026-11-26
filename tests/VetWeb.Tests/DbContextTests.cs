using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using VetWeb.Data;
using VetWeb.Models;

namespace VetWeb.Tests;

public class DbContextTests
{
    [Fact]
    public async Task ApplicationDbContext_AppliesMigrations_AndPersistsClinicAndService()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var context = new ApplicationDbContext(options);
        await context.Database.MigrateAsync();

        var clinic = new Clinic
        {
            Name = "Sakarya Merkez Veteriner Kliniği",
            Address = "Serdivan, Sakarya",
            Phone = "0264 000 0000",
            Email = "info@vetweb.local"
        };
        context.Clinics.Add(clinic);
        await context.SaveChangesAsync();

        context.ServiceItems.Add(new ServiceItem
        {
            ClinicId = clinic.Id,
            Name = "Genel Muayene",
            DurationMinutes = 30,
            Price = 500m
        });
        await context.SaveChangesAsync();

        var saved = await context.Clinics
            .Include(c => c.Services)
            .SingleAsync();

        Assert.Equal("Sakarya Merkez Veteriner Kliniği", saved.Name);
        Assert.Single(saved.Services);
        Assert.Equal(30, saved.Services.First().DurationMinutes);
    }
}
