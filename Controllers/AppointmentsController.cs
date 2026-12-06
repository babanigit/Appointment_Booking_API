using AppointmentBooking.Api.Models;
using AppointmentBooking.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace AppointmentBooking.Api.Controllers;

[ApiController]
[Route("api/appointments")]
public class AppointmentsController(InMemoryClinicStore store) : ControllerBase
{
    [HttpGet]
    public ActionResult<IReadOnlyList<Appointment>> List() => Ok(store.ListAppointments());

    [HttpPost]
    public ActionResult<Appointment> Create([FromBody] NewAppointment input)
    {
        if (string.IsNullOrWhiteSpace(input.ClientName) ||
            string.IsNullOrWhiteSpace(input.Email) ||
            string.IsNullOrWhiteSpace(input.Phone) ||
            string.IsNullOrWhiteSpace(input.Reason) ||
            input.Duration <= 0)
            return BadRequest(new { message = "Provide the patient's name, email, phone, reason, and a valid duration." });

        var error = store.ValidateAppointment(input);
        return error is not null ? BadRequest(new { message = error }) : Ok(store.CreateAppointment(input));
    }

    [HttpPatch("{id}/status")]
    public ActionResult<Appointment> UpdateStatus(string id, [FromBody] UpdateAppointmentStatus input)
    {
        var status = input.Status?.Trim().ToLowerInvariant();
        if (status is not ("pending" or "confirmed" or "cancelled" or "completed"))
            return BadRequest(new { message = "Status must be pending, confirmed, cancelled, or completed." });

        var appointment = store.UpdateStatus(id, status);
        return appointment is null ? NotFound(new { message = "Appointment not found." }) : Ok(appointment);
    }

    [HttpPatch("client-details")]
    public IActionResult UpdateClientDetails([FromBody] UpdateClientDetails input)
    {
        if (string.IsNullOrWhiteSpace(input.Email) || string.IsNullOrWhiteSpace(input.ClientName) ||
            string.IsNullOrWhiteSpace(input.Phone))
            return BadRequest(new { message = "Email, clientName, and phone are required." });

        return store.UpdateClientDetails(input)
            ? NoContent()
            : NotFound(new { message = "Patient record not found." });
    }

    [HttpGet("available-slots")]
    public ActionResult<IReadOnlyList<string>> AvailableSlots(
        [FromQuery] string date,
        [FromQuery] int duration = 30,
        [FromQuery] string? providerId = null)
    {
        if (string.IsNullOrWhiteSpace(date) || duration <= 0)
            return BadRequest(new { message = "A date and positive duration are required." });
        return Ok(store.GetAvailableSlots(date, duration, providerId));
    }

    [HttpGet("available-slot-count")]
    public ActionResult<int> AvailableSlotCount([FromQuery] int days = 7)
    {
        if (days is < 1 or > 90)
            return BadRequest(new { message = "Days must be between 1 and 90." });
        return Ok(store.GetAvailableSlotCount(days));
    }
}
