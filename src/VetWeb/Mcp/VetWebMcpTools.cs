using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using ModelContextProtocol.Server;
using VetWeb.DTOs;
using VetWeb.Models;
using VetWeb.Services;

namespace VetWeb.Mcp;

/// <summary>
/// MCP server tools delegating strictly to VetWeb's shared service layer and scoped to the authenticated user.
/// </summary>
[McpServerToolType]
public class VetWebMcpTools
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IAppointmentService _appointmentService;
    private readonly IVaccinationService _vaccinationService;
    private readonly IPetService _petService;

    public VetWebMcpTools(
        IHttpContextAccessor httpContextAccessor,
        IAppointmentService appointmentService,
        IVaccinationService vaccinationService,
        IPetService petService)
    {
        _httpContextAccessor = httpContextAccessor;
        _appointmentService = appointmentService;
        _vaccinationService = vaccinationService;
        _petService = petService;
    }

    [McpServerTool(Name = "uygun_saatler", ReadOnly = true)]
    [Description("Belirtilen hizmet ve tarih (YYYY-AA-GG) için uygun veteriner hekimleri ve boş randevu saatlerini listeler.")]
    public async Task<string> GetAvailableSlotsAsync(
        [Description("Hizmet kimliği (ServiceItemId)")] int hizmetId,
        [Description("Tarih (YYYY-MM-DD biçiminde, örn: 2026-12-14)")] string tarih,
        [Description("İsteğe bağlı veteriner hekim kimliği")] int? veterinerId = null)
    {
        RequireCurrentUser();

        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            return JsonSerializer.Serialize(new { success = false, error = "Tarih YYYY-MM-DD biçiminde olmalıdır (örn: 2026-12-14)." }, JsonOptions);
        }

        var slots = await _appointmentService.GetAvailableSlotsAsync(hizmetId, date, veterinerId);
        return JsonSerializer.Serialize(new
        {
            success = true,
            date = date.ToString("yyyy-MM-dd"),
            count = slots.Count,
            slots = slots.Select(s => new
            {
                s.VeterinarianId,
                s.VeterinarianName,
                s.ClinicName,
                startTime = s.StartTime.ToString("yyyy-MM-dd HH:mm"),
                endTime = s.EndTime.ToString("HH:mm"),
                s.DurationMinutes,
                s.Price
            })
        }, JsonOptions);
    }

    [McpServerTool(Name = "asi_takvimi", ReadOnly = true)]
    [Description("Giriş yapmış kullanıcıya ait evcil hayvanın geçmiş ve yaklaşan aşı kayıtlarını döndürür.")]
    public async Task<string> GetVaccinationScheduleAsync(
        [Description("Evcil hayvanın adı (örn: Pamuk)")] string hayvanAdi)
    {
        var (userId, isAdmin, isVet) = RequireCurrentUser();
        if (string.IsNullOrWhiteSpace(hayvanAdi))
        {
            return JsonSerializer.Serialize(new { success = false, error = "Evcil hayvan adı boş olamaz." }, JsonOptions);
        }

        var records = await _vaccinationService.GetScheduleByPetNameAsync(hayvanAdi, userId, canViewAll: isAdmin || isVet);
        return JsonSerializer.Serialize(new
        {
            success = true,
            petName = hayvanAdi.Trim(),
            count = records.Count,
            vaccinations = records.Select(v => new
            {
                v.PetId,
                v.PetName,
                v.VaccineName,
                administeredDate = v.AdministeredDate.ToString("yyyy-MM-dd"),
                nextDueDate = v.NextDueDate?.ToString("yyyy-MM-dd"),
                v.IsUpcoming,
                v.VeterinarianName,
                v.Notes
            })
        }, JsonOptions);
    }

    [McpServerTool(Name = "randevu_olustur")]
    [Description("Evcil hayvan için 'Bekliyor' durumunda yeni randevu oluşturur; saat çakışması veya kural hatası varsa nedenini açıklar.")]
    public async Task<string> CreateAppointmentAsync(
        [Description("Evcil hayvan kimliği (PetId)")] int hayvanId,
        [Description("Hizmet kimliği (ServiceItemId)")] int hizmetId,
        [Description("Veteriner hekim kimliği (VeterinarianId)")] int veterinerId,
        [Description("Randevu tarih ve saati (YYYY-MM-DD HH:mm veya YYYY-MM-DDTHH:mm)")] string tarihSaat,
        [Description("İsteğe bağlı üye notu")] string? notlar = null)
    {
        var (userId, isAdmin, _) = RequireCurrentUser();

        string[] formats = ["yyyy-MM-dd HH:mm", "yyyy-MM-ddTHH:mm", "yyyy-MM-ddTHH:mm:ss"];
        if (!DateTime.TryParseExact(tarihSaat.Trim(), formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var startTime))
        {
            return JsonSerializer.Serialize(new
            {
                success = false,
                error = "Tarih/saat formatı geçersiz. 'YYYY-MM-DD HH:mm' biçimini kullanın (örn: 2026-12-14 10:00)."
            }, JsonOptions);
        }

        var result = await _appointmentService.CreateAsync(userId, isAdmin, new AppointmentCreateDto
        {
            PetId = hayvanId,
            ServiceItemId = hizmetId,
            VeterinarianId = veterinerId,
            StartTime = startTime,
            OwnerNotes = notlar
        });

        if (result.Forbidden)
        {
            return JsonSerializer.Serialize(new { success = false, error = result.Error ?? "Bu işlem için yetkiniz yok." }, JsonOptions);
        }

        if (!result.Success || !result.Id.HasValue)
        {
            return JsonSerializer.Serialize(new { success = false, error = result.Error }, JsonOptions);
        }

        var (created, _) = await _appointmentService.GetByIdAsync(result.Id.Value, userId, isAdmin);
        return JsonSerializer.Serialize(new
        {
            success = true,
            message = "Randevu 'Bekliyor' durumunda oluşturuldu.",
            appointment = created is null
                ? null
                : new
                {
                    created.Id,
                    created.PetName,
                    created.ServiceName,
                    created.VeterinarianName,
                    startTime = created.StartTime.ToString("yyyy-MM-dd HH:mm"),
                    endTime = created.EndTime.ToString("HH:mm"),
                    status = created.Status.ToString(),
                    created.Price
                }
        }, JsonOptions);
    }

    [McpServerTool(Name = "randevularim", ReadOnly = true)]
    [Description("Giriş yapmış kullanıcının kendi evcil hayvanlarını ve randevularını listeler.")]
    public async Task<string> ListMyAppointmentsAsync()
    {
        var (userId, isAdmin, isVet) = RequireCurrentUser();

        var pets = await _petService.GetAllAsync(userId, canViewAll: isAdmin || isVet);
        var appointments = await _appointmentService.GetForUserAsync(userId, isAdmin, isVet);

        return JsonSerializer.Serialize(new
        {
            success = true,
            pets = pets.Select(p => new { p.Id, p.Name, p.Species, p.Breed }),
            appointments = appointments.Select(a => new
            {
                a.Id,
                a.PetName,
                a.ServiceName,
                a.VeterinarianName,
                startTime = a.StartTime.ToString("yyyy-MM-dd HH:mm"),
                endTime = a.EndTime.ToString("HH:mm"),
                status = a.Status.ToString(),
                a.Price
            })
        }, JsonOptions);
    }

    private (string UserId, bool IsAdmin, bool IsVet) RequireCurrentUser()
    {
        var user = _httpContextAccessor.HttpContext?.User;
        var userId = user?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (user?.Identity?.IsAuthenticated != true || string.IsNullOrEmpty(userId))
        {
            throw new UnauthorizedAccessException("MCP araçlarını çağırmak için geçerli bir erişim anahtarı gereklidir.");
        }

        return (userId, user.IsInRole(RoleNames.Admin), user.IsInRole(RoleNames.Veteriner));
    }
}
