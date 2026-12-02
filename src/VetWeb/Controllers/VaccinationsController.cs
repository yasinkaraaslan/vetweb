using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetWeb.DTOs;
using VetWeb.Models;
using VetWeb.Services;

namespace VetWeb.Controllers;

[Authorize]
public class VaccinationsController : Controller
{
    private readonly IVaccinationService _vaccinationService;
    private readonly IPetService _petService;
    private readonly IVeterinarianService _vetService;

    public VaccinationsController(
        IVaccinationService vaccinationService,
        IPetService petService,
        IVeterinarianService vetService)
    {
        _vaccinationService = vaccinationService;
        _petService = petService;
        _vetService = vetService;
    }

    public async Task<IActionResult> Index(int? petId)
    {
        var userId = GetCurrentUserId();
        var canManage = IsAdminOrVet();

        var (items, forbidden, notFound) = await _vaccinationService.GetAllAsync(petId, userId, canManage);
        if (forbidden)
        {
            return Forbid();
        }

        if (notFound)
        {
            return NotFound();
        }

        var pets = await _petService.GetAllAsync(userId, canManage);
        ViewBag.Pets = new SelectList(pets, nameof(PetDto.Id), nameof(PetDto.Name), petId);
        ViewBag.SelectedPetId = petId;
        ViewBag.CanManage = canManage;
        return View(items);
    }

    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Veteriner}")]
    [HttpGet]
    public async Task<IActionResult> Create(int? petId)
    {
        await PopulateLookupsAsync(petId);
        return View(new VaccinationFormDto { PetId = petId ?? 0 });
    }

    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Veteriner}")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VaccinationFormDto model)
    {
        if (!ModelState.IsValid)
        {
            await PopulateLookupsAsync(model.PetId, model.VeterinarianId);
            return View(model);
        }

        var result = await _vaccinationService.CreateAsync(model);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            await PopulateLookupsAsync(model.PetId, model.VeterinarianId);
            return View(model);
        }

        TempData["Success"] = "Aşı kaydı eklendi.";
        return RedirectToAction(nameof(Index), new { petId = model.PetId });
    }

    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Veteriner}")]
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var record = await _vaccinationService.GetByIdAsync(id);
        if (record is null)
        {
            return NotFound();
        }

        ViewBag.VaccinationId = id;
        await PopulateLookupsAsync(record.PetId, record.VeterinarianId);

        return View(new VaccinationFormDto
        {
            PetId = record.PetId,
            VeterinarianId = record.VeterinarianId,
            VaccineName = record.VaccineName,
            AdministeredDate = record.AdministeredDate,
            NextDueDate = record.NextDueDate,
            Notes = record.Notes
        });
    }

    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Veteriner}")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VaccinationFormDto model)
    {
        ViewBag.VaccinationId = id;
        if (!ModelState.IsValid)
        {
            await PopulateLookupsAsync(model.PetId, model.VeterinarianId);
            return View(model);
        }

        var result = await _vaccinationService.UpdateAsync(id, model);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            await PopulateLookupsAsync(model.PetId, model.VeterinarianId);
            return View(model);
        }

        TempData["Success"] = "Aşı kaydı güncellendi.";
        return RedirectToAction(nameof(Index), new { petId = model.PetId });
    }

    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Veteriner}")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, int? petId)
    {
        var result = await _vaccinationService.DeleteAsync(id);
        TempData[result.Success ? "Success" : "Error"] = result.Success
            ? "Aşı kaydı silindi."
            : result.Error;

        return RedirectToAction(nameof(Index), new { petId });
    }

    private string GetCurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    private bool IsAdminOrVet() => User.IsInRole(RoleNames.Admin) || User.IsInRole(RoleNames.Veteriner);

    private async Task PopulateLookupsAsync(int? selectedPetId = null, int? selectedVetId = null)
    {
        var pets = await _petService.GetAllAsync(GetCurrentUserId(), canViewAll: true);
        var vets = await _vetService.GetAllAsync();

        if (!selectedVetId.HasValue && User.IsInRole(RoleNames.Veteriner))
        {
            var currentVet = await _vetService.GetByUserIdAsync(GetCurrentUserId());
            selectedVetId = currentVet?.Id;
        }

        ViewBag.Pets = new SelectList(pets, nameof(PetDto.Id), nameof(PetDto.Name), selectedPetId);
        ViewBag.Veterinarians = new SelectList(vets, nameof(VeterinarianDto.Id), nameof(VeterinarianDto.FullName), selectedVetId);
    }
}
