using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolEnergyOptimizer.Services.Core.Interfaces;
using SchoolEnergyOptimizer.Services.Core.Models;

namespace SchoolEnergyOptimizer.Web.Controllers;

/// <summary>The summary on the start page. Every signed-in user can see it.</summary>
[ApiController]
[Route("api/dashboard")]
[Authorize]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboardService;

    public DashboardController(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    /// <summary>The dashboard of one building; without <paramref name="buildingId"/>, the building with the most zones.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(DashboardDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<DashboardDto>> Get([FromQuery] Guid? buildingId, CancellationToken cancellationToken)
    {
        return Ok(await _dashboardService.GetAsync(buildingId, cancellationToken));
    }
}
