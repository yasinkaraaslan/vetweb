using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetWeb.Data;
using VetWeb.Models;

namespace VetWeb.Controllers;

[Authorize(Roles = RoleNames.Admin)]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _context;

    public AdminController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.ClinicCount = await _context.Clinics.CountAsync();
        ViewBag.ServiceCount = await _context.ServiceItems.CountAsync();
        ViewBag.VeterinarianCount = await _context.Veterinarians.CountAsync();
        ViewBag.PetCount = await _context.Pets.CountAsync();
        ViewBag.AppointmentCount = await _context.Appointments.CountAsync();
        return View();
    }
}
