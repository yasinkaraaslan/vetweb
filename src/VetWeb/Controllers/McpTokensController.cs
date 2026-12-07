using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetWeb.Services;

namespace VetWeb.Controllers;

[Authorize]
public class McpTokensController : Controller
{
    private readonly IMcpTokenService _tokenService;

    public McpTokensController(IMcpTokenService tokenService)
    {
        _tokenService = tokenService;
    }

    public async Task<IActionResult> Index()
    {
        var tokens = await _tokenService.GetUserTokensAsync(GetCurrentUserId());
        return View(tokens);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string name)
    {
        var result = await _tokenService.CreateTokenAsync(GetCurrentUserId(), name);
        if (!result.Success)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Index));
        }

        TempData["NewMcpToken"] = result.PlainToken;
        TempData["Success"] = "Yeni MCP erişim anahtarı oluşturuldu. Güvenlik nedeniyle anahtar yalnızca şimdi gösterilir.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Revoke(int id)
    {
        var result = await _tokenService.RevokeTokenAsync(id, GetCurrentUserId());
        TempData[result.Success ? "Success" : "Error"] = result.Success
            ? "MCP anahtarı iptal edildi."
            : result.Error;

        return RedirectToAction(nameof(Index));
    }

    private string GetCurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
}
