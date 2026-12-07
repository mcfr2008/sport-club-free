using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SportClub.Api.Controllers;

// Every error code with its English and Thai text, for clients to show (docs/API.md §9).
[ApiController]
[Route("api/v{version:apiVersion}/error-codes")]
[AllowAnonymous]
public class ErrorCodesController : ControllerBase
{
    private readonly ErrorCatalog _catalog;

    public ErrorCodesController(ErrorCatalog catalog)
    {
        _catalog = catalog;
    }

    [HttpGet]
    public IReadOnlyList<ErrorDefinition> List() => _catalog.Errors;
}
