using Microsoft.EntityFrameworkCore;
using VetWeb.Data;
using VetWeb.DTOs;
using VetWeb.Models;

namespace VetWeb.Services;

public class PetService : IPetService
{
    private readonly ApplicationDbContext _context;

    public PetService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<PetDto>> GetAllAsync(string userId, bool canViewAll)
    {
        var query = _context.Pets.AsNoTracking().AsQueryable();
        if (!canViewAll)
        {
            query = query.Where(p => p.OwnerId == userId);
        }

        return await query
            .OrderBy(p => p.Name)
            .Select(p => new PetDto
            {
                Id = p.Id,
                OwnerId = p.OwnerId,
                OwnerName = p.Owner != null ? p.Owner.FullName : string.Empty,
                Name = p.Name,
                Species = p.Species,
                Breed = p.Breed,
                BirthDate = p.BirthDate,
                WeightKg = p.WeightKg,
                PhotoPath = p.PhotoPath,
                Notes = p.Notes,
                VaccinationCount = p.VaccinationRecords.Count
            })
            .ToListAsync();
    }

    public async Task<(PetDto? Pet, bool Forbidden)> GetByIdAsync(int id, string userId, bool canViewAll)
    {
        var pet = await _context.Pets
            .AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new PetDto
            {
                Id = p.Id,
                OwnerId = p.OwnerId,
                OwnerName = p.Owner != null ? p.Owner.FullName : string.Empty,
                Name = p.Name,
                Species = p.Species,
                Breed = p.Breed,
                BirthDate = p.BirthDate,
                WeightKg = p.WeightKg,
                PhotoPath = p.PhotoPath,
                Notes = p.Notes,
                VaccinationCount = p.VaccinationRecords.Count
            })
            .FirstOrDefaultAsync();

        if (pet is null)
        {
            return (null, false);
        }

        if (!canViewAll && pet.OwnerId != userId)
        {
            return (null, true);
        }

        return (pet, false);
    }

    public async Task<(bool Success, string? Error, int? Id)> CreateAsync(string ownerId, PetFormDto dto, string? photoPath)
    {
        if (dto.BirthDate.HasValue && dto.BirthDate.Value > DateOnly.FromDateTime(DateTime.Today))
        {
            return (false, "Doğum tarihi bugünden ileri bir tarih olamaz.", null);
        }

        var pet = new Pet
        {
            OwnerId = ownerId,
            Name = dto.Name.Trim(),
            Species = dto.Species.Trim(),
            Breed = string.IsNullOrWhiteSpace(dto.Breed) ? null : dto.Breed.Trim(),
            BirthDate = dto.BirthDate,
            WeightKg = dto.WeightKg,
            PhotoPath = photoPath,
            Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim()
        };

        _context.Pets.Add(pet);
        await _context.SaveChangesAsync();
        return (true, null, pet.Id);
    }

    public async Task<(bool Success, bool Forbidden, string? Error)> UpdateAsync(
        int id,
        string userId,
        bool isAdmin,
        PetFormDto dto,
        string? newPhotoPath)
    {
        if (dto.BirthDate.HasValue && dto.BirthDate.Value > DateOnly.FromDateTime(DateTime.Today))
        {
            return (false, false, "Doğum tarihi bugünden ileri bir tarih olamaz.");
        }

        var pet = await _context.Pets.FindAsync(id);
        if (pet is null)
        {
            return (false, false, "Evcil hayvan bulunamadı.");
        }

        if (!isAdmin && pet.OwnerId != userId)
        {
            return (false, true, "Bu evcil hayvanı düzenleme yetkiniz yok.");
        }

        pet.Name = dto.Name.Trim();
        pet.Species = dto.Species.Trim();
        pet.Breed = string.IsNullOrWhiteSpace(dto.Breed) ? null : dto.Breed.Trim();
        pet.BirthDate = dto.BirthDate;
        pet.WeightKg = dto.WeightKg;
        pet.Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim();

        if (!string.IsNullOrEmpty(newPhotoPath))
        {
            pet.PhotoPath = newPhotoPath;
        }

        await _context.SaveChangesAsync();
        return (true, false, null);
    }

    public async Task<(bool Success, bool Forbidden, string? Error)> DeleteAsync(int id, string userId, bool isAdmin)
    {
        var pet = await _context.Pets.FindAsync(id);
        if (pet is null)
        {
            return (false, false, "Evcil hayvan bulunamadı.");
        }

        if (!isAdmin && pet.OwnerId != userId)
        {
            return (false, true, "Bu evcil hayvanı silme yetkiniz yok.");
        }

        if (await _context.Appointments.AnyAsync(a => a.PetId == id))
        {
            return (false, false, "Bu evcil hayvana ait randevu kayıtları bulunduğu için silinemez.");
        }

        _context.Pets.Remove(pet);
        await _context.SaveChangesAsync();
        return (true, false, null);
    }
}
