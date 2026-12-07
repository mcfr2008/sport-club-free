using Microsoft.AspNetCore.Mvc;

namespace SportClub.Admin.Controllers;

// A day of the venue: every field, what holds it and when (?date=yyyy-mm-dd).
public class CalendarController : Controller
{
    public IActionResult Index() => View();
}
