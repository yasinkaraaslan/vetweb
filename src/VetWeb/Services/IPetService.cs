using VetWeb.DTOs;

namespace VetWeb.Services;

public interface IPetService
{
    Task<List<PetDto>> GetAllAsync(string userId, bool canViewAll);
    Task<(PetDto? Pet, bool Forbidden)> GetByIdAsync(int id, string userId, bool canViewAll);
    Task<(bool Success, string? Error, int? Id)> CreateAsync(string ownerId, PetFormDto dto, string? photoPath);
    Task<(bool Success, bool Forbidden, string? Error)> UpdateAsync(int id, string userId, bool isAdmin, PetFormDto dto, string? newPhotoPath);
    Task<(bool Success, bool Forbidden, string? Error)> DeleteAsync(int id, string userId, bool isAdmin);
}
