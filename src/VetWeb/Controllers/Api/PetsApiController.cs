using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetWeb.DTOs;
using VetWeb.Models;
using VetWeb.Services;

namespace VetWeb.Controllers.Api;

[ApiController]
[Route("api/pets")]
[Authorize]
public class PetsApiController : ControllerBase
{
    private readonly IVaccinationService _vaccinationService;

    public PetsApiController(IVaccinationService vaccinationService)
    {
        _vaccinationService = vaccinationService;
    }

    [HttpGet("{id:int}/vaccinations")]
    public async Task<ActionResult<List<VaccinationDto>>> GetVaccinations(int id, [FromQuery] bool onlyUpcoming = false)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var canViewAll = User.IsInRole(RoleNames.Admin) || User.IsInRole(RoleNames.Veteriner);

        var (items, forbidden, notFound) = await _vaccinationService.GetAllAsync(id, userId, canViewAll);
        if (forbidden)
        {
            return Forbid();
        }

        if (notFound)
        {
            return NotFound(new { error = "Evcil hayvan bulunamadı." });
        }

        if (onlyUpcoming)
        {
            items = items.Where(v => v.IsUpcoming).OrderBy(v => v.NextDueDate).ToList();
        }

        return Ok(items);
    }
}
