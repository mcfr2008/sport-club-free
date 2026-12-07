using Microsoft.AspNetCore.Mvc;

namespace SportClub.Admin.Controllers;

// Revenue and how much the fields are used, over a range of days (ADMIN; docs/API.md §8.2).
public class ReportsController : Controller
{
    public IActionResult Index() => View();
}
