using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetWeb.DTOs;
using VetWeb.Models;
using VetWeb.Services;

namespace VetWeb.Controllers;

[Authorize]
public class AppointmentsController : Controller
{
    private readonly IAppointmentService _appointmentService;
    private readonly IPetService _petService;
    private readonly IServiceCatalogService _serviceCatalog;
    private readonly IVeterinarianService _vetService;
    private readonly IExaminationNoteService _examNoteService;

    public AppointmentsController(
        IAppointmentService appointmentService,
        IPetService petService,
        IServiceCatalogService serviceCatalog,
        IVeterinarianService vetService,
        IExaminationNoteService examNoteService)
    {
        _appointmentService = appointmentService;
        _petService = petService;
        _serviceCatalog = serviceCatalog;
        _vetService = vetService;
        _examNoteService = examNoteService;
    }

    public async Task<IActionResult> Index(AppointmentStatus? status = null)
    {
        var items = await _appointmentService.GetForUserAsync(
            GetCurrentUserId(),
            User.IsInRole(RoleNames.Admin),
            User.IsInRole(RoleNames.Veteriner),
            status);

        ViewBag.SelectedStatus = status;
        return View(items);
    }

    public async Task<IActionResult> Details(int id)
    {
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole(RoleNames.Admin);

        var (appointment, forbidden) = await _appointmentService.GetByIdAsync(id, userId, isAdmin);
        if (forbidden)
        {
            return Forbid();
        }

        if (appointment is null)
        {
            return NotFound();
        }

        var (note, _, _) = await _examNoteService.GetByAppointmentIdAsync(id, userId, isAdmin);
        ViewBag.ExaminationNote = note;
        return View(appointment);
    }

    [Authorize(Roles = $"{RoleNames.Uye},{RoleNames.Admin}")]
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await PopulateBookingLookupsAsync();
        return View(new AppointmentCreateDto
        {
            StartTime = DateTime.Today.AddDays(1).AddHours(9)
        });
    }

    [Authorize(Roles = $"{RoleNames.Uye},{RoleNames.Admin}")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AppointmentCreateDto model)
    {
        if (!ModelState.IsValid)
        {
            await PopulateBookingLookupsAsync(model.PetId, model.ServiceItemId, model.VeterinarianId);
            return View(model);
        }

        var result = await _appointmentService.CreateAsync(
            GetCurrentUserId(),
            User.IsInRole(RoleNames.Admin),
            model);

        if (result.Forbidden)
        {
            return Forbid();
        }

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            await PopulateBookingLookupsAsync(model.PetId, model.ServiceItemId, model.VeterinarianId);
            return View(model);
        }

        TempData["Success"] = "Randevu talebiniz oluşturuldu ve onay bekliyor.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> AvailableSlots(int serviceItemId, DateOnly date, int? veterinarianId = null)
    {
        var slots = await _appointmentService.GetAvailableSlotsAsync(serviceItemId, date, veterinarianId);
        var payload = slots.Select(s => new
        {
            s.VeterinarianId,
            s.VeterinarianName,
            s.ClinicName,
            startTime = s.StartTime.ToString("yyyy-MM-ddTHH:mm"),
            timeLabel = $"{s.StartTime:HH:mm} - {s.EndTime:HH:mm}",
            s.DurationMinutes,
            s.Price
        });

        return Json(payload);
    }

    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Veteriner}")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id, string? notes = null)
    {
        var result = await _appointmentService.ApproveAsync(id, GetCurrentUserId(), User.IsInRole(RoleNames.Admin), notes);
        if (result.Forbidden)
        {
            return Forbid();
        }

        TempData[result.Success ? "Success" : "Error"] = result.Success ? "Randevu onaylandı." : result.Error;
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Veteriner}")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, string? reason = null)
    {
        var result = await _appointmentService.RejectAsync(id, GetCurrentUserId(), User.IsInRole(RoleNames.Admin), reason);
        if (result.Forbidden)
        {
            return Forbid();
        }

        TempData[result.Success ? "Success" : "Error"] = result.Success ? "Randevu reddedildi." : result.Error;
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Veteriner}")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id)
    {
        var result = await _appointmentService.CompleteAsync(id, GetCurrentUserId(), User.IsInRole(RoleNames.Admin));
        if (result.Forbidden)
        {
            return Forbid();
        }

        TempData[result.Success ? "Success" : "Error"] = result.Success
            ? "Randevu tamamlandı. Muayene notu ekleyebilirsiniz."
            : result.Error;
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = $"{RoleNames.Uye},{RoleNames.Admin}")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var result = await _appointmentService.CancelAsync(id, GetCurrentUserId(), User.IsInRole(RoleNames.Admin));
        if (result.Forbidden)
        {
            return Forbid();
        }

        TempData[result.Success ? "Success" : "Error"] = result.Success ? "Randevu iptal edildi." : result.Error;
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = RoleNames.Admin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _appointmentService.DeleteAsync(id);
        TempData[result.Success ? "Success" : "Error"] = result.Success ? "Randevu silindi." : result.Error;
        return RedirectToAction(nameof(Index));
    }

    private string GetCurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    private async Task PopulateBookingLookupsAsync(int? petId = null, int? serviceId = null, int? vetId = null)
    {
        var isAdmin = User.IsInRole(RoleNames.Admin);
        var pets = await _petService.GetAllAsync(GetCurrentUserId(), canViewAll: isAdmin);
        var services = (await _serviceCatalog.GetAllAsync()).Where(s => s.IsActive).ToList();
        var vets = (await _vetService.GetAllAsync()).Where(v => v.IsActive).ToList();

        ViewBag.Pets = new SelectList(pets, nameof(PetDto.Id), nameof(PetDto.Name), petId);
        ViewBag.Services = services;
        ViewBag.SelectedServiceId = serviceId;
        ViewBag.Veterinarians = new SelectList(vets, nameof(VeterinarianDto.Id), nameof(VeterinarianDto.FullName), vetId);
    }
}
