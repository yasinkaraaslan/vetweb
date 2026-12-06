using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetWeb.DTOs;
using VetWeb.Models;
using VetWeb.Services;

namespace VetWeb.Controllers.Api;

[ApiController]
[Route("api/reports")]
[Authorize(Roles = RoleNames.Admin)]
public class ReportsApiController : ControllerBase
{
    private readonly IReportService _reportService;

    public ReportsApiController(IReportService reportService)
    {
        _reportService = reportService;
    }

    [HttpGet("revenue-by-service")]
    public async Task<ActionResult<RevenueReportDto>> GetRevenueByService(
        [FromQuery] DateOnly? from = null,
        [FromQuery] DateOnly? to = null)
    {
        if (from.HasValue && to.HasValue && to.Value < from.Value)
        {
            return BadRequest(new { error = "Bitiş tarihi başlangıç tarihinden önce olamaz." });
        }

        var report = await _reportService.GetRevenueByServiceAsync(from, to);
        return Ok(report);
    }
}
