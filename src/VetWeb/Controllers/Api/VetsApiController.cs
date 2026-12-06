using Microsoft.AspNetCore.Mvc;
using VetWeb.DTOs;
using VetWeb.Services;

namespace VetWeb.Controllers.Api;

[ApiController]
[Route("api/vets")]
public class VetsApiController : ControllerBase
{
    private readonly IVeterinarianService _vetService;
    private readonly IAppointmentService _appointmentService;

    public VetsApiController(IVeterinarianService vetService, IAppointmentService appointmentService)
    {
        _vetService = vetService;
        _appointmentService = appointmentService;
    }

    [HttpGet]
    public async Task<ActionResult<List<VeterinarianDto>>> GetAll([FromQuery] int? clinicId, [FromQuery] int? specialtyId)
    {
        var vets = await _vetService.GetAllAsync(clinicId, specialtyId);
        return Ok(vets);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<VeterinarianDto>> GetById(int id)
    {
        var vet = await _vetService.GetByIdAsync(id);
        return vet is null ? NotFound(new { error = "Veteriner hekim bulunamadı." }) : Ok(vet);
    }

    [HttpGet("available")]
    public async Task<ActionResult<List<AvailableSlotDto>>> GetAvailable(
        [FromQuery] int serviceId,
        [FromQuery] DateOnly date,
        [FromQuery] int? veterinarianId = null)
    {
        if (serviceId <= 0)
        {
            return BadRequest(new { error = "Geçerli bir serviceId parametresi gereklidir." });
        }

        if (date == default)
        {
            return BadRequest(new { error = "Geçerli bir date (YYYY-MM-DD) parametresi gereklidir." });
        }

        var slots = await _appointmentService.GetAvailableSlotsAsync(serviceId, date, veterinarianId);
        return Ok(slots);
    }
}
