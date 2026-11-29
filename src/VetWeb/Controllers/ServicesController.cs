using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetWeb.DTOs;
using VetWeb.Models;
using VetWeb.Services;

namespace VetWeb.Controllers;

[Authorize(Roles = RoleNames.Admin)]
public class ServicesController : Controller
{
    private readonly IServiceCatalogService _serviceCatalog;
    private readonly IClinicService _clinicService;

    public ServicesController(IServiceCatalogService serviceCatalog, IClinicService clinicService)
    {
        _serviceCatalog = serviceCatalog;
        _clinicService = clinicService;
    }

    public async Task<IActionResult> Index(int? clinicId)
    {
        await PopulateClinicsDropdownAsync(clinicId);
        ViewBag.SelectedClinicId = clinicId;

        var items = await _serviceCatalog.GetAllAsync(clinicId);
        return View(items);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await PopulateClinicsDropdownAsync();
        return View(new ServiceItemFormDto());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ServiceItemFormDto model)
    {
        if (!ModelState.IsValid)
        {
            await PopulateClinicsDropdownAsync(model.ClinicId);
            return View(model);
        }

        var result = await _serviceCatalog.CreateAsync(model);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            await PopulateClinicsDropdownAsync(model.ClinicId);
            return View(model);
        }

        TempData["Success"] = "Hizmet başarıyla oluşturuldu.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var item = await _serviceCatalog.GetByIdAsync(id);
        if (item is null)
        {
            return NotFound();
        }

        ViewBag.ServiceId = id;
        await PopulateClinicsDropdownAsync(item.ClinicId);

        return View(new ServiceItemFormDto
        {
            ClinicId = item.ClinicId,
            Name = item.Name,
            Description = item.Description,
            DurationMinutes = item.DurationMinutes,
            Price = item.Price,
            IsActive = item.IsActive
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ServiceItemFormDto model)
    {
        ViewBag.ServiceId = id;
        if (!ModelState.IsValid)
        {
            await PopulateClinicsDropdownAsync(model.ClinicId);
            return View(model);
        }

        var result = await _serviceCatalog.UpdateAsync(id, model);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            await PopulateClinicsDropdownAsync(model.ClinicId);
            return View(model);
        }

        TempData["Success"] = "Hizmet bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _serviceCatalog.DeleteAsync(id);
        TempData[result.Success ? "Success" : "Error"] = result.Success
            ? "Hizmet silindi."
            : result.Error;

        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateClinicsDropdownAsync(int? selectedId = null)
    {
        var clinics = await _clinicService.GetAllAsync();
        ViewBag.Clinics = new SelectList(clinics, nameof(ClinicDto.Id), nameof(ClinicDto.Name), selectedId);
    }
}
