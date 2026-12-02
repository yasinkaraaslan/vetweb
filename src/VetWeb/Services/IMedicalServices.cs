using VetWeb.DTOs;

namespace VetWeb.Services;

public interface IVaccinationService
{
    Task<(List<VaccinationDto> Items, bool Forbidden, bool NotFound)> GetAllAsync(int? petId, string userId, bool canViewAll);
    Task<List<VaccinationDto>> GetScheduleByPetNameAsync(string petName, string userId, bool canViewAll);
    Task<VaccinationDto?> GetByIdAsync(int id);
    Task<(bool Success, string? Error, int? Id)> CreateAsync(VaccinationFormDto dto);
    Task<(bool Success, string? Error)> UpdateAsync(int id, VaccinationFormDto dto);
    Task<(bool Success, string? Error)> DeleteAsync(int id);
}

public interface IExaminationNoteService
{
    Task<(List<ExaminationNoteDto> Items, bool Forbidden, bool NotFound)> GetByPetIdAsync(int petId, string userId, bool canViewAll);
    Task<(ExaminationNoteDto? Note, bool Forbidden, bool NotFound)> GetByAppointmentIdAsync(int appointmentId, string userId, bool isAdmin);
    Task<(bool Success, bool Forbidden, string? Error)> UpsertForAppointmentAsync(
        int appointmentId,
        string userId,
        bool isAdmin,
        ExaminationNoteFormDto dto);
}
