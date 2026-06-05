using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Server.Data;
using Server.Dtos;
using Server.Models;
using Server.Services;

namespace Server.Controllers;

[ApiController]
[Route("api/events")]
public class EventsController : ControllerBase
{
    private readonly AppDbContext _db;

    public EventsController(AppDbContext db) => _db = db;

    /// <summary>Список всех мероприятий (публично). Поддерживает поиск по названию.</summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<EventResponse>>> GetAll([FromQuery] string? search)
    {
        var query = _db.Events
            .Include(e => e.Organizer)
            .Include(e => e.Registrations)
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(e => e.Title.ToLower().Contains(term));
        }

        var events = await query.OrderBy(e => e.StartsAtUtc).ToListAsync();
        return Ok(events.Select(ToResponse));
    }

    /// <summary>Одно мероприятие по идентификатору (публично).</summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<EventResponse>> GetById(Guid id)
    {
        var ev = await _db.Events
            .Include(e => e.Organizer)
            .Include(e => e.Registrations)
            .AsNoTracking()
            .SingleOrDefaultAsync(e => e.Id == id);

        return ev is null ? NotFound() : Ok(ToResponse(ev));
    }

    /// <summary>Создание мероприятия. Только организатор или администратор.</summary>
    [Authorize(Roles = "Organizer,Admin")]
    [HttpPost]
    public async Task<ActionResult<EventResponse>> Create(EventCreateRequest request)
    {
        if (request.EndsAtUtc <= request.StartsAtUtc)
            return BadRequest(new { message = "Время окончания должно быть позже времени начала." });

        var ev = new Event
        {
            Id = Guid.NewGuid(),
            Title = request.Title.Trim(),
            Description = request.Description,
            Location = request.Location,
            StartsAtUtc = AsUtc(request.StartsAtUtc),
            EndsAtUtc = AsUtc(request.EndsAtUtc),
            Capacity = request.Capacity,
            OrganizerId = User.GetUserId(),
        };

        _db.Events.Add(ev);
        await _db.SaveChangesAsync();

        // Подгружаем организатора для ответа.
        await _db.Entry(ev).Reference(e => e.Organizer).LoadAsync();

        return CreatedAtAction(nameof(GetById), new { id = ev.Id }, ToResponse(ev));
    }

    /// <summary>Редактирование. Только владелец-организатор или администратор.</summary>
    [Authorize(Roles = "Organizer,Admin")]
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<EventResponse>> Update(Guid id, EventUpdateRequest request)
    {
        var ev = await _db.Events
            .Include(e => e.Organizer)
            .Include(e => e.Registrations)
            .SingleOrDefaultAsync(e => e.Id == id);

        if (ev is null) return NotFound();
        if (!CanManage(ev)) return Forbid();

        if (request.EndsAtUtc <= request.StartsAtUtc)
            return BadRequest(new { message = "Время окончания должно быть позже времени начала." });

        ev.Title = request.Title.Trim();
        ev.Description = request.Description;
        ev.Location = request.Location;
        ev.StartsAtUtc = AsUtc(request.StartsAtUtc);
        ev.EndsAtUtc = AsUtc(request.EndsAtUtc);
        ev.Capacity = request.Capacity;

        await _db.SaveChangesAsync();
        return Ok(ToResponse(ev));
    }

    /// <summary>Удаление. Только владелец-организатор или администратор.</summary>
    [Authorize(Roles = "Organizer,Admin")]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var ev = await _db.Events.FindAsync(id);
        if (ev is null) return NotFound();
        if (!CanManage(ev)) return Forbid();

        _db.Events.Remove(ev);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>Список участников мероприятия. Только владелец-организатор или администратор.</summary>
    [Authorize(Roles = "Organizer,Admin")]
    [HttpGet("{id:guid}/participants")]
    public async Task<ActionResult<IEnumerable<ParticipantResponse>>> GetParticipants(Guid id)
    {
        var ev = await _db.Events.AsNoTracking().SingleOrDefaultAsync(e => e.Id == id);
        if (ev is null) return NotFound();
        if (!CanManage(ev)) return Forbid();

        var participants = await _db.Registrations
            .Where(r => r.EventId == id)
            .Include(r => r.User)
            .AsNoTracking()
            .OrderBy(r => r.CreatedAtUtc)
            .Select(r => new ParticipantResponse(
                r.Id, r.UserId, r.User!.FullName, r.User.Email, r.Status, r.CreatedAtUtc))
            .ToListAsync();

        return Ok(participants);
    }

    /// <summary>Проверка прав: администратор может всё, организатор — только свои события.</summary>
    private bool CanManage(Event ev)
    {
        if (User.IsInRole(nameof(UserRole.Admin))) return true;
        return ev.OrganizerId == User.GetUserId();
    }

    /// <summary>Трактуем входящую дату как UTC (Npgsql требует Kind=Utc для timestamptz).</summary>
    private static DateTime AsUtc(DateTime value) =>
        value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);

    private static EventResponse ToResponse(Event e)
    {
        var confirmed = e.Registrations.Count(r => r.Status == RegistrationStatus.Confirmed);
        // -1 означает "без ограничения по местам" (Capacity == 0).
        var available = e.Capacity == 0 ? -1 : Math.Max(0, e.Capacity - confirmed);

        return new EventResponse(
            e.Id, e.Title, e.Description, e.Location,
            e.StartsAtUtc, e.EndsAtUtc, e.Capacity,
            confirmed, available,
            e.OrganizerId, e.Organizer?.FullName ?? string.Empty);
    }
}
