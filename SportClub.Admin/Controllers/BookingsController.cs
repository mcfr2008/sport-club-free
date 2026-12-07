using Microsoft.AspNetCore.Mvc;

namespace SportClub.Admin.Controllers;

// A booking: a new one for a customer who phoned or walked in, and one booking with what the
// counter can do with it.
public class BookingsController : Controller
{
    // ?date=, ?fieldId=, ?start=HH:mm fill the form (from a free cell of the calendar).
    public IActionResult Create() => View();

    public IActionResult Details(Guid id) => View(id);
}
