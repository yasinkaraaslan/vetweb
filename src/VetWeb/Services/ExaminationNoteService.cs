using Microsoft.EntityFrameworkCore;
using VetWeb.Data;
using VetWeb.DTOs;
using VetWeb.Models;

namespace VetWeb.Services;

public class ExaminationNoteService : IExaminationNoteService
{
    private readonly ApplicationDbContext _context;

    public ExaminationNoteService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<(List<ExaminationNoteDto> Items, bool Forbidden, bool NotFound)> GetByPetIdAsync(
        int petId,
        string userId,
        bool canViewAll)
    {
        var pet = await _context.Pets.AsNoTracking().FirstOrDefaultAsync(p => p.Id == petId);
        if (pet is null)
        {
            return ([], false, true);
        }

        if (!canViewAll && pet.OwnerId != userId)
        {
            return ([], true, false);
        }

        var items = await ProjectToDto(_context.ExaminationNotes
                .AsNoTracking()
                .Where(e => e.Appointment != null && e.Appointment.PetId == petId))
            .OrderByDescending(e => e.AppointmentStartTime)
            .ToListAsync();

        return (items, false, false);
    }

    public async Task<(ExaminationNoteDto? Note, bool Forbidden, bool NotFound)> GetByAppointmentIdAsync(
        int appointmentId,
        string userId,
        bool isAdmin)
    {
        var appointment = await _context.Appointments
            .AsNoTracking()
            .Include(a => a.Pet)
            .Include(a => a.Veterinarian)
            .FirstOrDefaultAsync(a => a.Id == appointmentId);

        if (appointment is null)
        {
            return (null, false, true);
        }

        var isOwner = appointment.Pet?.OwnerId == userId;
        var isAssignedVet = appointment.Veterinarian?.UserId == userId;
        if (!isAdmin && !isOwner && !isAssignedVet)
        {
            return (null, true, false);
        }

        var note = await ProjectToDto(_context.ExaminationNotes
                .AsNoTracking()
                .Where(e => e.AppointmentId == appointmentId))
            .FirstOrDefaultAsync();

        return (note, false, false);
    }

    public async Task<(bool Success, bool Forbidden, string? Error)> UpsertForAppointmentAsync(
        int appointmentId,
        string userId,
        bool isAdmin,
        ExaminationNoteFormDto dto)
    {
        var appointment = await _context.Appointments
            .Include(a => a.Veterinarian)
            .Include(a => a.ExaminationNote)
            .FirstOrDefaultAsync(a => a.Id == appointmentId);

        if (appointment is null)
        {
            return (false, false, "Randevu bulunamadı.");
        }

        if (!isAdmin && appointment.Veterinarian?.UserId != userId)
        {
            return (false, true, "Yalnızca ilgili veteriner hekim muayene notu girebilir.");
        }

        if (appointment.Status != AppointmentStatus.Completed)
        {
            return (false, false, "Muayene notu yalnızca tamamlanmış randevular için girilebilir.");
        }

        if (appointment.ExaminationNote is null)
        {
            _context.ExaminationNotes.Add(new ExaminationNote
            {
                AppointmentId = appointment.Id,
                VeterinarianId = appointment.VeterinarianId,
                Diagnosis = dto.Diagnosis.Trim(),
                Treatment = string.IsNullOrWhiteSpace(dto.Treatment) ? null : dto.Treatment.Trim(),
                Prescription = string.IsNullOrWhiteSpace(dto.Prescription) ? null : dto.Prescription.Trim(),
                Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim()
            });
        }
        else
        {
            appointment.ExaminationNote.Diagnosis = dto.Diagnosis.Trim();
            appointment.ExaminationNote.Treatment = string.IsNullOrWhiteSpace(dto.Treatment) ? null : dto.Treatment.Trim();
            appointment.ExaminationNote.Prescription = string.IsNullOrWhiteSpace(dto.Prescription) ? null : dto.Prescription.Trim();
            appointment.ExaminationNote.Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim();
        }

        await _context.SaveChangesAsync();
        return (true, false, null);
    }

    private static IQueryable<ExaminationNoteDto> ProjectToDto(IQueryable<ExaminationNote> query)
    {
        return query.Select(e => new ExaminationNoteDto
        {
            Id = e.Id,
            AppointmentId = e.AppointmentId,
            PetId = e.Appointment != null ? e.Appointment.PetId : 0,
            PetName = e.Appointment != null && e.Appointment.Pet != null ? e.Appointment.Pet.Name : string.Empty,
            VeterinarianId = e.VeterinarianId,
            VeterinarianName = e.Veterinarian != null && e.Veterinarian.User != null
                ? e.Veterinarian.User.FullName
                : string.Empty,
            AppointmentStartTime = e.Appointment != null ? e.Appointment.StartTime : DateTime.MinValue,
            ServiceName = e.Appointment != null && e.Appointment.ServiceItem != null
                ? e.Appointment.ServiceItem.Name
                : string.Empty,
            Diagnosis = e.Diagnosis,
            Treatment = e.Treatment,
            Prescription = e.Prescription,
            Notes = e.Notes,
            CreatedAt = e.CreatedAt
        });
    }
}
