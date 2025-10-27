using Microsoft.AspNetCore.Mvc;

namespace StockManagement.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class HealthController : ControllerBase
    {
        [HttpGet]
        public IActionResult Get()
        {
            return Ok(new { status = "healthy", timestamp = DateTime.UtcNow });
        }

        [HttpGet("swagger")]
        public IActionResult GetSwagger()
        {
            return Redirect("/swagger");
        }
    }
}