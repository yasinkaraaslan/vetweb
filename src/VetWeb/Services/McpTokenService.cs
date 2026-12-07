using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetWeb.Data;
using VetWeb.Models;

namespace VetWeb.Services;

public class McpTokenService : IMcpTokenService
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public McpTokenService(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<List<McpTokenDto>> GetUserTokensAsync(string userId)
    {
        return await _context.UserApiTokens
            .AsNoTracking()
            .Where(t => t.UserId == userId)
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => new McpTokenDto
            {
                Id = t.Id,
                Name = t.Name,
                TokenPrefix = t.TokenPrefix,
                CreatedAt = t.CreatedAt,
                LastUsedAt = t.LastUsedAt,
                IsRevoked = t.IsRevoked
            })
            .ToListAsync();
    }

    public async Task<(bool Success, string? Error, string? PlainToken)> CreateTokenAsync(string userId, string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return (false, "Anahtar adı zorunludur.", null);
        }

        var rawBytes = RandomNumberGenerator.GetBytes(24);
        var plainToken = "vw_" + Convert.ToHexString(rawBytes).ToLowerInvariant();
        var hash = HashToken(plainToken);

        _context.UserApiTokens.Add(new UserApiToken
        {
            UserId = userId,
            Name = name.Trim(),
            TokenHash = hash,
            TokenPrefix = plainToken[..11] + "..."
        });

        await _context.SaveChangesAsync();
        return (true, null, plainToken);
    }

    public async Task<(bool Success, string? Error)> RevokeTokenAsync(int tokenId, string userId)
    {
        var token = await _context.UserApiTokens
            .FirstOrDefaultAsync(t => t.Id == tokenId && t.UserId == userId);

        if (token is null)
        {
            return (false, "MCP anahtarı bulunamadı.");
        }

        token.IsRevoked = true;
        await _context.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(ApplicationUser? User, IList<string> Roles)> ValidateTokenAsync(string rawToken)
    {
        if (string.IsNullOrWhiteSpace(rawToken))
        {
            return (null, []);
        }

        var hash = HashToken(rawToken.Trim());
        var token = await _context.UserApiTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == hash && !t.IsRevoked);

        if (token?.User is null)
        {
            return (null, []);
        }

        if (token.ExpiresAt.HasValue && token.ExpiresAt.Value <= DateTime.UtcNow)
        {
            return (null, []);
        }

        token.LastUsedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        var roles = await _userManager.GetRolesAsync(token.User);
        return (token.User, roles);
    }

    private static string HashToken(string rawToken)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawToken));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
