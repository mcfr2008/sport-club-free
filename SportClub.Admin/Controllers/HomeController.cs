using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace SportClub.Admin.Controllers;

// The first page: today's bookings at the counter (check in, cash, no-show).
public class HomeController : Controller
{
    public IActionResult Index() => View();

    public IActionResult Error() => View();

    // UseStatusCodePagesWithReExecute: the status stays the one the request got. Asked for directly,
    // the address is not a page (404, which comes back here with its page).
    public IActionResult Status(int id) =>
        HttpContext.Features.Get<IStatusCodeReExecuteFeature>() == null ? NotFound() : View(id == 404 ? "NotFound" : "Error");
}
