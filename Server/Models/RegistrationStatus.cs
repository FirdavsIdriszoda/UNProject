namespace Server.Models;

/// <summary>
/// Статус заявки участника на мероприятие.
/// </summary>
public enum RegistrationStatus
{
    /// <summary>Заявка подтверждена, место за участником закреплено.</summary>
    Confirmed = 0,

    /// <summary>Лист ожидания: мест не было на момент регистрации.</summary>
    Waitlisted = 1,

    /// <summary>Участник отменил свою заявку.</summary>
    Cancelled = 2,
}
