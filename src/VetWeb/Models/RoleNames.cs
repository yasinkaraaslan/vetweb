namespace VetWeb.Models;

/// <summary>
/// Role names used for role-based authorization across the application.
/// </summary>
public static class RoleNames
{
    public const string Admin = "Admin";
    public const string Veteriner = "Veteriner";
    public const string Uye = "Uye";

    public static readonly string[] All = [Admin, Veteriner, Uye];
}
