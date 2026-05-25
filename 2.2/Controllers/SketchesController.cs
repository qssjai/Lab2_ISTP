using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TattooStudio.API.Data;
using TattooStudio.API.Models;

namespace TattooStudio.API.Controllers;

public class CreateSketchDto
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public int MasterId { get; set; }
    public int? StyleId { get; set; }
}

[ApiController]
[Route("api/[controller]")]
public class SketchesController : ControllerBase
{
    private readonly TattooContext _context;

    public SketchesController(TattooContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var sketches = await _context.Sketches
            .Select(sk => new
            {
                sk.Id,
                sk.Name,
                sk.Description,
                sk.IsApproved,
                sk.ImageUrl,
                Master = new { sk.Master.Id, sk.Master.Name },
                Style = sk.StyleId.HasValue ? new { sk.Style!.Id, sk.Style.Name } : null
            }).ToListAsync();

        return Ok(sketches);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var sketch = await _context.Sketches
            .Select(sk => new
            {
                sk.Id,
                sk.Name,
                sk.Description,
                sk.IsApproved,
                sk.ImageUrl,
                Master = new { sk.Master.Id, sk.Master.Name },
                Style = sk.StyleId.HasValue ? new { sk.Style!.Id, sk.Style.Name } : null
            })
            .FirstOrDefaultAsync(sk => sk.Id == id);

        if (sketch == null)
            return NotFound($"Ескіз з ID={id} не знайдено.");

        return Ok(sketch);
    }

    [HttpGet("master/{masterId}")]
    public async Task<IActionResult> GetByMaster(int masterId)
    {
        if (!await _context.Masters.AnyAsync(m => m.Id == masterId))
            return NotFound($"Майстра з ID={masterId} не знайдено.");

        var sketches = await _context.Sketches
            .Where(sk => sk.MasterId == masterId)
            .Select(sk => new { sk.Id, sk.Name, sk.Description, sk.IsApproved, sk.ImageUrl })
            .ToListAsync();

        return Ok(sketches);
    }

    [HttpGet("approved")]
    public async Task<IActionResult> GetApproved()
    {
        var sketches = await _context.Sketches
            .Where(sk => sk.IsApproved)
            .Select(sk => new
            {
                sk.Id,
                sk.Name,
                sk.Description,
                sk.ImageUrl,
                Master = new { sk.Master.Id, sk.Master.Name },
                Style = sk.StyleId.HasValue ? new { sk.Style!.Id, sk.Style.Name } : null
            }).ToListAsync();

        return Ok(sketches);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateSketchDto dto)
    {
        if (!await _context.Masters.AnyAsync(m => m.Id == dto.MasterId))
            return NotFound($"Майстра з ID={dto.MasterId} не знайдено.");

        if (dto.StyleId.HasValue && !await _context.Styles.AnyAsync(s => s.Id == dto.StyleId))
            return NotFound($"Стиль з ID={dto.StyleId} не знайдено.");

        var sketch = new Sketch
        {
            Name = dto.Name.Trim(),
            Description = dto.Description.Trim(),
            ImageUrl = dto.ImageUrl,
            MasterId = dto.MasterId,
            StyleId = dto.StyleId,
            IsApproved = false // Новий завжди чекає перевірки
        };

        _context.Sketches.Add(sketch);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = sketch.Id }, sketch);
    }

    [HttpPatch("{id}/approve")]
    public async Task<IActionResult> Approve(int id)
    {
        var sketch = await _context.Sketches.FindAsync(id);
        if (sketch == null)
            return NotFound($"Ескіз з ID={id} не знайдено.");

        sketch.IsApproved = true;
        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var sketch = await _context.Sketches.FindAsync(id);
        if (sketch == null)
            return NotFound($"Ескіз з ID={id} не знайдено.");

        // бізнес-перевірка
        if (await _context.Sessions.AnyAsync(s => s.SketchId == id))
            return Conflict("Неможливо видалити ескіз — він використовується в одному або більше сеансах.");

        _context.Sketches.Remove(sketch);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}