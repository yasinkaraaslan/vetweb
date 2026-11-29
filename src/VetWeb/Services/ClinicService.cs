using Microsoft.EntityFrameworkCore;
using VetWeb.Data;
using VetWeb.DTOs;
using VetWeb.Models;

namespace VetWeb.Services;

public class ClinicService : IClinicService
{
    private readonly ApplicationDbContext _context;

    public ClinicService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<ClinicDto>> GetAllAsync()
    {
        return await _context.Clinics
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new ClinicDto
            {
                Id = c.Id,
                Name = c.Name,
                Address = c.Address,
                Phone = c.Phone,
                Email = c.Email,
                OpeningTime = c.OpeningTime,
                ClosingTime = c.ClosingTime,
                WorkingDays = c.WorkingDays,
                IsActive = c.IsActive,
                ServiceCount = c.Services.Count
            })
            .ToListAsync();
    }

    public async Task<ClinicDto?> GetByIdAsync(int id)
    {
        return await _context.Clinics
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new ClinicDto
            {
                Id = c.Id,
                Name = c.Name,
                Address = c.Address,
                Phone = c.Phone,
                Email = c.Email,
                OpeningTime = c.OpeningTime,
                ClosingTime = c.ClosingTime,
                WorkingDays = c.WorkingDays,
                IsActive = c.IsActive,
                ServiceCount = c.Services.Count
            })
            .FirstOrDefaultAsync();
    }

    public async Task<(bool Success, string? Error, int? Id)> CreateAsync(ClinicFormDto dto)
    {
        if (dto.ClosingTime <= dto.OpeningTime)
        {
            return (false, "Kapanış saati açılış saatinden sonra olmalıdır.", null);
        }

        var clinic = new Clinic
        {
            Name = dto.Name.Trim(),
            Address = dto.Address.Trim(),
            Phone = dto.Phone.Trim(),
            Email = string.IsNullOrWhiteSpace(dto.Email) ? null : dto.Email.Trim(),
            OpeningTime = dto.OpeningTime,
            ClosingTime = dto.ClosingTime,
            WorkingDays = dto.WorkingDays,
            IsActive = dto.IsActive
        };

        _context.Clinics.Add(clinic);
        await _context.SaveChangesAsync();
        return (true, null, clinic.Id);
    }

    public async Task<(bool Success, string? Error)> UpdateAsync(int id, ClinicFormDto dto)
    {
        if (dto.ClosingTime <= dto.OpeningTime)
        {
            return (false, "Kapanış saati açılış saatinden sonra olmalıdır.");
        }

        var clinic = await _context.Clinics.FindAsync(id);
        if (clinic is null)
        {
            return (false, "Klinik bulunamadı.");
        }

        clinic.Name = dto.Name.Trim();
        clinic.Address = dto.Address.Trim();
        clinic.Phone = dto.Phone.Trim();
        clinic.Email = string.IsNullOrWhiteSpace(dto.Email) ? null : dto.Email.Trim();
        clinic.OpeningTime = dto.OpeningTime;
        clinic.ClosingTime = dto.ClosingTime;
        clinic.WorkingDays = dto.WorkingDays;
        clinic.IsActive = dto.IsActive;

        await _context.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Success, string? Error)> DeleteAsync(int id)
    {
        var clinic = await _context.Clinics.FindAsync(id);
        if (clinic is null)
        {
            return (false, "Klinik bulunamadı.");
        }

        var hasRelations = await _context.Veterinarians.AnyAsync(v => v.ClinicId == id)
            || await _context.Appointments.AnyAsync(a => a.ClinicId == id);
        if (hasRelations)
        {
            return (false, "Bu kliniğe bağlı veteriner veya randevu bulunduğu için silinemez. Bunun yerine pasif yapabilirsiniz.");
        }

        _context.Clinics.Remove(clinic);
        await _context.SaveChangesAsync();
        return (true, null);
    }
}
