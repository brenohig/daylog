using Microsoft.AspNetCore.Mvc;

namespace Daylog.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        var payload = new
        {
            status = "ok",
            utcNow = DateTime.UtcNow
        };

        return Ok(payload);
    }
}
