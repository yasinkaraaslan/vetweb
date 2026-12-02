using Microsoft.EntityFrameworkCore;
using VetWeb.Data;
using VetWeb.DTOs;
using VetWeb.Models;

namespace VetWeb.Services;

public class VaccinationService : IVaccinationService
{
    private readonly ApplicationDbContext _context;

    public VaccinationService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<(List<VaccinationDto> Items, bool Forbidden, bool NotFound)> GetAllAsync(
        int? petId,
        string userId,
        bool canViewAll)
    {
        if (petId.HasValue)
        {
            var pet = await _context.Pets.AsNoTracking().FirstOrDefaultAsync(p => p.Id == petId.Value);
            if (pet is null)
            {
                return ([], false, true);
            }

            if (!canViewAll && pet.OwnerId != userId)
            {
                return ([], true, false);
            }
        }

        var query = _context.VaccinationRecords.AsNoTracking().AsQueryable();

        if (petId.HasValue)
        {
            query = query.Where(v => v.PetId == petId.Value);
        }
        else if (!canViewAll)
        {
            query = query.Where(v => v.Pet!.OwnerId == userId);
        }

        var items = await ProjectToDto(query)
            .OrderByDescending(v => v.AdministeredDate)
            .ToListAsync();

        return (items, false, false);
    }

    public async Task<List<VaccinationDto>> GetScheduleByPetNameAsync(string petName, string userId, bool canViewAll)
    {
        var normalized = petName.Trim().ToLower();
        var query = _context.VaccinationRecords
            .AsNoTracking()
            .Where(v => v.Pet != null && v.Pet.Name.ToLower() == normalized);

        if (!canViewAll)
        {
            query = query.Where(v => v.Pet!.OwnerId == userId);
        }

        return await ProjectToDto(query)
            .OrderBy(v => v.NextDueDate ?? DateOnly.MaxValue)
            .ThenByDescending(v => v.AdministeredDate)
            .ToListAsync();
    }

    public async Task<VaccinationDto?> GetByIdAsync(int id)
    {
        return await ProjectToDto(_context.VaccinationRecords.AsNoTracking().Where(v => v.Id == id))
            .FirstOrDefaultAsync();
    }

    public async Task<(bool Success, string? Error, int? Id)> CreateAsync(VaccinationFormDto dto)
    {
        if (dto.NextDueDate.HasValue && dto.NextDueDate.Value < dto.AdministeredDate)
        {
            return (false, "Sonraki doz tarihi, aşının yapıldığı tarihten önce olamaz.", null);
        }

        if (!await _context.Pets.AnyAsync(p => p.Id == dto.PetId))
        {
            return (false, "Seçilen evcil hayvan bulunamadı.", null);
        }

        if (dto.VeterinarianId.HasValue && !await _context.Veterinarians.AnyAsync(v => v.Id == dto.VeterinarianId.Value))
        {
            return (false, "Seçilen veteriner hekim bulunamadı.", null);
        }

        var record = new VaccinationRecord
        {
            PetId = dto.PetId,
            VeterinarianId = dto.VeterinarianId,
            VaccineName = dto.VaccineName.Trim(),
            AdministeredDate = dto.AdministeredDate,
            NextDueDate = dto.NextDueDate,
            Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim()
        };

        _context.VaccinationRecords.Add(record);
        await _context.SaveChangesAsync();
        return (true, null, record.Id);
    }

    public async Task<(bool Success, string? Error)> UpdateAsync(int id, VaccinationFormDto dto)
    {
        if (dto.NextDueDate.HasValue && dto.NextDueDate.Value < dto.AdministeredDate)
        {
            return (false, "Sonraki doz tarihi, aşının yapıldığı tarihten önce olamaz.");
        }

        var record = await _context.VaccinationRecords.FindAsync(id);
        if (record is null)
        {
            return (false, "Aşı kaydı bulunamadı.");
        }

        record.PetId = dto.PetId;
        record.VeterinarianId = dto.VeterinarianId;
        record.VaccineName = dto.VaccineName.Trim();
        record.AdministeredDate = dto.AdministeredDate;
        record.NextDueDate = dto.NextDueDate;
        record.Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim();

        await _context.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Success, string? Error)> DeleteAsync(int id)
    {
        var record = await _context.VaccinationRecords.FindAsync(id);
        if (record is null)
        {
            return (false, "Aşı kaydı bulunamadı.");
        }

        _context.VaccinationRecords.Remove(record);
        await _context.SaveChangesAsync();
        return (true, null);
    }

    private static IQueryable<VaccinationDto> ProjectToDto(IQueryable<VaccinationRecord> query)
    {
        return query.Select(v => new VaccinationDto
        {
            Id = v.Id,
            PetId = v.PetId,
            PetName = v.Pet != null ? v.Pet.Name : string.Empty,
            VeterinarianId = v.VeterinarianId,
            VeterinarianName = v.Veterinarian != null && v.Veterinarian.User != null
                ? v.Veterinarian.User.FullName
                : null,
            VaccineName = v.VaccineName,
            AdministeredDate = v.AdministeredDate,
            NextDueDate = v.NextDueDate,
            Notes = v.Notes
        });
    }
}
