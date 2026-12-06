using VetWeb.DTOs;

namespace VetWeb.Services;

public interface IReportService
{
    Task<RevenueReportDto> GetRevenueByServiceAsync(DateOnly? from = null, DateOnly? to = null);
}
