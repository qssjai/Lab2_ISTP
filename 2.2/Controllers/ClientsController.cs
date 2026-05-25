using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TattooStudio.API.Data;
using TattooStudio.API.Models;

namespace TattooStudio.API.Controllers;

public class ClientUpdateDto
{
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
}

[ApiController]
[Route("api/[controller]")]
public class ClientsController : ControllerBase
{
    private readonly TattooContext _context;

    public ClientsController(TattooContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Client>>> GetAll()
    {
        return await _context.Clients.ToListAsync();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<Client>> GetById(int id)
    {
        var client = await _context.Clients.FindAsync(id);
        if (client == null)
            return NotFound($"Клієнта з ID={id} не знайдено.");

        return client;
    }

    [HttpPost]
    public async Task<ActionResult<Client>> Create(Client client)
    {
        bool emailExists = await _context.Clients
            .AnyAsync(c => c.Email.ToLower() == client.Email.ToLower().Trim());

        if (emailExists)
            return Conflict($"Клієнт з email '{client.Email}' вже існує.");

        client.Email = client.Email.ToLower().Trim();
        client.CreatedAt = DateTime.UtcNow; // Тут усе супер

        _context.Clients.Add(client);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = client.Id }, client);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, ClientUpdateDto dto)
    {
        var client = await _context.Clients.FindAsync(id);
        if (client == null)
            return NotFound($"Клієнта з ID={id} не знайдено.");

        string trimmedEmail = dto.Email.ToLower().Trim();

        // Перевірка унікальності email (крім поточного клієнта)
        bool emailTaken = await _context.Clients
            .AnyAsync(c => c.Email == trimmedEmail && c.Id != id);

        if (emailTaken)
            return Conflict($"Email '{dto.Email}' вже використовується іншим клієнтом.");

        // Оновлюємо вибірково — дата створення (CreatedAt) залишається незмінною!
        client.Name = dto.Name.Trim();
        client.Email = trimmedEmail;
        client.Phone = dto.Phone.Trim();

        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var client = await _context.Clients.FindAsync(id);
        if (client == null)
            return NotFound($"Клієнта з ID={id} не знайдено.");

        // Додаткова перевірка: чи є у клієнта активні записи?
        bool hasActiveSessions = await _context.Sessions
            .AnyAsync(s => s.ClientId == id && (s.Status == "Pending" || s.Status == "Confirmed"));

        if (hasActiveSessions)
            return Conflict("Неможливо видалити клієнта, у якого є активні або заплановані сеанси.");

        _context.Clients.Remove(client);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}