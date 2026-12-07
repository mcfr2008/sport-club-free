using Microsoft.AspNetCore.Mvc;

namespace SportClub.Admin.Controllers;

// Accounts (ADMIN): staff members made here, everyone's roles, closing an account.
public class UsersController : Controller
{
    public IActionResult Index() => View();
}
