using System.ComponentModel.DataAnnotations;

namespace Server.Models;

/// <summary>
/// Пользователь системы. Пароль никогда не хранится в открытом виде —
/// только соль и PBKDF2-хэш (см. <see cref="Services.PasswordHasher"/>).
/// </summary>
public class User
{
    public Guid Id { get; set; }

    [MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    [MaxLength(128)]
    public string FullName { get; set; } = string.Empty;

    /// <summary>Base64-хэш пароля (PBKDF2).</summary>
    public string PasswordHash { get; set; } = string.Empty;

    /// <summary>Base64-соль, уникальная для каждого пользователя.</summary>
    public string PasswordSalt { get; set; } = string.Empty;

    public UserRole Role { get; set; } = UserRole.Participant;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    // Навигационные свойства
    public ICollection<Event> OrganizedEvents { get; set; } = new List<Event>();
    public ICollection<Registration> Registrations { get; set; } = new List<Registration>();
}
