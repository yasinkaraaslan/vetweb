using VetWeb.DTOs;
using VetWeb.Models;

namespace VetWeb.Services;

public interface IAppointmentService
{
    Task<List<AvailableSlotDto>> GetAvailableSlotsAsync(int serviceItemId, DateOnly date, int? veterinarianId = null);
    Task<List<AppointmentDto>> GetForUserAsync(string userId, bool isAdmin, bool isVet, AppointmentStatus? status = null);
    Task<(AppointmentDto? Appointment, bool Forbidden)> GetByIdAsync(int id, string userId, bool isAdmin);
    Task<(bool Success, bool Forbidden, string? Error, int? Id)> CreateAsync(string userId, bool isAdmin, AppointmentCreateDto dto);
    Task<(bool Success, bool Forbidden, string? Error)> ApproveAsync(int id, string userId, bool isAdmin, string? notes = null);
    Task<(bool Success, bool Forbidden, string? Error)> RejectAsync(int id, string userId, bool isAdmin, string? reason = null);
    Task<(bool Success, bool Forbidden, string? Error)> CompleteAsync(int id, string userId, bool isAdmin);
    Task<(bool Success, bool Forbidden, string? Error)> CancelAsync(int id, string userId, bool isAdmin);
    Task<(bool Success, string? Error)> DeleteAsync(int id);
}
