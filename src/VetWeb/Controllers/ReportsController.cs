using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetWeb.Models;

namespace VetWeb.Controllers;

[Authorize(Roles = RoleNames.Admin)]
public class ReportsController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
}
