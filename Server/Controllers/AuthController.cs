using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Server.Data;
using Server.Dtos;
using Server.Models;
using Server.Services;

namespace Server.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly PasswordHasher _hasher;
    private readonly TokenService _tokens;

    public AuthController(AppDbContext db, PasswordHasher hasher, TokenService tokens)
    {
        _db = db;
        _hasher = hasher;
        _tokens = tokens;
    }

    /// <summary>Регистрация нового пользователя.</summary>
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        if (await _db.Users.AnyAsync(u => u.Email == email))
            return Conflict(new { message = "Пользователь с таким email уже существует." });

        var (hash, salt) = _hasher.Hash(request.Password);

        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = email,
            FullName = request.FullName.Trim(),
            PasswordHash = hash,
            PasswordSalt = salt,
            Role = request.Role,
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        return Ok(BuildAuthResponse(user));
    }

    /// <summary>Вход по email и паролю, возвращает JWT.</summary>
    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.SingleOrDefaultAsync(u => u.Email == email);

        // Одинаковый ответ для "нет пользователя" и "неверный пароль",
        // чтобы не раскрывать существование аккаунта.
        if (user is null || !_hasher.Verify(request.Password, user.PasswordHash, user.PasswordSalt))
            return Unauthorized(new { message = "Неверный email или пароль." });

        return Ok(BuildAuthResponse(user));
    }

    /// <summary>Данные текущего пользователя.</summary>
    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<AuthResponse>> Me()
    {
        var user = await _db.Users.FindAsync(User.GetUserId());
        return user is null ? Unauthorized() : Ok(BuildAuthResponse(user));
    }

    /// <summary>Обновление профиля (имя). Возвращает новый токен с актуальными данными.</summary>
    [Authorize]
    [HttpPut("profile")]
    public async Task<ActionResult<AuthResponse>> UpdateProfile(UpdateProfileRequest request)
    {
        var user = await _db.Users.FindAsync(User.GetUserId());
        if (user is null) return Unauthorized();

        user.FullName = request.FullName.Trim();
        await _db.SaveChangesAsync();

        return Ok(BuildAuthResponse(user));
    }

    /// <summary>Смена пароля текущего пользователя.</summary>
    [Authorize]
    [HttpPut("password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request)
    {
        var user = await _db.Users.FindAsync(User.GetUserId());
        if (user is null) return Unauthorized();

        if (!_hasher.Verify(request.CurrentPassword, user.PasswordHash, user.PasswordSalt))
            return BadRequest(new { message = "Текущий пароль неверен." });

        var (hash, salt) = _hasher.Hash(request.NewPassword);
        user.PasswordHash = hash;
        user.PasswordSalt = salt;
        await _db.SaveChangesAsync();

        return NoContent();
    }

    private AuthResponse BuildAuthResponse(User user)
    {
        var (token, expiresAt) = _tokens.CreateToken(user);
        return new AuthResponse(token, expiresAt, user.Id, user.Email, user.FullName, user.Role);
    }
}
