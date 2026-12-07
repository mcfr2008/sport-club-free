using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace SportClub.Web.Controllers;

// The main entry point goes straight to the retained customer booking flow.
public class HomeController : Controller
{
    public IActionResult Index() => RedirectToAction("Index", "Book");

    public IActionResult Error() => View();

    // UseStatusCodePagesWithReExecute: the status stays the one the request got. Asked for directly,
    // the address is not a page (404, which comes back here with its page).
    public IActionResult Status(int id) =>
        HttpContext.Features.Get<IStatusCodeReExecuteFeature>() == null ? NotFound() : View(id == 404 ? "NotFound" : "Error");
}
