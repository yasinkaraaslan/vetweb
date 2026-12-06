using Microsoft.EntityFrameworkCore;
using VetWeb.Data;
using VetWeb.DTOs;
using VetWeb.Models;

namespace VetWeb.Services;

public class ReportService : IReportService
{
    private readonly ApplicationDbContext _context;

    public ReportService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<RevenueReportDto> GetRevenueByServiceAsync(DateOnly? from = null, DateOnly? to = null)
    {
        var query = _context.Appointments
            .AsNoTracking()
            .Where(a => a.Status != AppointmentStatus.Rejected && a.Status != AppointmentStatus.Cancelled);

        if (from.HasValue)
        {
            var fromDateTime = from.Value.ToDateTime(TimeOnly.MinValue);
            query = query.Where(a => a.StartTime >= fromDateTime);
        }

        if (to.HasValue)
        {
            var toExclusive = to.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            query = query.Where(a => a.StartTime < toExclusive);
        }

        var rows = await query
            .Select(a => new
            {
                a.ServiceItemId,
                ServiceName = a.ServiceItem != null ? a.ServiceItem.Name : string.Empty,
                ClinicName = a.Clinic != null ? a.Clinic.Name : string.Empty,
                a.Status,
                a.PriceSnapshot
            })
            .ToListAsync();

        var byService = rows
            .GroupBy(r => new { r.ServiceItemId, r.ServiceName, r.ClinicName })
            .Select(g => new ServiceRevenueItemDto
            {
                ServiceItemId = g.Key.ServiceItemId,
                ServiceName = g.Key.ServiceName,
                ClinicName = g.Key.ClinicName,
                AppointmentCount = g.Count(),
                CompletedCount = g.Count(x => x.Status == AppointmentStatus.Completed),
                TotalRevenue = g
                    .Where(x => x.Status == AppointmentStatus.Approved || x.Status == AppointmentStatus.Completed)
                    .Sum(x => x.PriceSnapshot)
            })
            .OrderByDescending(x => x.TotalRevenue)
            .ThenBy(x => x.ServiceName)
            .ToList();

        return new RevenueReportDto
        {
            From = from,
            To = to,
            TotalAppointments = byService.Sum(x => x.AppointmentCount),
            TotalCompleted = byService.Sum(x => x.CompletedCount),
            TotalRevenue = byService.Sum(x => x.TotalRevenue),
            ByService = byService
        };
    }
}
