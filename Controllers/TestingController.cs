using Microsoft.AspNetCore.Mvc;

namespace AppointmentBooking.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TestingController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new
        {
            success = true,
            message = "Appointment Booking API is running.",
            timestamp = DateTimeOffset.UtcNow
        });
    }
}
