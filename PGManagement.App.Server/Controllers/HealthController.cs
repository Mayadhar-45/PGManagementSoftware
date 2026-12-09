using Microsoft.AspNetCore.Mvc;

namespace PGManagement.App.Server.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public sealed class HealthController(IWebHostEnvironment environment) : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new
        {
            status = "ok",
            environment = environment.EnvironmentName,
            utcTimestamp = DateTime.UtcNow
        });
    }
}
