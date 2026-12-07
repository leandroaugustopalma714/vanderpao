using Distribuidora.Api.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Distribuidora.Api.Controllers;

[ApiController]
[Route("api/health")]
public sealed class HealthController(DistribuidoraDbContext database) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var databaseAvailable = await database.Database.CanConnectAsync(cancellationToken);
        return databaseAvailable
            ? Ok(new { status = "ok", database = "available" })
            : StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { status = "degraded", database = "unavailable" });
    }
}
