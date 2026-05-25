using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TattooStudio.API.Data;
using TattooStudio.API.Models;

namespace TattooStudio.API.Controllers;

public class CreateMasterDto
{
    public string Name { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public int Experience { get; set; }
    public string? PhotoUrl { get; set; }
    public List<int> StyleIds { get; set; } = new();
}

public class UpdateMasterDto
{
    public string Name { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public int Experience { get; set; }
}

public class UpdatePhotoDto
{
    public string PhotoUrl { get; set; } = string.Empty;
}

[ApiController]
[Route("api/[controller]")]
public class MastersController : ControllerBase
{
    private readonly TattooContext _context;
    private readonly IWebHostEnvironment _env; // Додаємо для надійної роботи з wwwroot

    public MastersController(TattooContext context, IWebHostEnvironment env)
    {
        _context = context;
        _env = env;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] int? styleId)
    {
        var query = _context.Masters.AsQueryable();

        if (styleId.HasValue)
            query = query.Where(m => m.MasterStyles.Any(ms => ms.StyleId == styleId));

        // Формуємо чистий JSON без циклічних посилань
        var result = await query.Select(m => new
        {
            m.Id,
            m.Name,
            m.Phone,
            m.Experience,
            m.PhotoUrl,
            Styles = m.MasterStyles.Select(ms => new { ms.Style.Id, ms.Style.Name })
        }).ToListAsync();

        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var master = await _context.Masters
            .Select(m => new
            {
                m.Id,
                m.Name,
                m.Phone,
                m.Experience,
                m.PhotoUrl,
                Styles = m.MasterStyles.Select(ms => new { ms.Style.Id, ms.Style.Name })
            })
            .FirstOrDefaultAsync(m => m.Id == id);

        if (master == null)
            return NotFound($"Майстра з ID={id} не знайдено.");

        return Ok(master);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateMasterDto dto)
    {
        if (dto.Experience < 0)
            return BadRequest("Досвід не може бути від'ємним.");

        foreach (var sid in dto.StyleIds)
        {
            if (!await _context.Styles.AnyAsync(s => s.Id == sid))
                return NotFound($"Стиль з ID={sid} не знайдено.");
        }

        var master = new Master
        {
            Name = dto.Name.Trim(),
            Phone = dto.Phone.Trim(),
            Experience = dto.Experience,
            PhotoUrl = dto.PhotoUrl
        };

        _context.Masters.Add(master);
        await _context.SaveChangesAsync();

        foreach (var sid in dto.StyleIds)
            _context.MasterStyles.Add(new MasterStyle { MasterId = master.Id, StyleId = sid });

        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = master.Id }, master);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, UpdateMasterDto dto)
    {
        var master = await _context.Masters.FindAsync(id);
        if (master == null)
            return NotFound($"Майстра з ID={id} не знайдено.");

        if (dto.Experience < 0)
            return BadRequest("Досвід не може бути від'ємним.");

        master.Name = dto.Name.Trim();
        master.Phone = dto.Phone.Trim();
        master.Experience = dto.Experience;

        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpPatch("{id}/photo")]
    public async Task<IActionResult> UpdatePhoto(int id, UpdatePhotoDto dto)
    {
        var master = await _context.Masters.FindAsync(id);
        if (master == null)
            return NotFound($"Майстра з ID={id} не знайдено.");

        master.PhotoUrl = dto.PhotoUrl;
        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpPatch("{id}/styles")]
    public async Task<IActionResult> UpdateStyles(int id, [FromBody] List<int> styleIds)
    {
        var master = await _context.Masters.FindAsync(id);
        if (master == null)
            return NotFound($"Майстра з ID={id} не знайдено.");

        foreach (var sid in styleIds)
        {
            if (!await _context.Styles.AnyAsync(s => s.Id == sid))
                return NotFound($"Стиль з ID={sid} не знайдено.");
        }

        var existing = _context.MasterStyles.Where(ms => ms.MasterId == id);
        _context.MasterStyles.RemoveRange(existing);

        foreach (var sid in styleIds)
            _context.MasterStyles.Add(new MasterStyle { MasterId = id, StyleId = sid });

        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var master = await _context.Masters.FindAsync(id);
        if (master == null)
            return NotFound($"Майстра з ID={id} не знайдено.");

        // перевірка на активні сеанси перед видаленням
        bool hasActiveSessions = await _context.Sessions
            .AnyAsync(s => s.MasterId == id && (s.Status == "Pending" || s.Status == "Confirmed"));

        if (hasActiveSessions)
            return Conflict("Неможливо видалити майстра — у нього є активні сеанси.");

        _context.Masters.Remove(master);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    // Завантаження фото на сервер
    [HttpPost("upload-photo")]
    public async Task<IActionResult> UploadPhoto(IFormFile file)
    {
        if (file == null || file.Length == 0)
            return BadRequest("Файл не обрано або він порожній.");

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
        if (!allowedExtensions.Contains(ext))
            return BadRequest("Недопустимий формат файлу. Дозволено лише JPG, PNG, WEBP.");

        var fileName = $"{Guid.NewGuid()}{ext}";

        var uploadsFolder = Path.Combine(_env.WebRootPath ?? Directory.GetCurrentDirectory(), "uploads");

        if (!Directory.Exists(uploadsFolder))
            Directory.CreateDirectory(uploadsFolder);

        var filePath = Path.Combine(uploadsFolder, fileName);

        using (var stream = new FileStream(filePath, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        var relativeUrl = $"/uploads/{fileName}";
        return Ok(new { photoUrl = relativeUrl });
    }
}