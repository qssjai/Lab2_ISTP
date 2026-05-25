using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TattooStudio.API.Data;
using TattooStudio.API.Models;

namespace TattooStudio.API.Controllers;

public class CreateSessionDto
{
    public string Title { get; set; } = string.Empty;
    public DateTime ScheduledAt { get; set; }
    public int ClientId { get; set; }
    public int MasterId { get; set; }
    public int? SketchId { get; set; }
}

[ApiController]
[Route("api/[controller]")]
public class SessionsController : ControllerBase
{
    private readonly TattooContext _context;

    private static readonly Dictionary<string, List<string>> AllowedTransitions = new()
    {
        ["Pending"] = new List<string> { "Confirmed", "Cancelled" },
        ["Confirmed"] = new List<string> { "Completed", "Cancelled" },
        ["Completed"] = new List<string>(),
        ["Cancelled"] = new List<string>()
    };

    public SessionsController(TattooContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var sessions = await _context.Sessions
            .Select(s => new
            {
                s.Id,
                s.Title,
                s.Status,
                s.ScheduledAt,
                Client = new { s.Client.Id, s.Client.Name, s.Client.Phone },
                Master = new { s.Master.Id, s.Master.Name },
                Sketch = s.SketchId.HasValue ? new { s.Sketch!.Id, s.Sketch.Name } : null
            }).ToListAsync();

        return Ok(sessions);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var session = await _context.Sessions
            .Select(s => new
            {
                s.Id,
                s.Title,
                s.Status,
                s.ScheduledAt,
                Client = new { s.Client.Id, s.Client.Name, s.Client.Phone },
                Master = new { s.Master.Id, s.Master.Name },
                Sketch = s.SketchId.HasValue ? new { s.Sketch!.Id, s.Sketch.Name } : null
            })
            .FirstOrDefaultAsync(s => s.Id == id);

        if (session == null)
            return NotFound($"Сеанс з ID={id} не знайдено.");

        return Ok(session);
    }

    [HttpPost]
    [HttpPost]
    public async Task<IActionResult> Create(CreateSessionDto dto)
    {
        // ПРИМУСОВИЙ ПЕРЕКЛАД У UTC ДЛЯ POSTGRESQL ✨
        dto.ScheduledAt = DateTime.SpecifyKind(dto.ScheduledAt, DateTimeKind.Utc);

        if (!await _context.Clients.AnyAsync(c => c.Id == dto.ClientId))
            return NotFound($"Клієнта з ID={dto.ClientId} не знайдено.");
        if (!await _context.Masters.AnyAsync(m => m.Id == dto.MasterId))
            return NotFound($"Майстра з ID={dto.MasterId} не знайдено.");

        {
            var sketch = await _context.Sketches.FindAsync(dto.SketchId.Value);
            if (sketch == null)
                return NotFound($"Ескіз з ID={dto.SketchId} не знайдено.");

            if (sketch.MasterId != dto.MasterId)
                return BadRequest("Обраний ескіз належить іншому майстру. Запис можливий тільки до автора.");
        }

        if (dto.ScheduledAt <= DateTime.UtcNow)
            return BadRequest("Дата сеансу повинна бути в майбутньому.");
        // супер-перевірка вікна зайнятості (±2 години)
        var conflictWindow = TimeSpan.FromHours(2);
        bool masterBusy = await _context.Sessions.AnyAsync(s =>
            s.MasterId == dto.MasterId &&
            s.Status != "Cancelled" &&
            Math.Abs((s.ScheduledAt - dto.ScheduledAt).TotalMinutes) < conflictWindow.TotalMinutes);

        if (masterBusy)
            return Conflict("Майстер вже має сеанс у цей час. Оберіть інший час (мінімум 2 години різниці).");

        var session = new Session
        {
            Title = dto.Title.Trim(),
            ScheduledAt = dto.ScheduledAt,
            ClientId = dto.ClientId,
            MasterId = dto.MasterId,
            SketchId = dto.SketchId,
            Status = "Pending"
        };

        _context.Sessions.Add(session);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = session.Id }, session);
    }

    [HttpPatch("{id}/status")]
    public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateStatusDto dto)
    {
        // Завантажуємо сеанс разом із даними про ескіз із бази даних
        var session = await _context.Sessions
            .Include(s => s.Sketch)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (session == null)
            return NotFound($"Сеанс з ID={id} не знайдено.");

        if (!AllowedTransitions.ContainsKey(dto.Status))
            return BadRequest($"Невідомий статус '{dto.Status}'.");

        if (!AllowedTransitions[session.Status].Contains(dto.Status))
            return BadRequest($"Неможливо змінити статус з '{session.Status}' на '{dto.Status}'.");

        session.Status = dto.Status;

        // АВТОМАТИЧНИЙ ТРИГЕР: якщо сеанс завершено, ховаємо ескіз із головної сторінки
        if (dto.Status == "Completed" && session.Sketch != null)
        {
            session.Sketch.IsApproved = false; // Знімаємо з публікації
        }

        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpPatch("{id}/reschedule")]
    public async Task<IActionResult> Reschedule(int id, [FromBody] DateTime newTime)
    {
        // ПРИМУСОВИЙ ПЕРЕКЛАД У UTC ДЛЯ POSTGRESQL 
        newTime = DateTime.SpecifyKind(newTime, DateTimeKind.Utc);

        var session = await _context.Sessions.FindAsync(id);
        if (session == null)
            return NotFound($"Сеанс з ID={id} не знайдено.");

        if (session.Status == "Completed" || session.Status == "Cancelled")
            return BadRequest($"Неможливо перенести сеанс зі статусом '{session.Status}'.");

        if (newTime <= DateTime.UtcNow)
            return BadRequest("Новий час сеансу повинен бути в майбутньому.");

        var conflictWindow = TimeSpan.FromHours(2);
        bool masterBusy = await _context.Sessions.AnyAsync(s =>
            s.MasterId == session.MasterId &&
            s.Id != id &&
            s.Status != "Cancelled" &&
            Math.Abs((s.ScheduledAt - newTime).TotalMinutes) < conflictWindow.TotalMinutes);

        if (masterBusy)
            return Conflict("Майстер вже має сеанс у цей час. Оберіть інший час.");

        session.ScheduledAt = newTime;
        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var session = await _context.Sessions.FindAsync(id);
        if (session == null)
            return NotFound($"Сеанс з ID={id} не знайдено.");

        if (session.Status == "Confirmed")
            return Conflict("Неможливо видалити підтверджений сеанс. Спочатку скасуйте його.");

        _context.Sessions.Remove(session);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    public class UpdateStatusDto
    {
        public string Status { get; set; } = string.Empty;
    }
}