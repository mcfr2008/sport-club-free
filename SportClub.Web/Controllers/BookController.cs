using Microsoft.AspNetCore.Mvc;

namespace SportClub.Web.Controllers;

// Booking a field (A37): day, field, start and length from the free units, the price, how to pay.
// ?date=, ?fieldId=, ?start=HH:mm, ?minutes= fill it again (back from logging in).
public class BookController : Controller
{
    public IActionResult Index() => View();
}
