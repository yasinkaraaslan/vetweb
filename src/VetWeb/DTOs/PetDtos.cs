using System.ComponentModel.DataAnnotations;

namespace VetWeb.DTOs;

public class PetDto
{
    public int Id { get; set; }
    public string OwnerId { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Species { get; set; } = string.Empty;
    public string? Breed { get; set; }
    public DateOnly? BirthDate { get; set; }
    public decimal? WeightKg { get; set; }
    public string? PhotoPath { get; set; }
    public string? Notes { get; set; }
    public int VaccinationCount { get; set; }
}

public class PetFormDto
{
    [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
    [MaxLength(80, ErrorMessage = "Ad en fazla 80 karakter olabilir.")]
    [Display(Name = "Adı")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür bilgisi zorunludur.")]
    [MaxLength(60, ErrorMessage = "Tür en fazla 60 karakter olabilir.")]
    [Display(Name = "Türü (Kedi, Köpek vb.)")]
    public string Species { get; set; } = string.Empty;

    [MaxLength(80, ErrorMessage = "Irk en fazla 80 karakter olabilir.")]
    [Display(Name = "Irkı")]
    public string? Breed { get; set; }

    [Display(Name = "Doğum Tarihi")]
    public DateOnly? BirthDate { get; set; }

    [Range(0.01, 500, ErrorMessage = "Kilo 0.01 ile 500 kg arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal? WeightKg { get; set; }

    [MaxLength(500, ErrorMessage = "Notlar en fazla 500 karakter olabilir.")]
    [Display(Name = "Notlar")]
    public string? Notes { get; set; }

    public string? ExistingPhotoPath { get; set; }
}
