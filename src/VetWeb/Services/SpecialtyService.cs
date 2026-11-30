using Microsoft.EntityFrameworkCore;
using VetWeb.Data;
using VetWeb.DTOs;
using VetWeb.Models;

namespace VetWeb.Services;

public class SpecialtyService : ISpecialtyService
{
    private readonly ApplicationDbContext _context;

    public SpecialtyService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<SpecialtyDto>> GetAllAsync()
    {
        return await _context.Specialties
            .AsNoTracking()
            .OrderBy(s => s.Name)
            .Select(s => new SpecialtyDto
            {
                Id = s.Id,
                Name = s.Name,
                Description = s.Description,
                VeterinarianCount = s.VeterinarianSpecialties.Count
            })
            .ToListAsync();
    }

    public async Task<SpecialtyDto?> GetByIdAsync(int id)
    {
        return await _context.Specialties
            .AsNoTracking()
            .Where(s => s.Id == id)
            .Select(s => new SpecialtyDto
            {
                Id = s.Id,
                Name = s.Name,
                Description = s.Description,
                VeterinarianCount = s.VeterinarianSpecialties.Count
            })
            .FirstOrDefaultAsync();
    }

    public async Task<(bool Success, string? Error, int? Id)> CreateAsync(SpecialtyFormDto dto)
    {
        var name = dto.Name.Trim();
        if (await _context.Specialties.AnyAsync(s => s.Name == name))
        {
            return (false, "Bu uzmanlık alanı zaten kayıtlı.", null);
        }

        var specialty = new Specialty
        {
            Name = name,
            Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim()
        };

        _context.Specialties.Add(specialty);
        await _context.SaveChangesAsync();
        return (true, null, specialty.Id);
    }

    public async Task<(bool Success, string? Error)> UpdateAsync(int id, SpecialtyFormDto dto)
    {
        var specialty = await _context.Specialties.FindAsync(id);
        if (specialty is null)
        {
            return (false, "Uzmanlık alanı bulunamadı.");
        }

        var name = dto.Name.Trim();
        if (await _context.Specialties.AnyAsync(s => s.Name == name && s.Id != id))
        {
            return (false, "Bu isimde başka bir uzmanlık alanı zaten mevcut.");
        }

        specialty.Name = name;
        specialty.Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();
        await _context.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Success, string? Error)> DeleteAsync(int id)
    {
        var specialty = await _context.Specialties.FindAsync(id);
        if (specialty is null)
        {
            return (false, "Uzmanlık alanı bulunamadı.");
        }

        _context.Specialties.Remove(specialty);
        await _context.SaveChangesAsync();
        return (true, null);
    }
}
