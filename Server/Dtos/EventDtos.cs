using System.ComponentModel.DataAnnotations;

namespace Server.Dtos;

public record EventCreateRequest(
    [Required, MaxLength(200)] string Title,
    [MaxLength(4000)] string Description,
    [MaxLength(300)] string Location,
    DateTime StartsAtUtc,
    DateTime EndsAtUtc,
    [Range(0, int.MaxValue)] int Capacity);

public record EventUpdateRequest(
    [Required, MaxLength(200)] string Title,
    [MaxLength(4000)] string Description,
    [MaxLength(300)] string Location,
    DateTime StartsAtUtc,
    DateTime EndsAtUtc,
    [Range(0, int.MaxValue)] int Capacity);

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
