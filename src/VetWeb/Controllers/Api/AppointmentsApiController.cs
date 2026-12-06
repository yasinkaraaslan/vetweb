using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetWeb.DTOs;
using VetWeb.Models;
using VetWeb.Services;

namespace VetWeb.Controllers.Api;

[ApiController]
[Route("api/appointments")]
[Authorize]
public class AppointmentsApiController : ControllerBase
{
    private readonly IAppointmentService _appointmentService;

    public AppointmentsApiController(IAppointmentService appointmentService)
    {
        _appointmentService = appointmentService;
    }

    [HttpGet]
    public async Task<ActionResult<List<AppointmentDto>>> GetAll([FromQuery] AppointmentStatus? status = null)
    {
        var items = await _appointmentService.GetForUserAsync(
            GetCurrentUserId(),
            User.IsInRole(RoleNames.Admin),
            User.IsInRole(RoleNames.Veteriner),
            status);

        return Ok(items);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<AppointmentDto>> GetById(int id)
    {
        var (appointment, forbidden) = await _appointmentService.GetByIdAsync(
            id,
            GetCurrentUserId(),
            User.IsInRole(RoleNames.Admin));

        if (forbidden)
        {
            return Forbid();
        }

        return appointment is null
            ? NotFound(new { error = "Randevu bulunamadı." })
            : Ok(appointment);
    }

    [HttpPost]
    [Authorize(Roles = $"{RoleNames.Uye},{RoleNames.Admin}")]
    public async Task<ActionResult<AppointmentDto>> Create([FromBody] AppointmentCreateDto dto)
    {
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole(RoleNames.Admin);

        var result = await _appointmentService.CreateAsync(userId, isAdmin, dto);
        if (result.Forbidden)
        {
            return Forbid();
        }

        if (!result.Success || !result.Id.HasValue)
        {
            return BadRequest(new { error = result.Error });
        }

        var (created, _) = await _appointmentService.GetByIdAsync(result.Id.Value, userId, isAdmin);
        return CreatedAtAction(nameof(GetById), new { id = result.Id.Value }, created);
    }

    private string GetCurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
}
