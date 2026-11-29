using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using VetWeb.Data;
using VetWeb.DTOs;
using VetWeb.Models;
using VetWeb.Services;

namespace VetWeb.Tests;

public class ClinicAndServiceTests
{
    private static async Task<(SqliteConnection Connection, ApplicationDbContext Context)> CreateContextAsync()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .Options;

        var context = new ApplicationDbContext(options);
        await context.Database.MigrateAsync();
        return (connection, context);
    }

    [Fact]
    public async Task ClinicService_Crud_AndTimeValidation_Works()
    {
        var (connection, context) = await CreateContextAsync();
        await using var _ = connection;
        await using var __ = context;

        var service = new ClinicService(context);

        var invalid = await service.CreateAsync(new ClinicFormDto
        {
            Name = "Hatalı Klinik",
            Address = "Adapazarı",
            Phone = "0264 111 2233",
            OpeningTime = new TimeOnly(18, 0),
            ClosingTime = new TimeOnly(9, 0)
        });
        Assert.False(invalid.Success);

        var created = await service.CreateAsync(new ClinicFormDto
        {
            Name = "Adapazarı Veteriner",
            Address = "Adapazarı, Sakarya",
            Phone = "0264 111 2233",
            OpeningTime = new TimeOnly(9, 0),
            ClosingTime = new TimeOnly(18, 0),
            WorkingDays = WorkingDaysMask.Weekdays
        });
        Assert.True(created.Success);
        Assert.NotNull(created.Id);

        var updated = await service.UpdateAsync(created.Id!.Value, new ClinicFormDto
        {
            Name = "Adapazarı Veteriner Kliniği",
            Address = "Adapazarı, Sakarya",
            Phone = "0264 111 2233",
            OpeningTime = new TimeOnly(8, 30),
            ClosingTime = new TimeOnly(19, 0),
            WorkingDays = WorkingDaysMask.MondayToSaturday,
            IsActive = true
        });
        Assert.True(updated.Success);

        var fetched = await service.GetByIdAsync(created.Id.Value);
        Assert.NotNull(fetched);
        Assert.Equal("Adapazarı Veteriner Kliniği", fetched.Name);

        var deleted = await service.DeleteAsync(created.Id.Value);
        Assert.True(deleted.Success);
        Assert.Empty(await service.GetAllAsync());
    }

    [Fact]
    public async Task ServiceCatalogService_Crud_AndClinicFilter_Works()
    {
        var (connection, context) = await CreateContextAsync();
        await using var _ = connection;
        await using var __ = context;

        var clinicService = new ClinicService(context);
        var catalog = new ServiceCatalogService(context);

        var c1 = await clinicService.CreateAsync(new ClinicFormDto
        {
            Name = "Klinik A",
            Address = "Adres A",
            Phone = "0264 000 0001"
        });
        var c2 = await clinicService.CreateAsync(new ClinicFormDto
        {
            Name = "Klinik B",
            Address = "Adres B",
            Phone = "0264 000 0002"
        });

        var s1 = await catalog.CreateAsync(new ServiceItemFormDto
        {
            ClinicId = c1.Id!.Value,
            Name = "Muayene",
            DurationMinutes = 30,
            Price = 500m
        });
        await catalog.CreateAsync(new ServiceItemFormDto
        {
            ClinicId = c2.Id!.Value,
            Name = "Aşı",
            DurationMinutes = 20,
            Price = 400m
        });

        Assert.True(s1.Success);
        Assert.Equal(2, (await catalog.GetAllAsync()).Count);
        Assert.Single(await catalog.GetAllAsync(c1.Id.Value));

        var deleted = await catalog.DeleteAsync(s1.Id!.Value);
        Assert.True(deleted.Success);
        Assert.Empty(await catalog.GetAllAsync(c1.Id.Value));
    }
}
