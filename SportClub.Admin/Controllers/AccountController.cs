using Microsoft.AspNetCore.Mvc;

namespace SportClub.Admin.Controllers;

// Logging in (to SportClub.Api, from the browser) the page for a login without a staff role and the one for staff without an open branch.
public class AccountController : Controller
{
    public IActionResult Login() => View();

    public IActionResult NoAccess() => View();

    // A staff member whose branches are all closed, or who has none yet (A68).
    public IActionResult NoVenue() => View();

    // One's own password, with the current one (every staff member).
    public IActionResult Password() => View();

    // One's own name, phone, email and avatar (A60; coaches too).
    public IActionResult Profile() => View();
}
