using Microsoft.AspNetCore.Mvc;

namespace SportClub.Web.Controllers;

// A customer's own bookings (A37): the list, and one booking to pay online or cancel.
public class BookingsController : Controller
{
    public IActionResult Index() => View();

    public IActionResult Details(Guid id) => View(id);
}
