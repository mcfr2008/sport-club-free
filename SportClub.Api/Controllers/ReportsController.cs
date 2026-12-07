using SportClub.Api.Auth;
using SportClub.Api.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SportClub.Api.Controllers;

// docs/API.md §8.2 P2: the owner's numbers, for admins.
[ApiController]
[Route("api/v{version:apiVersion}/reports")]
[Authorize(Roles = Roles.Admin)]
public class ReportsController : ControllerBase
{
    private readonly IReportService _reports;

    public ReportsController(IReportService reports)
    {
        _reports = reports;
    }

    [HttpGet("revenue")]
    public async Task<RevenueReport> Revenue([FromQuery] ReportQuery query) => await _reports.RevenueAsync(query);

    [HttpGet("utilization")]
    public async Task<UtilizationReport> Utilization([FromQuery] ReportQuery query) => await _reports.UtilizationAsync(query);
}
