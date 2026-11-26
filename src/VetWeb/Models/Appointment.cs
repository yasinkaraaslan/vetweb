using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VetWeb.Models;

/// <summary>
/// Scheduled veterinary appointment with duration/price snapshot and approval state.
/// </summary>
public class Appointment
{
    public int Id { get; set; }

    public int PetId { get; set; }
    public Pet? Pet { get; set; }

    public int VeterinarianId { get; set; }
    public Veterinarian? Veterinarian { get; set; }

    public int ServiceItemId { get; set; }
    public ServiceItem? ServiceItem { get; set; }

    public int ClinicId { get; set; }
    public Clinic? Clinic { get; set; }

    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }

    [Range(5, 480)]
    public int DurationMinutesSnapshot { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    [Range(0, 1000000)]
    public decimal PriceSnapshot { get; set; }

    public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;

    [MaxLength(500)]
    public string? OwnerNotes { get; set; }

    [MaxLength(500)]
    public string? DecisionNotes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ExaminationNote? ExaminationNote { get; set; }
}

/// <summary>
/// Medical examination note entered by the veterinarian for a completed appointment.
/// </summary>
public class ExaminationNote
{
    public int Id { get; set; }

    public int AppointmentId { get; set; }
    public Appointment? Appointment { get; set; }

    public int VeterinarianId { get; set; }
    public Veterinarian? Veterinarian { get; set; }

    [Required]
    [MaxLength(500)]
    public string Diagnosis { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Treatment { get; set; }

    [MaxLength(1000)]
    public string? Prescription { get; set; }

    [MaxLength(1500)]
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
