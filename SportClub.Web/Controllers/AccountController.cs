using Microsoft.AspNetCore.Mvc;

namespace SportClub.Web.Controllers;

// A customer's account (docs/SPEC.md A37): log in with the phone, sign up, change the password, one's profile.
public class AccountController : Controller
{
    public IActionResult Login() => View();

    public IActionResult Register() => View();

    public IActionResult Password() => View();

    // One's own name, phone, email and avatar (A60).
    public IActionResult Profile() => View();
}
