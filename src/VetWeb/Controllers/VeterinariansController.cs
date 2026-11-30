using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetWeb.DTOs;
using VetWeb.Models;
using VetWeb.Services;

namespace VetWeb.Controllers;

public class VeterinariansController : Controller
{
    private readonly IVeterinarianService _vetService;
    private readonly IClinicService _clinicService;
    private readonly ISpecialtyService _specialtyService;
    private readonly IServiceCatalogService _serviceCatalog;

    public VeterinariansController(
        IVeterinarianService vetService,
        IClinicService clinicService,
        ISpecialtyService specialtyService,
        IServiceCatalogService serviceCatalog)
    {
        _vetService = vetService;
        _clinicService = clinicService;
        _specialtyService = specialtyService;
        _serviceCatalog = serviceCatalog;
    }

    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> Index(int? clinicId, int? specialtyId)
    {
        var clinics = await _clinicService.GetAllAsync();
        var specialties = await _specialtyService.GetAllAsync();
        ViewBag.Clinics = new SelectList(clinics, nameof(ClinicDto.Id), nameof(ClinicDto.Name), clinicId);
        ViewBag.Specialties = new SelectList(specialties, nameof(SpecialtyDto.Id), nameof(SpecialtyDto.Name), specialtyId);

        var vets = await _vetService.GetAllAsync(clinicId, specialtyId);
        return View(vets);
    }

    [Authorize(Roles = RoleNames.Admin)]
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await PopulateFormLookupsAsync();
        return View(new VeterinarianCreateDto());
    }

    [Authorize(Roles = RoleNames.Admin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinarianCreateDto model)
    {
        if (!ModelState.IsValid)
        {
            await PopulateFormLookupsAsync(model.ClinicId);
            return View(model);
        }

        var result = await _vetService.CreateAsync(model);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            await PopulateFormLookupsAsync(model.ClinicId);
            return View(model);
        }

        TempData["Success"] = "Veteriner hekim başarıyla eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = RoleNames.Admin)]
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var vet = await _vetService.GetByIdAsync(id);
        if (vet is null)
        {
            return NotFound();
        }

        ViewBag.VetId = id;
        await PopulateFormLookupsAsync(vet.ClinicId);

        return View(new VeterinarianEditDto
        {
            FullName = vet.FullName,
            Email = vet.Email,
            ClinicId = vet.ClinicId,
            LicenseNumber = vet.LicenseNumber,
            Bio = vet.Bio,
            IsActive = vet.IsActive,
            SpecialtyIds = vet.SpecialtyIds,
            ServiceIds = vet.ServiceIds
        });
    }

    [Authorize(Roles = RoleNames.Admin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VeterinarianEditDto model)
    {
        ViewBag.VetId = id;
        if (!ModelState.IsValid)
        {
            await PopulateFormLookupsAsync(model.ClinicId);
            return View(model);
        }

        var result = await _vetService.UpdateAsync(id, model);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            await PopulateFormLookupsAsync(model.ClinicId);
            return View(model);
        }

        TempData["Success"] = "Veteriner hekim bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = RoleNames.Admin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _vetService.DeleteAsync(id);
        TempData[result.Success ? "Success" : "Error"] = result.Success
            ? "Veteriner hekim silindi."
            : result.Error;

        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = RoleNames.Admin)]
    [HttpGet]
    public async Task<IActionResult> Schedule(int id)
    {
        var vet = await _vetService.GetByIdAsync(id);
        if (vet is null)
        {
            return NotFound();
        }

        ViewBag.NewSlot = new VetAvailabilityFormDto();
        return View(vet);
    }

    [Authorize(Roles = RoleNames.Admin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddAvailability(int id, VetAvailabilityFormDto model)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Lütfen geçerli gün ve saat aralığı giriniz.";
            return RedirectToAction(nameof(Schedule), new { id });
        }

        var result = await _vetService.AddAvailabilityAsync(id, model);
        TempData[result.Success ? "Success" : "Error"] = result.Success
            ? "Müsaitlik dilimi eklendi."
            : result.Error;

        return RedirectToAction(nameof(Schedule), new { id });
    }

    [Authorize(Roles = RoleNames.Admin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAvailability(int id, int availabilityId)
    {
        var result = await _vetService.DeleteAvailabilityAsync(id, availabilityId);
        TempData[result.Success ? "Success" : "Error"] = result.Success
            ? "Müsaitlik dilimi silindi."
            : result.Error;

        return RedirectToAction(nameof(Schedule), new { id });
    }

    [Authorize(Roles = RoleNames.Veteriner)]
    [HttpGet]
    public async Task<IActionResult> MySchedule()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Forbid();
        }

        var vet = await _vetService.GetByUserIdAsync(userId);
        if (vet is null)
        {
            TempData["Error"] = "Hesabınıza bağlı bir veteriner profili bulunamadı.";
            return RedirectToAction("Index", "Home");
        }

        return View(vet);
    }

    private async Task PopulateFormLookupsAsync(int? selectedClinicId = null)
    {
        var clinics = await _clinicService.GetAllAsync();
        ViewBag.Clinics = new SelectList(clinics, nameof(ClinicDto.Id), nameof(ClinicDto.Name), selectedClinicId);
        ViewBag.AllSpecialties = await _specialtyService.GetAllAsync();
        ViewBag.AllServices = await _serviceCatalog.GetAllAsync();
    }
}
