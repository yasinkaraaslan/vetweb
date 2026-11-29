using VetWeb.DTOs;

namespace VetWeb.Services;

public interface IClinicService
{
    Task<List<ClinicDto>> GetAllAsync();
    Task<ClinicDto?> GetByIdAsync(int id);
    Task<(bool Success, string? Error, int? Id)> CreateAsync(ClinicFormDto dto);
    Task<(bool Success, string? Error)> UpdateAsync(int id, ClinicFormDto dto);
    Task<(bool Success, string? Error)> DeleteAsync(int id);
}

public interface IServiceCatalogService
{
    Task<List<ServiceItemDto>> GetAllAsync(int? clinicId = null);
    Task<ServiceItemDto?> GetByIdAsync(int id);
    Task<(bool Success, string? Error, int? Id)> CreateAsync(ServiceItemFormDto dto);
    Task<(bool Success, string? Error)> UpdateAsync(int id, ServiceItemFormDto dto);
    Task<(bool Success, string? Error)> DeleteAsync(int id);
}
