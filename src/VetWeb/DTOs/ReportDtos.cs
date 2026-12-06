namespace VetWeb.DTOs;

public class ServiceRevenueItemDto
{
    public int ServiceItemId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public string ClinicName { get; set; } = string.Empty;
    public int AppointmentCount { get; set; }
    public int CompletedCount { get; set; }
    public decimal TotalRevenue { get; set; }
}

public class RevenueReportDto
{
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public int TotalAppointments { get; set; }
    public int TotalCompleted { get; set; }
    public decimal TotalRevenue { get; set; }
    public List<ServiceRevenueItemDto> ByService { get; set; } = new();
}
