using System.ComponentModel.DataAnnotations;

namespace VetWeb.DTOs;

public class VaccinationDto
{
    public int Id { get; set; }
    public int PetId { get; set; }
    public string PetName { get; set; } = string.Empty;
    public int? VeterinarianId { get; set; }
    public string? VeterinarianName { get; set; }
    public string VaccineName { get; set; } = string.Empty;
    public DateOnly AdministeredDate { get; set; }
    public DateOnly? NextDueDate { get; set; }
    public string? Notes { get; set; }
    public bool IsUpcoming => NextDueDate.HasValue && NextDueDate.Value >= DateOnly.FromDateTime(DateTime.Today);
}

public class VaccinationFormDto
{
    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Display(Name = "Evcil Hayvan")]
    public int PetId { get; set; }

    [Display(Name = "Veteriner Hekim")]
    public int? VeterinarianId { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [MaxLength(120, ErrorMessage = "Aşı adı en fazla 120 karakter olabilir.")]
    [Display(Name = "Aşı Adı")]
    public string VaccineName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uygulama tarihi zorunludur.")]
    [Display(Name = "Yapıldığı Tarih")]
    public DateOnly AdministeredDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [Display(Name = "Sonraki Doz Tarihi")]
    public DateOnly? NextDueDate { get; set; }

    [MaxLength(500, ErrorMessage = "Notlar en fazla 500 karakter olabilir.")]
    [Display(Name = "Notlar")]
    public string? Notes { get; set; }
}

public class ExaminationNoteDto
{
    public int Id { get; set; }
    public int AppointmentId { get; set; }
    public int PetId { get; set; }
    public string PetName { get; set; } = string.Empty;
    public int VeterinarianId { get; set; }
    public string VeterinarianName { get; set; } = string.Empty;
    public DateTime AppointmentStartTime { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public string Diagnosis { get; set; } = string.Empty;
    public string? Treatment { get; set; }
    public string? Prescription { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class ExaminationNoteFormDto
{
    [Required(ErrorMessage = "Teşhis bilgisi zorunludur.")]
    [MaxLength(500, ErrorMessage = "Teşhis en fazla 500 karakter olabilir.")]
    [Display(Name = "Teşhis")]
    public string Diagnosis { get; set; } = string.Empty;

    [MaxLength(1000, ErrorMessage = "Tedavi en fazla 1000 karakter olabilir.")]
    [Display(Name = "Uygulanan Tedavi")]
    public string? Treatment { get; set; }

    [MaxLength(1000, ErrorMessage = "Reçete en fazla 1000 karakter olabilir.")]
    [Display(Name = "Reçete")]
    public string? Prescription { get; set; }

    [MaxLength(1500, ErrorMessage = "Notlar en fazla 1500 karakter olabilir.")]
    [Display(Name = "Ek Notlar")]
    public string? Notes { get; set; }
}
