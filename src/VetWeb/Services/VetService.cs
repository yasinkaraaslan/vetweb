using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetWeb.Data;
using VetWeb.DTOs;
using VetWeb.Models;

namespace VetWeb.Services;

public class VetService : IVeterinarianService
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public VetService(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<List<VeterinarianDto>> GetAllAsync(int? clinicId = null, int? specialtyId = null)
    {
        var query = _context.Veterinarians.AsNoTracking().AsQueryable();

        if (clinicId.HasValue)
        {
            query = query.Where(v => v.ClinicId == clinicId.Value);
        }

        if (specialtyId.HasValue)
        {
            query = query.Where(v => v.Specialties.Any(s => s.SpecialtyId == specialtyId.Value));
        }

        return await ProjectToDto(query)
            .OrderBy(v => v.FullName)
            .ToListAsync();
    }

    public async Task<VeterinarianDto?> GetByIdAsync(int id)
    {
        return await ProjectToDto(_context.Veterinarians.AsNoTracking().Where(v => v.Id == id))
            .FirstOrDefaultAsync();
    }

    public async Task<VeterinarianDto?> GetByUserIdAsync(string userId)
    {
        return await ProjectToDto(_context.Veterinarians.AsNoTracking().Where(v => v.UserId == userId))
            .FirstOrDefaultAsync();
    }

    public async Task<(bool Success, string? Error, int? Id)> CreateAsync(VeterinarianCreateDto dto)
    {
        if (!await _context.Clinics.AnyAsync(c => c.Id == dto.ClinicId))
        {
            return (false, "Seçilen klinik bulunamadı.", null);
        }

        var license = dto.LicenseNumber.Trim();
        if (await _context.Veterinarians.AnyAsync(v => v.LicenseNumber == license))
        {
            return (false, "Bu sicil numarası başka bir hekimde kayıtlı.", null);
        }

        var email = dto.Email.Trim();
        if (await _userManager.FindByEmailAsync(email) is not null)
        {
            return (false, "Bu e-posta adresi zaten kullanılıyor.", null);
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = dto.FullName.Trim(),
            EmailConfirmed = true
        };

        var createResult = await _userManager.CreateAsync(user, dto.Password);
        if (!createResult.Succeeded)
        {
            var errors = string.Join(", ", createResult.Errors.Select(e => e.Description));
            return (false, errors, null);
        }

        await _userManager.AddToRoleAsync(user, RoleNames.Veteriner);

        var vet = new Veterinarian
        {
            UserId = user.Id,
            ClinicId = dto.ClinicId,
            LicenseNumber = license,
            Bio = string.IsNullOrWhiteSpace(dto.Bio) ? null : dto.Bio.Trim(),
            IsActive = dto.IsActive
        };

        _context.Veterinarians.Add(vet);
        await _context.SaveChangesAsync();

        await SyncSpecialtiesAndServicesAsync(vet.Id, dto.SpecialtyIds, dto.ServiceIds);
        return (true, null, vet.Id);
    }

    public async Task<(bool Success, string? Error)> UpdateAsync(int id, VeterinarianEditDto dto)
    {
        var vet = await _context.Veterinarians
            .Include(v => v.User)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (vet is null)
        {
            return (false, "Veteriner hekim bulunamadı.");
        }

        if (!await _context.Clinics.AnyAsync(c => c.Id == dto.ClinicId))
        {
            return (false, "Seçilen klinik bulunamadı.");
        }

        var license = dto.LicenseNumber.Trim();
        if (await _context.Veterinarians.AnyAsync(v => v.LicenseNumber == license && v.Id != id))
        {
            return (false, "Bu sicil numarası başka bir hekimde kayıtlı.");
        }

        if (vet.User is not null)
        {
            vet.User.FullName = dto.FullName.Trim();
        }

        vet.ClinicId = dto.ClinicId;
        vet.LicenseNumber = license;
        vet.Bio = string.IsNullOrWhiteSpace(dto.Bio) ? null : dto.Bio.Trim();
        vet.IsActive = dto.IsActive;

        await _context.SaveChangesAsync();
        await SyncSpecialtiesAndServicesAsync(vet.Id, dto.SpecialtyIds, dto.ServiceIds);
        return (true, null);
    }

    public async Task<(bool Success, string? Error)> DeleteAsync(int id)
    {
        var vet = await _context.Veterinarians.FindAsync(id);
        if (vet is null)
        {
            return (false, "Veteriner hekim bulunamadı.");
        }

        if (await _context.Appointments.AnyAsync(a => a.VeterinarianId == id))
        {
            return (false, "Bu hekime bağlı randevular bulunduğu için silinemez. Bunun yerine pasif yapabilirsiniz.");
        }

        _context.Veterinarians.Remove(vet);
        await _context.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Success, string? Error)> AddAvailabilityAsync(int veterinarianId, VetAvailabilityFormDto dto)
    {
        if (dto.EndTime <= dto.StartTime)
        {
            return (false, "Bitiş saati başlangıç saatinden sonra olmalıdır.");
        }

        if (!await _context.Veterinarians.AnyAsync(v => v.Id == veterinarianId))
        {
            return (false, "Veteriner hekim bulunamadı.");
        }

        var existingSlots = await _context.VetAvailabilities
            .Where(a => a.VeterinarianId == veterinarianId && a.DayOfWeek == dto.DayOfWeek)
            .ToListAsync();

        var overlaps = existingSlots.Any(a => dto.StartTime < a.EndTime && dto.EndTime > a.StartTime);
        if (overlaps)
        {
            return (false, "Bu gün için seçilen saat aralığı mevcut bir müsaitlik dilimiyle çakışıyor.");
        }

        _context.VetAvailabilities.Add(new VetAvailability
        {
            VeterinarianId = veterinarianId,
            DayOfWeek = dto.DayOfWeek,
            StartTime = dto.StartTime,
            EndTime = dto.EndTime,
            IsAvailable = dto.IsAvailable
        });

        await _context.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Success, string? Error)> DeleteAvailabilityAsync(int veterinarianId, int availabilityId)
    {
        var slot = await _context.VetAvailabilities
            .FirstOrDefaultAsync(a => a.Id == availabilityId && a.VeterinarianId == veterinarianId);
        if (slot is null)
        {
            return (false, "Müsaitlik kaydı bulunamadı.");
        }

        _context.VetAvailabilities.Remove(slot);
        await _context.SaveChangesAsync();
        return (true, null);
    }

    private async Task SyncSpecialtiesAndServicesAsync(int vetId, List<int> specialtyIds, List<int> serviceIds)
    {
        var existingSpecialties = await _context.VeterinarianSpecialties
            .Where(vs => vs.VeterinarianId == vetId)
            .ToListAsync();
        _context.VeterinarianSpecialties.RemoveRange(existingSpecialties);

        foreach (var specialtyId in specialtyIds.Distinct())
        {
            _context.VeterinarianSpecialties.Add(new VeterinarianSpecialty
            {
                VeterinarianId = vetId,
                SpecialtyId = specialtyId
            });
        }

        var existingServices = await _context.VeterinarianServices
            .Where(vs => vs.VeterinarianId == vetId)
            .ToListAsync();
        _context.VeterinarianServices.RemoveRange(existingServices);

        foreach (var serviceId in serviceIds.Distinct())
        {
            _context.VeterinarianServices.Add(new VeterinarianService
            {
                VeterinarianId = vetId,
                ServiceItemId = serviceId
            });
        }

        await _context.SaveChangesAsync();
    }

    private static IQueryable<VeterinarianDto> ProjectToDto(IQueryable<Veterinarian> query)
    {
        return query.Select(v => new VeterinarianDto
        {
            Id = v.Id,
            UserId = v.UserId,
            FullName = v.User != null ? v.User.FullName : string.Empty,
            Email = v.User != null && v.User.Email != null ? v.User.Email : string.Empty,
            ClinicId = v.ClinicId,
            ClinicName = v.Clinic != null ? v.Clinic.Name : string.Empty,
            LicenseNumber = v.LicenseNumber,
            Bio = v.Bio,
            IsActive = v.IsActive,
            SpecialtyIds = v.Specialties.Select(s => s.SpecialtyId).ToList(),
            SpecialtyNames = v.Specialties.Select(s => s.Specialty!.Name).OrderBy(n => n).ToList(),
            ServiceIds = v.Services.Select(s => s.ServiceItemId).ToList(),
            ServiceNames = v.Services.Select(s => s.ServiceItem!.Name).OrderBy(n => n).ToList(),
            Availabilities = v.Availabilities
                .OrderBy(a => a.DayOfWeek)
                .ThenBy(a => a.StartTime)
                .Select(a => new VetAvailabilityDto
                {
                    Id = a.Id,
                    VeterinarianId = a.VeterinarianId,
                    DayOfWeek = a.DayOfWeek,
                    StartTime = a.StartTime,
                    EndTime = a.EndTime,
                    IsAvailable = a.IsAvailable
                })
                .ToList()
        });
    }
}
