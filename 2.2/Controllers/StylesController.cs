using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TattooStudio.API.Data;
using TattooStudio.API.Models;

namespace TattooStudio.API.Controllers;

public class StyleDto
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

[ApiController]
[Route("api/[controller]")]
public class StylesController : ControllerBase
{
    private readonly TattooContext _context;

    public StylesController(TattooContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Style>>> GetAll()
    {
        return await _context.Styles.ToListAsync();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<Style>> GetById(int id)
    {
        var style = await _context.Styles.FindAsync(id);
        if (style == null)
            return NotFound($"Стиль з ID={id} не знайдено.");

        return style;
    }

    [HttpPost]
    public async Task<ActionResult<Style>> Create(StyleDto dto)
    {
        // Перевірка унікальності назви стилю 
        string trimmedName = dto.Name.Trim();
        bool nameExists = await _context.Styles
            .AnyAsync(s => s.Name.ToLower() == trimmedName.ToLower());

        if (nameExists)
            return Conflict($"Стиль з назвою '{trimmedName}' вже існує.");

        var style = new Style
        {
            Name = trimmedName,
            Description = dto.Description
        };

        _context.Styles.Add(style);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = style.Id }, style);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, StyleDto dto)
    {
        var style = await _context.Styles.FindAsync(id);
        if (style == null)
            return NotFound($"Стиль з ID={id} не знайдено.");

        string trimmedName = dto.Name.Trim();
        // Перевірка унікальності серед ІНШИХ стилів
        bool nameTaken = await _context.Styles
            .AnyAsync(s => s.Name.ToLower() == trimmedName.ToLower() && s.Id != id);

        if (nameTaken)
            return Conflict($"Стиль з назвою '{trimmedName}' вже існує.");

        // Безпечно оновлюємо тільки текстові поля, не чіпаючи навігаційні властивості
        style.Name = trimmedName;
        style.Description = dto.Description;

        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var style = await _context.Styles.FindAsync(id);
        if (style == null)
            return NotFound($"Стиль з ID={id} не знайдено.");

        // унікальна перевірка
        bool isUsed = await _context.MasterStyles.AnyAsync(ms => ms.StyleId == id);
        if (isUsed)
            return Conflict("Неможливо видалити стиль — він призначений одному або більше майстрам.");

        _context.Styles.Remove(style);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}