using System.ComponentModel.DataAnnotations;

namespace VetWeb.Models;

/// <summary>
/// Veterinarian profile linked to an Identity user and assigned to a clinic.
/// </summary>
public class Veterinarian
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    public int ClinicId { get; set; }
    public Clinic? Clinic { get; set; }

    [Required]
    [MaxLength(50)]
    public string LicenseNumber { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Bio { get; set; }

    [MaxLength(300)]
    public string? PhotoPath { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<VeterinarianSpecialty> Specialties { get; set; } = new List<VeterinarianSpecialty>();
    public ICollection<VeterinarianService> Services { get; set; } = new List<VeterinarianService>();
    public ICollection<VetAvailability> Availabilities { get; set; } = new List<VetAvailability>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    public ICollection<VaccinationRecord> VaccinationRecords { get; set; } = new List<VaccinationRecord>();
    public ICollection<ExaminationNote> ExaminationNotes { get; set; } = new List<ExaminationNote>();
}

public class VeterinarianSpecialty
{
    public int VeterinarianId { get; set; }
    public Veterinarian? Veterinarian { get; set; }

    public int SpecialtyId { get; set; }
    public Specialty? Specialty { get; set; }
}

public class VeterinarianService
{
    public int VeterinarianId { get; set; }
    public Veterinarian? Veterinarian { get; set; }

    public int ServiceItemId { get; set; }
    public ServiceItem? ServiceItem { get; set; }
}

/// <summary>
/// Weekly recurring availability slot for a veterinarian.
/// </summary>
public class VetAvailability
{
    public int Id { get; set; }

    public int VeterinarianId { get; set; }
    public Veterinarian? Veterinarian { get; set; }

    public DayOfWeek DayOfWeek { get; set; }

    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }

    public bool IsAvailable { get; set; } = true;
}
