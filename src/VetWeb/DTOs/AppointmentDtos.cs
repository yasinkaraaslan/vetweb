using System.ComponentModel.DataAnnotations;
using VetWeb.Models;

namespace VetWeb.DTOs;

public class AvailableSlotDto
{
    public int VeterinarianId { get; set; }
    public string VeterinarianName { get; set; } = string.Empty;
    public int ClinicId { get; set; }
    public string ClinicName { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public int DurationMinutes { get; set; }
    public decimal Price { get; set; }
}

public class AppointmentDto
{
    public int Id { get; set; }
    public int PetId { get; set; }
    public string PetName { get; set; } = string.Empty;
    public string OwnerId { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public int VeterinarianId { get; set; }
    public string VeterinarianUserId { get; set; } = string.Empty;
    public string VeterinarianName { get; set; } = string.Empty;
    public int ServiceItemId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public int ClinicId { get; set; }
    public string ClinicName { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public int DurationMinutes { get; set; }
    public decimal Price { get; set; }
    public AppointmentStatus Status { get; set; }
    public string? OwnerNotes { get; set; }
    public string? DecisionNotes { get; set; }
    public bool HasExaminationNote { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AppointmentCreateDto
{
    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Display(Name = "Evcil Hayvan")]
    public int PetId { get; set; }

    [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
    [Display(Name = "Hizmet")]
    public int ServiceItemId { get; set; }

    [Required(ErrorMessage = "Veteriner hekim seçimi zorunludur.")]
    [Display(Name = "Veteriner Hekim")]
    public int VeterinarianId { get; set; }

    [Required(ErrorMessage = "Randevu tarih ve saati zorunludur.")]
    [Display(Name = "Tarih ve Saat")]
    public DateTime StartTime { get; set; }

    [MaxLength(500, ErrorMessage = "Notlar en fazla 500 karakter olabilir.")]
    [Display(Name = "Notunuz (İsteğe Bağlı)")]
    public string? OwnerNotes { get; set; }
}
