using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VetWeb.Data;
using VetWeb.Mcp;
using VetWeb.Models;
using VetWeb.Services;

namespace VetWeb.Tests;

public class McpToolsTests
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
        services.AddScoped<IVaccinationService, VaccinationService>();
        services.AddScoped<IAppointmentService, AppointmentService>();
        services.AddScoped<IMcpTokenService, McpTokenService>();

        var provider = services.BuildServiceProvider();
        await DbInitializer.SeedAsync(provider);
        return (connection, provider);
    }

    private sealed class StubHttpContextAccessor(HttpContext? httpContext) : IHttpContextAccessor
    {
        public HttpContext? HttpContext { get; set; } = httpContext;
    }

    private static IHttpContextAccessor BuildAccessor(string? userId, string? role = null)
    {
        var context = new DefaultHttpContext();
        if (!string.IsNullOrEmpty(userId))
        {
            var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, userId) };
            if (!string.IsNullOrEmpty(role))
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }

            context.User = new ClaimsPrincipal(new ClaimsIdentity(claims, McpTokenAuthenticationHandler.SchemeName));
        }

        return new StubHttpContextAccessor(context);
    }

    [Fact]
    public async Task McpTokenService_CreatesValidatesAndRevokesTokens()
    {
        var (connection, provider) = await CreateServicesAsync();
        await using var _ = connection;
        await using var __ = provider;

        using var scope = provider.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var tokenService = scope.ServiceProvider.GetRequiredService<IMcpTokenService>();

        var member = (await userManager.FindByEmailAsync("uye@vetweb.local"))!;

        var created = await tokenService.CreateTokenAsync(member.Id, "MCP Inspector");
        Assert.True(created.Success);
        Assert.NotNull(created.PlainToken);
        Assert.StartsWith("vw_", created.PlainToken);

        var (user, roles) = await tokenService.ValidateTokenAsync(created.PlainToken);
        Assert.NotNull(user);
        Assert.Equal(member.Id, user.Id);
        Assert.Contains(RoleNames.Uye, roles);

        var (invalidUser, _) = await tokenService.ValidateTokenAsync("vw_invalid_token");
        Assert.Null(invalidUser);

        var tokens = await tokenService.GetUserTokensAsync(member.Id);
        Assert.Single(tokens);

        var revoked = await tokenService.RevokeTokenAsync(tokens[0].Id, member.Id);
        Assert.True(revoked.Success);

        var (afterRevoke, _) = await tokenService.ValidateTokenAsync(created.PlainToken);
        Assert.Null(afterRevoke);
    }

    [Fact]
    public async Task VetWebMcpTools_EnforceUserScope_AndCreatePendingAppointmentWithConflictCheck()
    {
        var (connection, provider) = await CreateServicesAsync();
        await using var _ = connection;
        await using var __ = provider;

        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var appointmentService = scope.ServiceProvider.GetRequiredService<IAppointmentService>();
        var vaccinationService = scope.ServiceProvider.GetRequiredService<IVaccinationService>();
        var petService = scope.ServiceProvider.GetRequiredService<IPetService>();

        var pet = await context.Pets.FirstAsync();
        var vet = await context.Veterinarians.FirstAsync();
        var service = await context.ServiceItems.FirstAsync(s => s.Name == "Genel Muayene");

        // Unauthenticated caller must be rejected
        var unauthTools = new VetWebMcpTools(BuildAccessor(null), appointmentService, vaccinationService, petService);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => unauthTools.GetVaccinationScheduleAsync("Pamuk"));

        // Owner sees Pamuk's vaccination schedule
        var ownerTools = new VetWebMcpTools(BuildAccessor(pet.OwnerId, RoleNames.Uye), appointmentService, vaccinationService, petService);
        var ownerVacJson = await ownerTools.GetVaccinationScheduleAsync("Pamuk");
        using (var doc = JsonDocument.Parse(ownerVacJson))
        {
            Assert.True(doc.RootElement.GetProperty("success").GetBoolean());
            Assert.Equal(1, doc.RootElement.GetProperty("count").GetInt32());
        }

        // Another member must NOT see Pamuk's vaccinations (user isolation)
        var otherTools = new VetWebMcpTools(BuildAccessor("other-member-id", RoleNames.Uye), appointmentService, vaccinationService, petService);
        var otherVacJson = await otherTools.GetVaccinationScheduleAsync("Pamuk");
        using (var doc = JsonDocument.Parse(otherVacJson))
        {
            Assert.Equal(0, doc.RootElement.GetProperty("count").GetInt32());
        }

        // Next Thursday available slots + booking + conflict explanation
        var nextThursday = DateOnly.FromDateTime(DateTime.Today.AddDays(1));
        while (nextThursday.DayOfWeek != DayOfWeek.Thursday)
        {
            nextThursday = nextThursday.AddDays(1);
        }

        var slotsJson = await ownerTools.GetAvailableSlotsAsync(service.Id, nextThursday.ToString("yyyy-MM-dd"));
        using (var doc = JsonDocument.Parse(slotsJson))
        {
            Assert.True(doc.RootElement.GetProperty("count").GetInt32() > 0);
        }

        var bookingTime = $"{nextThursday:yyyy-MM-dd} 10:00";
        var createdJson = await ownerTools.CreateAppointmentAsync(pet.Id, service.Id, vet.Id, bookingTime, "MCP üzerinden alındı");
        using (var doc = JsonDocument.Parse(createdJson))
        {
            Assert.True(doc.RootElement.GetProperty("success").GetBoolean(), createdJson);
            Assert.Equal("Pending", doc.RootElement.GetProperty("appointment").GetProperty("status").GetString());
        }

        // Second booking at the same time returns conflict explanation
        var conflictJson = await ownerTools.CreateAppointmentAsync(pet.Id, service.Id, vet.Id, bookingTime);
        using (var doc = JsonDocument.Parse(conflictJson))
        {
            Assert.False(doc.RootElement.GetProperty("success").GetBoolean());
            Assert.Contains("çakışmaktadır", doc.RootElement.GetProperty("error").GetString());
        }

        // randevularim returns the newly created appointment for owner, empty for other member
        var myApptsJson = await ownerTools.ListMyAppointmentsAsync();
        using (var doc = JsonDocument.Parse(myApptsJson))
        {
            Assert.Equal(1, doc.RootElement.GetProperty("appointments").GetArrayLength());
        }

        var otherApptsJson = await otherTools.ListMyAppointmentsAsync();
        using (var doc = JsonDocument.Parse(otherApptsJson))
        {
            Assert.Equal(0, doc.RootElement.GetProperty("appointments").GetArrayLength());
        }
    }
}
