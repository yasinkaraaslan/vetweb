using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetWeb.DTOs;
using VetWeb.Models;
using VetWeb.Services;

namespace VetWeb.Controllers;

[Authorize(Roles = RoleNames.Admin)]
public class ClinicsController : Controller
{
    private readonly IClinicService _clinicService;

    public ClinicsController(IClinicService clinicService)
    {
        _clinicService = clinicService;
    }

    public async Task<IActionResult> Index()
    {
        var clinics = await _clinicService.GetAllAsync();
        return View(clinics);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new ClinicFormDto());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ClinicFormDto model, WorkingDaysMask[]? selectedDays)
    {
        model.WorkingDays = CombineDays(selectedDays);
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _clinicService.CreateAsync(model);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(model);
        }

        TempData["Success"] = "Klinik başarıyla oluşturuldu.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var clinic = await _clinicService.GetByIdAsync(id);
        if (clinic is null)
        {
            return NotFound();
        }

        ViewBag.ClinicId = id;
        return View(new ClinicFormDto
        {
            Name = clinic.Name,
            Address = clinic.Address,
            Phone = clinic.Phone,
            Email = clinic.Email,
            OpeningTime = clinic.OpeningTime,
            ClosingTime = clinic.ClosingTime,
            WorkingDays = clinic.WorkingDays,
            IsActive = clinic.IsActive
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ClinicFormDto model, WorkingDaysMask[]? selectedDays)
    {
        model.WorkingDays = CombineDays(selectedDays);
        ViewBag.ClinicId = id;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _clinicService.UpdateAsync(id, model);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(model);
        }

        TempData["Success"] = "Klinik bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _clinicService.DeleteAsync(id);
        TempData[result.Success ? "Success" : "Error"] = result.Success
            ? "Klinik silindi."
            : result.Error;

        return RedirectToAction(nameof(Index));
    }

    private static WorkingDaysMask CombineDays(WorkingDaysMask[]? selectedDays)
    {
        if (selectedDays is null || selectedDays.Length == 0)
        {
            return WorkingDaysMask.None;
        }

        return selectedDays.Aggregate(WorkingDaysMask.None, (acc, day) => acc | day);
    }
}
