using System.ComponentModel.DataAnnotations;

namespace Server.Models;

/// <summary>
/// Мероприятие, на которое можно зарегистрироваться.
/// </summary>
public class Event
{
    public Guid Id { get; set; }

    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(4000)]
    public string Description { get; set; } = string.Empty;

    [MaxLength(300)]
    public string Location { get; set; } = string.Empty;

    /// <summary>Время начала мероприятия (UTC).</summary>
    public DateTime StartsAtUtc { get; set; }

    /// <summary>Время окончания мероприятия (UTC).</summary>
    public DateTime EndsAtUtc { get; set; }

    /// <summary>Максимальное число мест. 0 = без ограничения.</summary>
    public int Capacity { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    // Организатор события
    public Guid OrganizerId { get; set; }
    public User? Organizer { get; set; }

    public ICollection<Registration> Registrations { get; set; } = new List<Registration>();
}
