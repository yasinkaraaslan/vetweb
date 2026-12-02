using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetWeb.DTOs;
using VetWeb.Models;
using VetWeb.Services;

namespace VetWeb.Controllers;

[Authorize]
public class PetsController : Controller
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp"
    };
    private const long MaxPhotoBytes = 2 * 1024 * 1024;

    private readonly IPetService _petService;
    private readonly IVaccinationService _vaccinationService;
    private readonly IExaminationNoteService _examNoteService;
    private readonly IWebHostEnvironment _env;

    public PetsController(
        IPetService petService,
        IVaccinationService vaccinationService,
        IExaminationNoteService examNoteService,
        IWebHostEnvironment env)
    {
        _petService = petService;
        _vaccinationService = vaccinationService;
        _examNoteService = examNoteService;
        _env = env;
    }

    public async Task<IActionResult> Index()
    {
        var userId = GetCurrentUserId();
        var canViewAll = IsAdminOrVet();
        ViewBag.CanViewAll = canViewAll;

        var pets = await _petService.GetAllAsync(userId, canViewAll);
        return View(pets);
    }

    public async Task<IActionResult> Details(int id)
    {
        var userId = GetCurrentUserId();
        var canViewAll = IsAdminOrVet();

        var (pet, forbidden) = await _petService.GetByIdAsync(id, userId, canViewAll);
        if (forbidden)
        {
            return Forbid();
        }

        if (pet is null)
        {
            return NotFound();
        }

        var (vaccinations, _, _) = await _vaccinationService.GetAllAsync(id, userId, canViewAll);
        var (examNotes, _, _) = await _examNoteService.GetByPetIdAsync(id, userId, canViewAll);

        ViewBag.CanEdit = User.IsInRole(RoleNames.Admin) || pet.OwnerId == userId;
        ViewBag.CanManageMedical = canViewAll;
        ViewBag.Vaccinations = vaccinations;
        ViewBag.ExaminationNotes = examNotes;
        return View(pet);
    }

    [Authorize(Roles = $"{RoleNames.Uye},{RoleNames.Admin}")]
    [HttpGet]
    public IActionResult Create()
    {
        return View(new PetFormDto());
    }

    [Authorize(Roles = $"{RoleNames.Uye},{RoleNames.Admin}")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PetFormDto model, IFormFile? photo)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var (photoPath, uploadError) = await SavePhotoAsync(photo);
        if (uploadError is not null)
        {
            ModelState.AddModelError(string.Empty, uploadError);
            return View(model);
        }

        var result = await _petService.CreateAsync(GetCurrentUserId(), model, photoPath);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(model);
        }

        TempData["Success"] = "Evcil hayvan kaydı oluşturuldu.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = $"{RoleNames.Uye},{RoleNames.Admin}")]
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var (pet, forbidden) = await _petService.GetByIdAsync(id, GetCurrentUserId(), User.IsInRole(RoleNames.Admin));
        if (forbidden)
        {
            return Forbid();
        }

        if (pet is null)
        {
            return NotFound();
        }

        ViewBag.PetId = id;
        return View(new PetFormDto
        {
            Name = pet.Name,
            Species = pet.Species,
            Breed = pet.Breed,
            BirthDate = pet.BirthDate,
            WeightKg = pet.WeightKg,
            Notes = pet.Notes,
            ExistingPhotoPath = pet.PhotoPath
        });
    }

    [Authorize(Roles = $"{RoleNames.Uye},{RoleNames.Admin}")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, PetFormDto model, IFormFile? photo)
    {
        ViewBag.PetId = id;
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var (photoPath, uploadError) = await SavePhotoAsync(photo);
        if (uploadError is not null)
        {
            ModelState.AddModelError(string.Empty, uploadError);
            return View(model);
        }

        var result = await _petService.UpdateAsync(id, GetCurrentUserId(), User.IsInRole(RoleNames.Admin), model, photoPath);
        if (result.Forbidden)
        {
            return Forbid();
        }

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(model);
        }

        TempData["Success"] = "Evcil hayvan bilgileri güncellendi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = $"{RoleNames.Uye},{RoleNames.Admin}")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _petService.DeleteAsync(id, GetCurrentUserId(), User.IsInRole(RoleNames.Admin));
        if (result.Forbidden)
        {
            return Forbid();
        }

        TempData[result.Success ? "Success" : "Error"] = result.Success
            ? "Evcil hayvan kaydı silindi."
            : result.Error;

        return RedirectToAction(nameof(Index));
    }

    private string GetCurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    private bool IsAdminOrVet() => User.IsInRole(RoleNames.Admin) || User.IsInRole(RoleNames.Veteriner);

    private async Task<(string? Path, string? Error)> SavePhotoAsync(IFormFile? photo)
    {
        if (photo is null || photo.Length == 0)
        {
            return (null, null);
        }

        if (photo.Length > MaxPhotoBytes)
        {
            return (null, "Fotoğraf boyutu en fazla 2 MB olabilir.");
        }

        var ext = Path.GetExtension(photo.FileName);
        if (string.IsNullOrEmpty(ext) || !AllowedExtensions.Contains(ext))
        {
            return (null, "Yalnızca .jpg, .jpeg, .png veya .webp dosyaları yüklenebilir.");
        }

        var uploadsDir = Path.Combine(_env.WebRootPath, "uploads", "pets");
        Directory.CreateDirectory(uploadsDir);

        var fileName = $"{Guid.NewGuid():N}{ext.ToLowerInvariant()}";
        var fullPath = Path.Combine(uploadsDir, fileName);

        await using var stream = System.IO.File.Create(fullPath);
        await photo.CopyToAsync(stream);

        return ($"/uploads/pets/{fileName}", null);
    }
}
