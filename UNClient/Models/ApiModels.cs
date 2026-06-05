namespace UNClient.Models;

// Значения должны совпадать с серверными enum-ами (сериализуются как числа).
public enum UserRole
{
    Participant = 0,
    Organizer = 1,
    Admin = 2,
}

public enum RegistrationStatus
{
    Confirmed = 0,
    Waitlisted = 1,
    Cancelled = 2,
}

// --- Auth ---
public class RegisterRequest
{
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public UserRole Role { get; set; } = UserRole.Participant;
}

public class LoginRequest
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public record AuthResponse(
    string Token,
    DateTime ExpiresAtUtc,
    Guid UserId,
    string Email,
    string FullName,
    UserRole Role);

public class UpdateProfileRequest
{
    public string FullName { get; set; } = string.Empty;
}

public class ChangePasswordRequest
{
    public string CurrentPassword { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
}

// --- Events ---
public class EventFormModel
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public DateTime StartsAtUtc { get; set; } = DateTime.UtcNow.Date.AddDays(7).AddHours(10);
    public DateTime EndsAtUtc { get; set; } = DateTime.UtcNow.Date.AddDays(7).AddHours(18);
    public int Capacity { get; set; }
}

public record EventResponse(
    Guid Id,
    string Title,
    string Description,
    string Location,
    DateTime StartsAtUtc,
    DateTime EndsAtUtc,
    int Capacity,
    int ConfirmedCount,
    int AvailableSeats,
    Guid OrganizerId,
    string OrganizerName);

// --- Registrations ---
public record RegistrationResponse(
    Guid Id,
    Guid EventId,
    string EventTitle,
    DateTime EventStartsAtUtc,
    string EventLocation,
    RegistrationStatus Status,
    DateTime CreatedAtUtc);

public record ParticipantResponse(
    Guid RegistrationId,
    Guid UserId,
    string FullName,
    string Email,
    RegistrationStatus Status,
    DateTime CreatedAtUtc);
