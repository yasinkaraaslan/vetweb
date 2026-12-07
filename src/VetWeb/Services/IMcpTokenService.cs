using VetWeb.Models;

namespace VetWeb.Services;

public class McpTokenDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string TokenPrefix { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? LastUsedAt { get; set; }
    public bool IsRevoked { get; set; }
}

public interface IMcpTokenService
{
    Task<List<McpTokenDto>> GetUserTokensAsync(string userId);
    Task<(bool Success, string? Error, string? PlainToken)> CreateTokenAsync(string userId, string name);
    Task<(bool Success, string? Error)> RevokeTokenAsync(int tokenId, string userId);
    Task<(ApplicationUser? User, IList<string> Roles)> ValidateTokenAsync(string rawToken);
}
