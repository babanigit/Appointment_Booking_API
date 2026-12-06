using AppointmentBooking.Api.Models;
using AppointmentBooking.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace AppointmentBooking.Api.Controllers;

[ApiController]
[Route("api/clinic/settings")]
public class ClinicController(InMemoryClinicStore store) : ControllerBase
{
    [HttpGet]
    public ActionResult<ClinicSettings> GetSettings() => Ok(store.GetSettings());

    [HttpPut]
    public ActionResult<ClinicSettings> SaveSettings([FromBody] ClinicSettings settings)
    {
        if (settings.SlotInterval <= 0 || settings.Services is null || settings.Providers is null)
            return BadRequest(new { message = "Settings must include a positive slot interval, services, and providers." });

        return Ok(store.SaveSettings(settings));
    }
}
