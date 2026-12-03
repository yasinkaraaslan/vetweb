using Microsoft.EntityFrameworkCore;
using VetWeb.Data;
using VetWeb.DTOs;
using VetWeb.Models;

namespace VetWeb.Services;

public class AppointmentService : IAppointmentService
{
    private const int SlotStepMinutes = 30;
    private readonly ApplicationDbContext _context;

    public AppointmentService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<AvailableSlotDto>> GetAvailableSlotsAsync(
        int serviceItemId,
        DateOnly date,
        int? veterinarianId = null)
    {
        var service = await _context.ServiceItems
            .AsNoTracking()
            .Include(s => s.Clinic)
            .FirstOrDefaultAsync(s => s.Id == serviceItemId && s.IsActive);

        if (service?.Clinic is null || !service.Clinic.IsActive)
        {
            return [];
        }

        if (!IsClinicOpenOn(service.Clinic, date.DayOfWeek))
        {
            return [];
        }

        var vetsQuery = _context.Veterinarians
            .AsNoTracking()
            .Include(v => v.User)
            .Include(v => v.Availabilities)
            .Where(v => v.IsActive
                && v.ClinicId == service.ClinicId
                && v.Services.Any(vs => vs.ServiceItemId == serviceItemId));

        if (veterinarianId.HasValue)
        {
            vetsQuery = vetsQuery.Where(v => v.Id == veterinarianId.Value);
        }

        var vets = await vetsQuery.OrderBy(v => v.User!.FullName).ToListAsync();
        if (vets.Count == 0)
        {
            return [];
        }

        var vetIds = vets.Select(v => v.Id).ToList();
        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = dayStart.AddDays(1);

        var activeAppointments = await _context.Appointments
            .AsNoTracking()
            .Where(a => vetIds.Contains(a.VeterinarianId)
                && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved)
                && a.StartTime < dayEnd
                && a.EndTime > dayStart)
            .Select(a => new { a.VeterinarianId, a.StartTime, a.EndTime })
            .ToListAsync();

        var clinicOpen = date.ToDateTime(service.Clinic.OpeningTime);
        var clinicClose = date.ToDateTime(service.Clinic.ClosingTime);
        var now = DateTime.Now;
        var slots = new List<AvailableSlotDto>();

        foreach (var vet in vets)
        {
            var vetAppointments = activeAppointments
                .Where(a => a.VeterinarianId == vet.Id)
                .ToList();

            var dayWindows = vet.Availabilities
                .Where(a => a.IsAvailable && a.DayOfWeek == date.DayOfWeek)
                .OrderBy(a => a.StartTime);

            foreach (var window in dayWindows)
            {
                var windowStart = Max(clinicOpen, date.ToDateTime(window.StartTime));
                var windowEnd = Min(clinicClose, date.ToDateTime(window.EndTime));

                for (var cursor = windowStart; cursor.AddMinutes(service.DurationMinutes) <= windowEnd; cursor = cursor.AddMinutes(SlotStepMinutes))
                {
                    if (cursor <= now)
                    {
                        continue;
                    }

                    var slotEnd = cursor.AddMinutes(service.DurationMinutes);
                    var hasConflict = vetAppointments.Any(a => cursor < a.EndTime && slotEnd > a.StartTime);
                    if (hasConflict)
                    {
                        continue;
                    }

                    slots.Add(new AvailableSlotDto
                    {
                        VeterinarianId = vet.Id,
                        VeterinarianName = vet.User?.FullName ?? string.Empty,
                        ClinicId = service.ClinicId,
                        ClinicName = service.Clinic.Name,
                        StartTime = cursor,
                        EndTime = slotEnd,
                        DurationMinutes = service.DurationMinutes,
                        Price = service.Price
                    });
                }
            }
        }

        return slots.OrderBy(s => s.StartTime).ThenBy(s => s.VeterinarianName).ToList();
    }

    public async Task<List<AppointmentDto>> GetForUserAsync(
        string userId,
        bool isAdmin,
        bool isVet,
        AppointmentStatus? status = null)
    {
        var query = _context.Appointments.AsNoTracking().AsQueryable();

        if (!isAdmin)
        {
            if (isVet)
            {
                query = query.Where(a => a.Veterinarian != null && a.Veterinarian.UserId == userId);
            }
            else
            {
                query = query.Where(a => a.Pet != null && a.Pet.OwnerId == userId);
            }
        }

        if (status.HasValue)
        {
            query = query.Where(a => a.Status == status.Value);
        }

        return await ProjectToDto(query)
            .OrderByDescending(a => a.StartTime)
            .ToListAsync();
    }

    public async Task<(AppointmentDto? Appointment, bool Forbidden)> GetByIdAsync(int id, string userId, bool isAdmin)
    {
        var appointment = await ProjectToDto(_context.Appointments.AsNoTracking().Where(a => a.Id == id))
            .FirstOrDefaultAsync();

        if (appointment is null)
        {
            return (null, false);
        }

        if (!isAdmin && appointment.OwnerId != userId && appointment.VeterinarianUserId != userId)
        {
            return (null, true);
        }

        return (appointment, false);
    }

    public async Task<(bool Success, bool Forbidden, string? Error, int? Id)> CreateAsync(
        string userId,
        bool isAdmin,
        AppointmentCreateDto dto)
    {
        var pet = await _context.Pets.AsNoTracking().FirstOrDefaultAsync(p => p.Id == dto.PetId);
        if (pet is null)
        {
            return (false, false, "Seçilen evcil hayvan bulunamadı.", null);
        }

        if (!isAdmin && pet.OwnerId != userId)
        {
            return (false, true, "Başka bir üyeye ait evcil hayvan için randevu oluşturamazsınız.", null);
        }

        var service = await _context.ServiceItems
            .AsNoTracking()
            .Include(s => s.Clinic)
            .FirstOrDefaultAsync(s => s.Id == dto.ServiceItemId && s.IsActive);

        if (service?.Clinic is null || !service.Clinic.IsActive)
        {
            return (false, false, "Seçilen hizmet veya klinik aktif değil.", null);
        }

        var vet = await _context.Veterinarians
            .AsNoTracking()
            .Include(v => v.Services)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == dto.VeterinarianId && v.IsActive);

        if (vet is null || vet.ClinicId != service.ClinicId)
        {
            return (false, false, "Seçilen veteriner hekim bu klinikte aktif değil.", null);
        }

        if (!vet.Services.Any(vs => vs.ServiceItemId == service.Id))
        {
            return (false, false, "Seçilen veteriner hekim bu hizmeti vermemektedir.", null);
        }

        if (dto.StartTime <= DateTime.Now)
        {
            return (false, false, "Geçmiş bir tarih veya saat için randevu oluşturulamaz.", null);
        }

        var endTime = dto.StartTime.AddMinutes(service.DurationMinutes);
        if (endTime.Date != dto.StartTime.Date)
        {
            return (false, false, "Randevu aynı gün içinde tamamlanmalıdır.", null);
        }

        if (!IsClinicOpenOn(service.Clinic, dto.StartTime.DayOfWeek))
        {
            return (false, false, "Klinik seçilen günde hizmet vermemektedir.", null);
        }

        var startOnly = TimeOnly.FromDateTime(dto.StartTime);
        var endOnly = TimeOnly.FromDateTime(endTime);
        if (startOnly < service.Clinic.OpeningTime || endOnly > service.Clinic.ClosingTime)
        {
            return (false, false,
                $"Randevu saati klinik çalışma saatleri ({service.Clinic.OpeningTime:HH:mm}-{service.Clinic.ClosingTime:HH:mm}) dışındadır.",
                null);
        }

        var withinVetWindow = vet.Availabilities.Any(a =>
            a.IsAvailable
            && a.DayOfWeek == dto.StartTime.DayOfWeek
            && startOnly >= a.StartTime
            && endOnly <= a.EndTime);

        if (!withinVetWindow)
        {
            return (false, false, "Seçilen veteriner hekim bu gün ve saat aralığında müsait değildir.", null);
        }

        var conflictingVetAppointment = await _context.Appointments
            .AsNoTracking()
            .Where(a => a.VeterinarianId == vet.Id
                && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved)
                && dto.StartTime < a.EndTime
                && endTime > a.StartTime)
            .FirstOrDefaultAsync();

        if (conflictingVetAppointment is not null)
        {
            return (false, false,
                $"Seçilen saat aralığı hekimin {conflictingVetAppointment.StartTime:HH:mm}-{conflictingVetAppointment.EndTime:HH:mm} randevusu ile çakışmaktadır.",
                null);
        }

        var petHasConflict = await _context.Appointments
            .AsNoTracking()
            .AnyAsync(a => a.PetId == pet.Id
                && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved)
                && dto.StartTime < a.EndTime
                && endTime > a.StartTime);

        if (petHasConflict)
        {
            return (false, false, "Bu evcil hayvanın seçilen saat aralığında zaten başka bir randevusu bulunmaktadır.", null);
        }

        var appointment = new Appointment
        {
            PetId = pet.Id,
            VeterinarianId = vet.Id,
            ServiceItemId = service.Id,
            ClinicId = service.ClinicId,
            StartTime = dto.StartTime,
            EndTime = endTime,
            DurationMinutesSnapshot = service.DurationMinutes,
            PriceSnapshot = service.Price,
            Status = AppointmentStatus.Pending,
            OwnerNotes = string.IsNullOrWhiteSpace(dto.OwnerNotes) ? null : dto.OwnerNotes.Trim()
        };

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();
        return (true, false, null, appointment.Id);
    }

    public async Task<(bool Success, bool Forbidden, string? Error)> ApproveAsync(
        int id,
        string userId,
        bool isAdmin,
        string? notes = null)
    {
        var appointment = await _context.Appointments
            .Include(a => a.Veterinarian)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment is null)
        {
            return (false, false, "Randevu bulunamadı.");
        }

        if (!isAdmin && appointment.Veterinarian?.UserId != userId)
        {
            return (false, true, "Yalnızca ilgili veteriner hekim veya yönetici bu randevuyu onaylayabilir.");
        }

        if (appointment.Status != AppointmentStatus.Pending)
        {
            return (false, false, "Yalnızca 'Bekliyor' durumundaki randevular onaylanabilir.");
        }

        var hasConflict = await _context.Appointments.AnyAsync(a =>
            a.Id != appointment.Id
            && a.VeterinarianId == appointment.VeterinarianId
            && a.Status == AppointmentStatus.Approved
            && appointment.StartTime < a.EndTime
            && appointment.EndTime > a.StartTime);

        if (hasConflict)
        {
            return (false, false, "Bu saat aralığında onaylanmış başka bir randevu bulunduğu için onaylanamadı.");
        }

        appointment.Status = AppointmentStatus.Approved;
        appointment.DecisionNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        await _context.SaveChangesAsync();
        return (true, false, null);
    }

    public async Task<(bool Success, bool Forbidden, string? Error)> RejectAsync(
        int id,
        string userId,
        bool isAdmin,
        string? reason = null)
    {
        var appointment = await _context.Appointments
            .Include(a => a.Veterinarian)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment is null)
        {
            return (false, false, "Randevu bulunamadı.");
        }

        if (!isAdmin && appointment.Veterinarian?.UserId != userId)
        {
            return (false, true, "Yalnızca ilgili veteriner hekim veya yönetici bu randevuyu reddedebilir.");
        }

        if (appointment.Status != AppointmentStatus.Pending)
        {
            return (false, false, "Yalnızca 'Bekliyor' durumundaki randevular reddedilebilir.");
        }

        appointment.Status = AppointmentStatus.Rejected;
        appointment.DecisionNotes = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        await _context.SaveChangesAsync();
        return (true, false, null);
    }

    public async Task<(bool Success, bool Forbidden, string? Error)> CompleteAsync(int id, string userId, bool isAdmin)
    {
        var appointment = await _context.Appointments
            .Include(a => a.Veterinarian)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment is null)
        {
            return (false, false, "Randevu bulunamadı.");
        }

        if (!isAdmin && appointment.Veterinarian?.UserId != userId)
        {
            return (false, true, "Yalnızca ilgili veteriner hekim veya yönetici bu randevuyu tamamlayabilir.");
        }

        if (appointment.Status != AppointmentStatus.Approved)
        {
            return (false, false, "Yalnızca onaylanmış randevular tamamlandı olarak işaretlenebilir.");
        }

        appointment.Status = AppointmentStatus.Completed;
        await _context.SaveChangesAsync();
        return (true, false, null);
    }

    public async Task<(bool Success, bool Forbidden, string? Error)> CancelAsync(int id, string userId, bool isAdmin)
    {
        var appointment = await _context.Appointments
            .Include(a => a.Pet)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment is null)
        {
            return (false, false, "Randevu bulunamadı.");
        }

        if (!isAdmin && appointment.Pet?.OwnerId != userId)
        {
            return (false, true, "Bu randevuyu iptal etme yetkiniz yok.");
        }

        if (appointment.Status != AppointmentStatus.Pending && appointment.Status != AppointmentStatus.Approved)
        {
            return (false, false, "Yalnızca bekleyen veya onaylanmış randevular iptal edilebilir.");
        }

        appointment.Status = AppointmentStatus.Cancelled;
        await _context.SaveChangesAsync();
        return (true, false, null);
    }

    public async Task<(bool Success, string? Error)> DeleteAsync(int id)
    {
        var appointment = await _context.Appointments.FindAsync(id);
        if (appointment is null)
        {
            return (false, "Randevu bulunamadı.");
        }

        _context.Appointments.Remove(appointment);
        await _context.SaveChangesAsync();
        return (true, null);
    }

    private static bool IsClinicOpenOn(Clinic clinic, DayOfWeek dayOfWeek)
    {
        var mask = dayOfWeek switch
        {
            DayOfWeek.Monday => WorkingDaysMask.Monday,
            DayOfWeek.Tuesday => WorkingDaysMask.Tuesday,
            DayOfWeek.Wednesday => WorkingDaysMask.Wednesday,
            DayOfWeek.Thursday => WorkingDaysMask.Thursday,
            DayOfWeek.Friday => WorkingDaysMask.Friday,
            DayOfWeek.Saturday => WorkingDaysMask.Saturday,
            DayOfWeek.Sunday => WorkingDaysMask.Sunday,
            _ => WorkingDaysMask.None
        };

        return clinic.WorkingDays.HasFlag(mask);
    }

    private static DateTime Max(DateTime a, DateTime b) => a >= b ? a : b;
    private static DateTime Min(DateTime a, DateTime b) => a <= b ? a : b;

    private static IQueryable<AppointmentDto> ProjectToDto(IQueryable<Appointment> query)
    {
        return query.Select(a => new AppointmentDto
        {
            Id = a.Id,
            PetId = a.PetId,
            PetName = a.Pet != null ? a.Pet.Name : string.Empty,
            OwnerId = a.Pet != null ? a.Pet.OwnerId : string.Empty,
            OwnerName = a.Pet != null && a.Pet.Owner != null ? a.Pet.Owner.FullName : string.Empty,
            VeterinarianId = a.VeterinarianId,
            VeterinarianUserId = a.Veterinarian != null ? a.Veterinarian.UserId : string.Empty,
            VeterinarianName = a.Veterinarian != null && a.Veterinarian.User != null ? a.Veterinarian.User.FullName : string.Empty,
            ServiceItemId = a.ServiceItemId,
            ServiceName = a.ServiceItem != null ? a.ServiceItem.Name : string.Empty,
            ClinicId = a.ClinicId,
            ClinicName = a.Clinic != null ? a.Clinic.Name : string.Empty,
            StartTime = a.StartTime,
            EndTime = a.EndTime,
            DurationMinutes = a.DurationMinutesSnapshot,
            Price = a.PriceSnapshot,
            Status = a.Status,
            OwnerNotes = a.OwnerNotes,
            DecisionNotes = a.DecisionNotes,
            HasExaminationNote = a.ExaminationNote != null,
            CreatedAt = a.CreatedAt
        });
    }
}
