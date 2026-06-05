using System.ComponentModel.DataAnnotations;
using Server.Models;

namespace Server.Dtos;

public record RegisterRequest(
    [Required, EmailAddress, MaxLength(256)] string Email,
    [Required, MaxLength(128)] string FullName,
    [Required, MinLength(8), MaxLength(128)] string Password,
    UserRole Role = UserRole.Participant);

public record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password);

public record UpdateProfileRequest(
    [Required, MaxLength(128)] string FullName);

public record ChangePasswordRequest(
    [Required] string CurrentPassword,
    [Required, MinLength(8), MaxLength(128)] string NewPassword);

public record AuthResponse(
    string Token,
    DateTime ExpiresAtUtc,
    Guid UserId,
    string Email,
    string FullName,
    UserRole Role);
