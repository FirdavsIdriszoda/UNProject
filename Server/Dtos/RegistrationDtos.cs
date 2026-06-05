using Server.Models;

namespace Server.Dtos;

/// <summary>Заявка с точки зрения участника (мои билеты).</summary>
public record RegistrationResponse(
    Guid Id,
    Guid EventId,
    string EventTitle,
    DateTime EventStartsAtUtc,
    string EventLocation,
    RegistrationStatus Status,
    DateTime CreatedAtUtc);

/// <summary>Участник с точки зрения организатора (список на мероприятие).</summary>
public record ParticipantResponse(
    Guid RegistrationId,
    Guid UserId,
    string FullName,
    string Email,
    RegistrationStatus Status,
    DateTime CreatedAtUtc);
