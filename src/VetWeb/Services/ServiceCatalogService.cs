using Microsoft.EntityFrameworkCore;
using VetWeb.Data;
using VetWeb.DTOs;
using VetWeb.Models;

namespace VetWeb.Services;

public class ServiceCatalogService : IServiceCatalogService
{
    private readonly ApplicationDbContext _context;

    public ServiceCatalogService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<ServiceItemDto>> GetAllAsync(int? clinicId = null)
    {
        var query = _context.ServiceItems.AsNoTracking().AsQueryable();

        if (clinicId.HasValue)
        {
            query = query.Where(s => s.ClinicId == clinicId.Value);
        }

        return await query
            .OrderBy(s => s.Clinic!.Name)
            .ThenBy(s => s.Name)
            .Select(s => new ServiceItemDto
            {
                Id = s.Id,
                ClinicId = s.ClinicId,
                ClinicName = s.Clinic!.Name,
                Name = s.Name,
                Description = s.Description,
                DurationMinutes = s.DurationMinutes,
                Price = s.Price,
                IsActive = s.IsActive
            })
            .ToListAsync();
    }

    public async Task<ServiceItemDto?> GetByIdAsync(int id)
    {
        return await _context.ServiceItems
            .AsNoTracking()
            .Where(s => s.Id == id)
            .Select(s => new ServiceItemDto
            {
                Id = s.Id,
                ClinicId = s.ClinicId,
                ClinicName = s.Clinic!.Name,
                Name = s.Name,
                Description = s.Description,
                DurationMinutes = s.DurationMinutes,
                Price = s.Price,
                IsActive = s.IsActive
            })
            .FirstOrDefaultAsync();
    }

    public async Task<(bool Success, string? Error, int? Id)> CreateAsync(ServiceItemFormDto dto)
    {
        if (!await _context.Clinics.AnyAsync(c => c.Id == dto.ClinicId))
        {
            return (false, "Seçilen klinik bulunamadı.", null);
        }

        var item = new ServiceItem
        {
            ClinicId = dto.ClinicId,
            Name = dto.Name.Trim(),
            Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim(),
            DurationMinutes = dto.DurationMinutes,
            Price = dto.Price,
            IsActive = dto.IsActive
        };

        _context.ServiceItems.Add(item);
        await _context.SaveChangesAsync();
        return (true, null, item.Id);
    }

    public async Task<(bool Success, string? Error)> UpdateAsync(int id, ServiceItemFormDto dto)
    {
        var item = await _context.ServiceItems.FindAsync(id);
        if (item is null)
        {
            return (false, "Hizmet bulunamadı.");
        }

        if (!await _context.Clinics.AnyAsync(c => c.Id == dto.ClinicId))
        {
            return (false, "Seçilen klinik bulunamadı.");
        }

        item.ClinicId = dto.ClinicId;
        item.Name = dto.Name.Trim();
        item.Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();
        item.DurationMinutes = dto.DurationMinutes;
        item.Price = dto.Price;
        item.IsActive = dto.IsActive;

        await _context.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Success, string? Error)> DeleteAsync(int id)
    {
        var item = await _context.ServiceItems.FindAsync(id);
        if (item is null)
        {
            return (false, "Hizmet bulunamadı.");
        }

        var hasAppointments = await _context.Appointments.AnyAsync(a => a.ServiceItemId == id);
        if (hasAppointments)
        {
            return (false, "Bu hizmete bağlı randevular bulunduğu için silinemez. Bunun yerine pasif yapabilirsiniz.");
        }

        _context.ServiceItems.Remove(item);
        await _context.SaveChangesAsync();
        return (true, null);
    }
}
