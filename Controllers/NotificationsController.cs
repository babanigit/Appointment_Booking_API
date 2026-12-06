using AppointmentBooking.Api.Models;
using AppointmentBooking.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace AppointmentBooking.Api.Controllers;

[ApiController]
[Route("api/notifications")]
public class NotificationsController(InMemoryClinicStore store) : ControllerBase
{
    [HttpGet]
    public ActionResult<IReadOnlyList<EmailNotification>> List() => Ok(store.ListNotifications());
}
