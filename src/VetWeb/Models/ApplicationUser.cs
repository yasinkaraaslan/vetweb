using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VetWeb.Models;

/// <summary>
/// Application user extended with display name and domain navigation properties.
/// </summary>
public class ApplicationUser : IdentityUser
{
    [Required]
    [MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Pet> Pets { get; set; } = new List<Pet>();
    public Veterinarian? VeterinarianProfile { get; set; }
    public ICollection<UserApiToken> ApiTokens { get; set; } = new List<UserApiToken>();
}
