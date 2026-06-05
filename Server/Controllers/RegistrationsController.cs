using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Server.Data;
using Server.Dtos;
using Server.Models;
using Server.Services;

namespace Server.Controllers;

[ApiController]
[Authorize]
public class RegistrationsController : ControllerBase
{
    private readonly AppDbContext _db;

    public RegistrationsController(AppDbContext db) => _db = db;

    /// <summary>
    /// Регистрация текущего пользователя на мероприятие.
    /// Если мест нет — заявка уходит в лист ожидания (Waitlisted).
    /// </summary>
    [HttpPost("api/events/{eventId:guid}/registrations")]
    public async Task<ActionResult<RegistrationResponse>> Register(Guid eventId)
    {
        var userId = User.GetUserId();

        var ev = await _db.Events
            .Include(e => e.Registrations)
            .SingleOrDefaultAsync(e => e.Id == eventId);

        if (ev is null) return NotFound(new { message = "Мероприятие не найдено." });

        if (ev.StartsAtUtc <= DateTime.UtcNow)
            return BadRequest(new { message = "Регистрация на уже начавшееся мероприятие невозможна." });

        var existing = ev.Registrations.FirstOrDefault(r => r.UserId == userId);

        // Активная заявка уже есть — повторно регистрироваться нельзя.
        if (existing is not null && existing.Status != RegistrationStatus.Cancelled)
            return Conflict(new { message = "Вы уже зарегистрированы на это мероприятие." });

        var confirmed = ev.Registrations.Count(r => r.Status == RegistrationStatus.Confirmed);
        var status = ev.Capacity == 0 || confirmed < ev.Capacity
            ? RegistrationStatus.Confirmed
            : RegistrationStatus.Waitlisted;

        Registration registration;
        if (existing is not null)
        {
            // Переиспользуем ранее отменённую заявку (строка уникальна по UserId+EventId).
            existing.Status = status;
            existing.CreatedAtUtc = DateTime.UtcNow; // повторная запись встаёт в конец листа ожидания
            registration = existing;
        }
        else
        {
            registration = new Registration
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                EventId = eventId,
                Status = status,
            };
            _db.Registrations.Add(registration);
        }

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Сработал уникальный индекс (UserId, EventId) при гонке параллельных заявок.
            return Conflict(new { message = "Вы уже зарегистрированы на это мероприятие." });
        }

        return Ok(new RegistrationResponse(
            registration.Id, ev.Id, ev.Title, ev.StartsAtUtc, ev.Location,
            registration.Status, registration.CreatedAtUtc));
    }

    /// <summary>Заявки текущего пользователя («Мои билеты»).</summary>
    [HttpGet("api/registrations/me")]
    public async Task<ActionResult<IEnumerable<RegistrationResponse>>> MyRegistrations()
    {
        var userId = User.GetUserId();

        var items = await _db.Registrations
            .Where(r => r.UserId == userId)
            .Include(r => r.Event)
            .AsNoTracking()
            .OrderByDescending(r => r.CreatedAtUtc)
            .Select(r => new RegistrationResponse(
                r.Id, r.EventId, r.Event!.Title, r.Event.StartsAtUtc, r.Event.Location,
                r.Status, r.CreatedAtUtc))
            .ToListAsync();

        return Ok(items);
    }

    /// <summary>
    /// Отмена своей заявки. Освободившееся место переходит первому
    /// участнику из листа ожидания.
    /// </summary>
    [HttpDelete("api/registrations/{id:guid}")]
    public async Task<IActionResult> Cancel(Guid id)
    {
        var userId = User.GetUserId();

        var registration = await _db.Registrations
            .Include(r => r.Event)
            .SingleOrDefaultAsync(r => r.Id == id);

        if (registration is null) return NotFound();
        if (registration.UserId != userId) return Forbid();

        bool freedConfirmedSeat = registration.Status == RegistrationStatus.Confirmed;
        registration.Status = RegistrationStatus.Cancelled;

        // Продвигаем лист ожидания, если освободилось подтверждённое место.
        if (freedConfirmedSeat && registration.Event is { } ev)
        {
            var next = await _db.Registrations
                .Where(r => r.EventId == ev.Id && r.Status == RegistrationStatus.Waitlisted)
                .OrderBy(r => r.CreatedAtUtc)
                .FirstOrDefaultAsync();

            if (next is not null)
                next.Status = RegistrationStatus.Confirmed;
        }

        await _db.SaveChangesAsync();
        return NoContent();
    }
}
