using AppointmentBooking.Api.Models;

namespace AppointmentBooking.Api.Services;

public sealed class InMemoryClinicStore
{
    private readonly List<Appointment> _appointments;
    private readonly List<EmailNotification> _notifications = [];
    private ClinicSettings _settings = CreateDefaultSettings();

    public InMemoryClinicStore()
    {
        _appointments = SeedAppointments();
    }

    public List<Appointment> ListAppointments() => _appointments
        .OrderBy(appointment => appointment.Date)
        .ThenBy(appointment => appointment.Time)
        .Select(Copy)
        .ToList();

    public ClinicSettings GetSettings() => Copy(_settings);

    public ClinicSettings SaveSettings(ClinicSettings settings)
    {
        _settings = Copy(settings);
        return GetSettings();
    }

    public List<EmailNotification> ListNotifications() => _notifications
        .OrderByDescending(notification => notification.CreatedAt)
        .Select(Copy)
        .ToList();

    public Appointment? FindAppointment(string id) => _appointments
        .FirstOrDefault(appointment => appointment.Id == id) is { } appointment
            ? Copy(appointment)
            : null;

    public string? ValidateAppointment(NewAppointment input)
    {
        var service = _settings.Services.FirstOrDefault(item =>
            item.Active && item.Name == input.VisitType && item.Duration == input.Duration);
        if (service is null)
            return "That appointment type is no longer available. Refresh and choose another service.";

        if (!_settings.Providers.Any(provider => provider.Active && provider.Id == input.ProviderId))
            return "That clinician is no longer available. Refresh and choose another clinician.";

        if (!DateOnly.TryParseExact(input.Date, "yyyy-MM-dd", out var date) ||
            date < DateOnly.FromDateTime(DateTime.Today))
            return "Choose a valid date from today onward.";

        if (!TimeOnly.TryParseExact(input.Time, "HH:mm", out var time))
            return "Choose a valid appointment time.";

        if (!_settings.OpenDays.Contains((int)date.DayOfWeek))
            return "The clinic is closed on the selected day.";

        if (!TimeOnly.TryParseExact(_settings.OpenTime, "HH:mm", out var opening) ||
            !TimeOnly.TryParseExact(_settings.CloseTime, "HH:mm", out var closing) ||
            _settings.SlotInterval <= 0)
            return "The clinic schedule is not configured correctly.";

        var requestedStart = time.Hour * 60 + time.Minute;
        var openingMinutes = opening.Hour * 60 + opening.Minute;
        var closingMinutes = closing.Hour * 60 + closing.Minute;
        if (requestedStart < openingMinutes || requestedStart + input.Duration > closingMinutes ||
            (requestedStart - openingMinutes) % _settings.SlotInterval != 0)
            return "Choose an available time during clinic hours.";

        if (HasConflict(input.Date, requestedStart, input.Duration, input.ProviderId))
            return "That time was just booked. Please choose another slot.";

        return null;
    }

    public Appointment CreateAppointment(NewAppointment input)
    {
        var appointment = new Appointment
        {
            Id = $"apt-{Guid.NewGuid():N}"[..16],
            ClientName = input.ClientName,
            Email = input.Email,
            Phone = input.Phone,
            VisitType = input.VisitType,
            Reason = input.Reason,
            Date = input.Date,
            Time = input.Time,
            Duration = input.Duration,
            ProviderId = input.ProviderId,
            Status = "pending",
            CreatedAt = DateTimeOffset.UtcNow
        };
        _appointments.Add(appointment);
        QueueNotification(appointment, "We received your appointment request");
        return Copy(appointment);
    }

    public Appointment? UpdateStatus(string id, string status)
    {
        var appointment = _appointments.FirstOrDefault(item => item.Id == id);
        if (appointment is null) return null;
        appointment.Status = status;
        if (status == "confirmed") QueueNotification(appointment, "Your appointment is confirmed");
        if (status == "cancelled") QueueNotification(appointment, "Your appointment has been cancelled");
        return Copy(appointment);
    }

    public bool UpdateClientDetails(UpdateClientDetails input)
    {
        var matches = _appointments.Where(appointment =>
            appointment.Email.Equals(input.Email, StringComparison.OrdinalIgnoreCase)).ToList();
        if (matches.Count == 0) return false;
        foreach (var appointment in matches)
        {
            appointment.ClientName = input.ClientName;
            appointment.Phone = input.Phone;
        }
        return true;
    }

    public List<string> GetAvailableSlots(string date, int duration, string? providerId)
    {
        if (!DateOnly.TryParseExact(date, "yyyy-MM-dd", out var parsedDate) ||
            !_settings.OpenDays.Contains((int)parsedDate.DayOfWeek) || duration <= 0 ||
            !TimeOnly.TryParseExact(_settings.OpenTime, "HH:mm", out var opening) ||
            !TimeOnly.TryParseExact(_settings.CloseTime, "HH:mm", out var closing))
            return [];

        var open = opening.Hour * 60 + opening.Minute;
        var close = closing.Hour * 60 + closing.Minute;
        var interval = Math.Max(15, _settings.SlotInterval);
        var slots = new List<string>();
        for (var minutes = open; minutes + duration <= close; minutes += interval)
        {
            var hasConflict = _appointments.Any(appointment =>
            {
                if (appointment.Date != date || appointment.Status == "cancelled" ||
                    (providerId is not null && appointment.ProviderId != providerId)) return false;
                if (!TimeOnly.TryParseExact(appointment.Time, "HH:mm", out var existing)) return false;
                var start = existing.Hour * 60 + existing.Minute;
                return minutes < start + appointment.Duration && minutes + duration > start;
            });
            if (!hasConflict)
                slots.Add($"{minutes / 60:00}:{minutes % 60:00}");
        }
        return slots;
    }

    public int GetAvailableSlotCount(int days)
    {
        var visitDuration = _settings.Services.FirstOrDefault(service => service.Active)?.Duration ?? 30;
        var providers = _settings.Providers.Where(provider => provider.Active).ToList();
        var total = 0;
        for (var offset = 0; offset < days; offset++)
        {
            var date = DateOnly.FromDateTime(DateTime.Today.AddDays(offset)).ToString("yyyy-MM-dd");
            foreach (var provider in providers)
                total += GetAvailableSlots(date, visitDuration, provider.Id).Count;
        }
        return total;
    }

    private bool HasConflict(string date, int requestedStart, int duration, string providerId) =>
        _appointments.Any(appointment =>
        {
            if (appointment.Date != date || appointment.Status == "cancelled" ||
                appointment.ProviderId != providerId ||
                !TimeOnly.TryParseExact(appointment.Time, "HH:mm", out var existing)) return false;
            var existingStart = existing.Hour * 60 + existing.Minute;
            return requestedStart < existingStart + appointment.Duration &&
                requestedStart + duration > existingStart;
        });

    private void QueueNotification(Appointment appointment, string subject) => _notifications.Insert(0, new EmailNotification
    {
        Id = $"email-{Guid.NewGuid():N}"[..18],
        Recipient = appointment.Email,
        Subject = subject,
        AppointmentId = appointment.Id,
        CreatedAt = DateTimeOffset.UtcNow,
        Delivery = "Queued"
    });

    private static ClinicSettings CreateDefaultSettings() => new()
    {
        ClinicName = "Willow Creek Clinic",
        BrandName = "wellnest",
        Tagline = "Thoughtful care, close to home.",
        Phone = "(415) 555-0100",
        Address = "248 Willow Creek Road, San Francisco, CA",
        AccentColor = "#527f6d",
        OpenDays = [1, 2, 3, 4, 5],
        OpenTime = "09:00",
        CloseTime = "17:00",
        SlotInterval = 30,
        Services =
        [
            new() { Id = "general", Name = "General consultation", Duration = 30, Description = "For new concerns, check-ups, or general care.", Active = true },
            new() { Id = "follow-up", Name = "Follow-up visit", Duration = 20, Description = "A shorter visit to review your care plan.", Active = true },
            new() { Id = "new-patient", Name = "New patient visit", Duration = 45, Description = "A longer first appointment to get to know you.", Active = true }
        ],
        Providers =
        [
            new() { Id = "dr-carter", Name = "Dr. Michelle Carter", Specialty = "Family medicine", Active = true },
            new() { Id = "dr-lee", Name = "Dr. Jordan Lee", Specialty = "Primary care", Active = true }
        ]
    };

    private static List<Appointment> SeedAppointments()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var created = DateTimeOffset.UtcNow;
        Appointment Seed(string id, string name, string email, string phone, string type,
            string reason, int dayOffset, string time, int duration, string provider, string status) => new()
        {
            Id = id, ClientName = name, Email = email, Phone = phone, VisitType = type,
            Reason = reason, Date = today.AddDays(dayOffset).ToString("yyyy-MM-dd"), Time = time,
            Duration = duration, ProviderId = provider, Status = status, CreatedAt = created
        };

        return
        [
            Seed("apt-1001", "Olivia Rhye", "olivia.rhye@email.com", "+1 (415) 555-0132", "General consultation", "Annual check-up", 0, "09:30", 30, "dr-carter", "confirmed"),
            Seed("apt-1002", "Phoenix Baker", "phoenix.baker@email.com", "+1 (415) 555-0184", "Follow-up visit", "Review recent test results", 0, "11:00", 20, "dr-lee", "pending"),
            Seed("apt-1003", "Lana Steiner", "lana.steiner@email.com", "+1 (415) 555-0167", "General consultation", "Persistent headaches", 0, "13:30", 30, "dr-carter", "confirmed"),
            Seed("apt-1004", "Demi Wilkinson", "demi.wilkinson@email.com", "+1 (415) 555-0116", "New patient visit", "First visit", 1, "10:00", 45, "dr-lee", "pending"),
            Seed("apt-1005", "Candice Wu", "candice.wu@email.com", "+1 (415) 555-0173", "Follow-up visit", "Medication check-in", -2, "14:00", 20, "dr-carter", "completed"),
            Seed("apt-1006", "Natali Craig", "natali.craig@email.com", "+1 (415) 555-0154", "General consultation", "Seasonal allergies", -1, "15:00", 30, "dr-lee", "cancelled")
        ];
    }

    private static Appointment Copy(Appointment value) => new()
    {
        Id = value.Id, ClientName = value.ClientName, Email = value.Email, Phone = value.Phone,
        VisitType = value.VisitType, Reason = value.Reason, Date = value.Date, Time = value.Time,
        Duration = value.Duration, ProviderId = value.ProviderId, Status = value.Status,
        CreatedAt = value.CreatedAt
    };

    private static EmailNotification Copy(EmailNotification value) => new()
    {
        Id = value.Id, Recipient = value.Recipient, Subject = value.Subject,
        AppointmentId = value.AppointmentId, CreatedAt = value.CreatedAt, Delivery = value.Delivery
    };

    private static ClinicSettings Copy(ClinicSettings value) => new()
    {
        ClinicName = value.ClinicName, BrandName = value.BrandName, Tagline = value.Tagline,
        Phone = value.Phone, Address = value.Address, AccentColor = value.AccentColor,
        OpenDays = [.. value.OpenDays], OpenTime = value.OpenTime, CloseTime = value.CloseTime,
        SlotInterval = value.SlotInterval,
        Services = value.Services.Select(service => new ClinicService
        {
            Id = service.Id, Name = service.Name, Duration = service.Duration,
            Description = service.Description, Active = service.Active
        }).ToList(),
        Providers = value.Providers.Select(provider => new ClinicProvider
        {
            Id = provider.Id, Name = provider.Name, Specialty = provider.Specialty, Active = provider.Active
        }).ToList()
    };
}
