using System.ComponentModel.DataAnnotations;

namespace VetWeb.Models;

/// <summary>
/// Veterinary clinic definition with operating hours and offered services.
/// </summary>
public class Clinic
{
    public int Id { get; set; }

    [Required]
    [MaxLength(120)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(250)]
    public string Address { get; set; } = string.Empty;

    [Required]
    [MaxLength(30)]
    public string Phone { get; set; } = string.Empty;

    [EmailAddress]
    [MaxLength(120)]
    public string? Email { get; set; }

    public TimeOnly OpeningTime { get; set; } = new(9, 0);
    public TimeOnly ClosingTime { get; set; } = new(18, 0);

    public WorkingDaysMask WorkingDays { get; set; } = WorkingDaysMask.MondayToSaturday;

    public bool IsActive { get; set; } = true;

    public ICollection<ServiceItem> Services { get; set; } = new List<ServiceItem>();
    public ICollection<Veterinarian> Veterinarians { get; set; } = new List<Veterinarian>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
