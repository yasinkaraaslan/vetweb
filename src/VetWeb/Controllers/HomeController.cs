using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using VetWeb.Models;
using VetWeb.Services;

namespace VetWeb.Controllers;

public class HomeController : Controller
{
    private readonly IServiceCatalogService _serviceCatalog;
    private readonly IVeterinarianService _vetService;

    public HomeController(IServiceCatalogService serviceCatalog, IVeterinarianService vetService)
    {
        _serviceCatalog = serviceCatalog;
        _vetService = vetService;
    }

    public async Task<IActionResult> Index()
    {
        var services = (await _serviceCatalog.GetAllAsync()).Where(s => s.IsActive).ToList();
        var vets = (await _vetService.GetAllAsync()).Where(v => v.IsActive).ToList();

        ViewBag.Services = services;
        ViewBag.Veterinarians = vets;
        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
