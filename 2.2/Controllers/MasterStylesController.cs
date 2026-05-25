using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TattooStudio.API.Data;
using TattooStudio.API.Models;

namespace TattooStudio.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MasterStylesController : ControllerBase
{
    private readonly TattooContext _context;

    public MasterStylesController(TattooContext context)
    {
        _context = context;
    }

    // GET: api/masterstyles
    [HttpGet]
    public async Task<ActionResult<IEnumerable<MasterStyle>>> GetAll()
    {
        return await _context.MasterStyles
            .Include(ms => ms.Master)
            .Include(ms => ms.Style)
            .ToListAsync();
    }

    // GET: api/masterstyles/master/1
    [HttpGet("master/{masterId}")]
    public async Task<ActionResult<IEnumerable<MasterStyle>>> GetByMaster(int masterId)
    {
        var exists = await _context.Masters.AnyAsync(m => m.Id == masterId);
        if (!exists)
            return NotFound($"Майстра з ID={masterId} не знайдено.");

        return await _context.MasterStyles
            .Where(ms => ms.MasterId == masterId)
            .Include(ms => ms.Style)
            .ToListAsync();
    }

    // POST: api/masterstyles
    [HttpPost]
    public async Task<ActionResult<MasterStyle>> Create(MasterStyle masterStyle)
    {
        // Перевірка існування майстра
        bool masterExists = await _context.Masters.AnyAsync(m => m.Id == masterStyle.MasterId);
        if (!masterExists)
            return NotFound($"Майстра з ID={masterStyle.MasterId} не знайдено.");

        // Перевірка існування стилю
        bool styleExists = await _context.Styles.AnyAsync(s => s.Id == masterStyle.StyleId);
        if (!styleExists)
            return NotFound($"Стиль з ID={masterStyle.StyleId} не знайдено.");

        // Перевірка дублікату — майстер вже має цей стиль
        bool alreadyAssigned = await _context.MasterStyles
            .AnyAsync(ms => ms.MasterId == masterStyle.MasterId && ms.StyleId == masterStyle.StyleId);

        if (alreadyAssigned)
            return Conflict("Цей стиль вже призначено майстру.");

        _context.MasterStyles.Add(masterStyle);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetByMaster), new { masterId = masterStyle.MasterId }, masterStyle);
    }

    // DELETE: api/masterstyles/1/2  (masterId/styleId)
    [HttpDelete("{masterId}/{styleId}")]
    public async Task<IActionResult> Delete(int masterId, int styleId)
    {
        var masterStyle = await _context.MasterStyles
            .FindAsync(masterId, styleId);

        if (masterStyle == null)
            return NotFound("Такого зв'язку майстра зі стилем не знайдено.");

        _context.MasterStyles.Remove(masterStyle);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
