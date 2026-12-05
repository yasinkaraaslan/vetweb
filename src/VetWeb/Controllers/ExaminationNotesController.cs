using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetWeb.DTOs;
using VetWeb.Models;
using VetWeb.Services;

namespace VetWeb.Controllers;

[Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Veteriner}")]
public class ExaminationNotesController : Controller
{
    private readonly IExaminationNoteService _examNoteService;

    public ExaminationNotesController(IExaminationNoteService examNoteService)
    {
        _examNoteService = examNoteService;
    }

    [HttpGet]
    public async Task<IActionResult> Upsert(int appointmentId)
    {
        var (note, forbidden, notFound) = await _examNoteService.GetByAppointmentIdAsync(
            appointmentId,
            GetCurrentUserId(),
            User.IsInRole(RoleNames.Admin));

        if (forbidden)
        {
            return Forbid();
        }

        if (notFound)
        {
            return NotFound();
        }

        ViewBag.AppointmentId = appointmentId;
        var model = note is null
            ? new ExaminationNoteFormDto()
            : new ExaminationNoteFormDto
            {
                Diagnosis = note.Diagnosis,
                Treatment = note.Treatment,
                Prescription = note.Prescription,
                Notes = note.Notes
            };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Upsert(int appointmentId, ExaminationNoteFormDto model)
    {
        ViewBag.AppointmentId = appointmentId;
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _examNoteService.UpsertForAppointmentAsync(
            appointmentId,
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
            return View(model);
        }

        TempData["Success"] = "Muayene notu kaydedildi.";
        return RedirectToAction("Details", "Appointments", new { id = appointmentId });
    }

    private string GetCurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
}
