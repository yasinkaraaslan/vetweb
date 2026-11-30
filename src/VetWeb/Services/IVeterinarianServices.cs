using VetWeb.DTOs;

namespace VetWeb.Services;

public interface ISpecialtyService
{
    Task<List<SpecialtyDto>> GetAllAsync();
    Task<SpecialtyDto?> GetByIdAsync(int id);
    Task<(bool Success, string? Error, int? Id)> CreateAsync(SpecialtyFormDto dto);
    Task<(bool Success, string? Error)> UpdateAsync(int id, SpecialtyFormDto dto);
    Task<(bool Success, string? Error)> DeleteAsync(int id);
}

public interface IVeterinarianService
{
    Task<List<VeterinarianDto>> GetAllAsync(int? clinicId = null, int? specialtyId = null);
    Task<VeterinarianDto?> GetByIdAsync(int id);
    Task<VeterinarianDto?> GetByUserIdAsync(string userId);
    Task<(bool Success, string? Error, int? Id)> CreateAsync(VeterinarianCreateDto dto);
    Task<(bool Success, string? Error)> UpdateAsync(int id, VeterinarianEditDto dto);
    Task<(bool Success, string? Error)> DeleteAsync(int id);
    Task<(bool Success, string? Error)> AddAvailabilityAsync(int veterinarianId, VetAvailabilityFormDto dto);
    Task<(bool Success, string? Error)> DeleteAvailabilityAsync(int veterinarianId, int availabilityId);
}
