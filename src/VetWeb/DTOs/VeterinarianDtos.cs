using System.ComponentModel.DataAnnotations;

namespace VetWeb.DTOs;

public class SpecialtyDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int VeterinarianCount { get; set; }
}

public class SpecialtyFormDto
{
    [Required(ErrorMessage = "Uzmanlık adı zorunludur.")]
    [MaxLength(100, ErrorMessage = "Uzmanlık adı en fazla 100 karakter olabilir.")]
    [Display(Name = "Uzmanlık Adı")]
    public string Name { get; set; } = string.Empty;

    [MaxLength(400, ErrorMessage = "Açıklama en fazla 400 karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Description { get; set; }
}

public class VetAvailabilityDto
{
    public int Id { get; set; }
    public int VeterinarianId { get; set; }
    public DayOfWeek DayOfWeek { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public bool IsAvailable { get; set; }
}

public class VetAvailabilityFormDto
{
    [Required(ErrorMessage = "Gün seçimi zorunludur.")]
    [Display(Name = "Gün")]
    public DayOfWeek DayOfWeek { get; set; } = DayOfWeek.Monday;

    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    [Display(Name = "Başlangıç Saati")]
    public TimeOnly StartTime { get; set; } = new(9, 0);

    [Required(ErrorMessage = "Bitiş saati zorunludur.")]
    [Display(Name = "Bitiş Saati")]
    public TimeOnly EndTime { get; set; } = new(17, 0);

    [Display(Name = "Müsait")]
    public bool IsAvailable { get; set; } = true;
}

public class VeterinarianDto
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public int ClinicId { get; set; }
    public string ClinicName { get; set; } = string.Empty;
    public string LicenseNumber { get; set; } = string.Empty;
    public string? Bio { get; set; }
    public bool IsActive { get; set; }
    public List<int> SpecialtyIds { get; set; } = new();
    public List<string> SpecialtyNames { get; set; } = new();
    public List<int> ServiceIds { get; set; } = new();
    public List<string> ServiceNames { get; set; } = new();
    public List<VetAvailabilityDto> Availabilities { get; set; } = new();
}

public class VeterinarianCreateDto
{
    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [MaxLength(100)]
    [Display(Name = "Ad Soyad")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz.")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az {2} karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Klinik seçimi zorunludur.")]
    [Display(Name = "Klinik")]
    public int ClinicId { get; set; }

    [Required(ErrorMessage = "Sicil / lisans numarası zorunludur.")]
    [MaxLength(50)]
    [Display(Name = "Sicil No")]
    public string LicenseNumber { get; set; } = string.Empty;

    [MaxLength(1000)]
    [Display(Name = "Hakkında")]
    public string? Bio { get; set; }

    [Display(Name = "Aktif")]
    public bool IsActive { get; set; } = true;

    public List<int> SpecialtyIds { get; set; } = new();
    public List<int> ServiceIds { get; set; } = new();
}

public class VeterinarianEditDto
{
    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [MaxLength(100)]
    [Display(Name = "Ad Soyad")]
    public string FullName { get; set; } = string.Empty;

    [Display(Name = "E-posta")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Klinik seçimi zorunludur.")]
    [Display(Name = "Klinik")]
    public int ClinicId { get; set; }

    [Required(ErrorMessage = "Sicil / lisans numarası zorunludur.")]
    [MaxLength(50)]
    [Display(Name = "Sicil No")]
    public string LicenseNumber { get; set; } = string.Empty;

    [MaxLength(1000)]
    [Display(Name = "Hakkında")]
    public string? Bio { get; set; }

    [Display(Name = "Aktif")]
    public bool IsActive { get; set; } = true;

    public List<int> SpecialtyIds { get; set; } = new();
    public List<int> ServiceIds { get; set; } = new();
}
