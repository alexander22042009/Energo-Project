using Microsoft.AspNetCore.Mvc;
using SchoolEnergyOptimizer.Data;

namespace SchoolEnergyOptimizer.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public class StatusController : ControllerBase
{
    private readonly ApplicationDbContext _dbContext;

    public StatusController(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <summary>
    /// Reports whether the API is running and can reach the database.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<StatusResponse>> Get(CancellationToken cancellationToken)
    {
        var databaseAvailable = await _dbContext.Database.CanConnectAsync(cancellationToken);

        return Ok(new StatusResponse("running", databaseAvailable, DateTime.UtcNow));
    }

    public record StatusResponse(string Api, bool DatabaseAvailable, DateTime ServerTimeUtc);
}
