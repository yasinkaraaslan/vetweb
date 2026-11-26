using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VetWeb.Models;

/// <summary>
/// Pet registered by an owner (ApplicationUser in Uye role).
/// </summary>
public class Pet
{
    public int Id { get; set; }

    [Required]
    public string OwnerId { get; set; } = string.Empty;
    public ApplicationUser? Owner { get; set; }

    [Required]
    [MaxLength(80)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(60)]
    public string Species { get; set; } = string.Empty;

    [MaxLength(80)]
    public string? Breed { get; set; }

    public DateOnly? BirthDate { get; set; }

    [Column(TypeName = "decimal(6,2)")]
    [Range(0.01, 500)]
    public decimal? WeightKg { get; set; }

    [MaxLength(300)]
    public string? PhotoPath { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<VaccinationRecord> VaccinationRecords { get; set; } = new List<VaccinationRecord>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}

/// <summary>
/// Vaccination history and upcoming dose schedule for a pet.
/// </summary>
public class VaccinationRecord
{
    public int Id { get; set; }

    public int PetId { get; set; }
    public Pet? Pet { get; set; }

    public int? VeterinarianId { get; set; }
    public Veterinarian? Veterinarian { get; set; }

    [Required]
    [MaxLength(120)]
    public string VaccineName { get; set; } = string.Empty;

    public DateOnly AdministeredDate { get; set; }
    public DateOnly? NextDueDate { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }
}
