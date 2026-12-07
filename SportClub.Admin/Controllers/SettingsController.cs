using Microsoft.AspNetCore.Mvc;

namespace SportClub.Admin.Controllers;

// The venue's booking setup, fields, prices, and owner-managed branches.
public class SettingsController : Controller
{
    public IActionResult Index() => View();

    public IActionResult Fields() => View();

    public IActionResult Prices() => View();

    // The branches (A65, the owner).
    public IActionResult Venues() => View();
}
