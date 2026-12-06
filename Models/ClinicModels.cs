namespace AppointmentBooking.Api.Models;

public sealed class Appointment
{
    public string Id { get; set; } = string.Empty;
    public string ClientName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string VisitType { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public string Date { get; set; } = string.Empty;
    public string Time { get; set; } = string.Empty;
    public int Duration { get; set; }
    public string ProviderId { get; set; } = string.Empty;
    public string Status { get; set; } = "pending";
    public DateTimeOffset CreatedAt { get; set; }
}

public sealed class NewAppointment
{
    public string ClientName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string VisitType { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public string Date { get; set; } = string.Empty;
    public string Time { get; set; } = string.Empty;
    public int Duration { get; set; }
    public string ProviderId { get; set; } = string.Empty;
}

public sealed class UpdateAppointmentStatus
{
    public string Status { get; set; } = string.Empty;
}

public sealed class UpdateClientDetails
{
    public string Email { get; set; } = string.Empty;
    public string ClientName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
}

public sealed class EmailNotification
{
    public string Id { get; set; } = string.Empty;
    public string Recipient { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string AppointmentId { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public string Delivery { get; set; } = "Queued";
}

public sealed class ClinicService
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int Duration { get; set; }
    public string Description { get; set; } = string.Empty;
    public bool Active { get; set; }
}

public sealed class ClinicProvider
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Specialty { get; set; } = string.Empty;
    public bool Active { get; set; }
}

public sealed class ClinicSettings
{
    public string ClinicName { get; set; } = string.Empty;
    public string BrandName { get; set; } = string.Empty;
    public string Tagline { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string AccentColor { get; set; } = string.Empty;
    public int[] OpenDays { get; set; } = [];
    public string OpenTime { get; set; } = string.Empty;
    public string CloseTime { get; set; } = string.Empty;
    public int SlotInterval { get; set; }
    public List<ClinicService> Services { get; set; } = [];
    public List<ClinicProvider> Providers { get; set; } = [];
}
