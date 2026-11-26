using System.ComponentModel.DataAnnotations;

namespace VetWeb.Models;

/// <summary>
/// Medical specialty area for veterinarians (e.g., Surgery, Dermatology).
/// </summary>
public class Specialty
{
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(400)]
    public string? Description { get; set; }

    public ICollection<VeterinarianSpecialty> VeterinarianSpecialties { get; set; } = new List<VeterinarianSpecialty>();
}
