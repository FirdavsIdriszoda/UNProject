namespace Server.Models;

/// <summary>
/// Заявка пользователя на участие в мероприятии.
/// Уникальна по паре (UserId, EventId) — повторно зарегистрироваться нельзя.
/// </summary>
public class Registration
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }
    public User? User { get; set; }

    public Guid EventId { get; set; }
    public Event? Event { get; set; }

    public RegistrationStatus Status { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
