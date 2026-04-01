using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using resource_api.Data;
using resource_api.Models;

namespace resource_api.Controllers;

[ApiController]
[Route("cms/packs")]
[Authorize(Roles = "admin")]
public class CmsPacksController : ControllerBase
{
    private readonly ResourceDbContext _db;

    public CmsPacksController(ResourceDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<PackDto>>> GetPacks()
    {
        var packs = await _db.Packs
            .Include(p => p.Puzzles)
            .Select(p => new PackDto
            {
                Id = p.Id,
                Name = p.Name,
                Description = p.Description,
                IsPublished = p.IsPublished,
                PuzzleCount = p.Puzzles.Count,
                CreatedAt = p.CreatedAt
            }).ToListAsync();

        return Ok(packs);
    }

    [HttpPost]
    public async Task<ActionResult<PackDto>> CreatePack([FromBody] CreatePackRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(new { message = "Pack name is required." });

        var pack = new Pack
        {
            Name = request.Name.Trim(),
            Description = request.Description?.Trim() ?? string.Empty,
            IsPublished = false,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _db.Packs.Add(pack);
        await _db.SaveChangesAsync();

        return Ok(new PackDto
        {
            Id = pack.Id,
            Name = pack.Name,
            Description = pack.Description,
            IsPublished = pack.IsPublished,
            PuzzleCount = 0,
            CreatedAt = pack.CreatedAt
        });
    }

    [HttpPut("{id}")]
    public async Task<ActionResult> UpdatePack(int id, [FromBody] CreatePackRequest request)
    {
        var pack = await _db.Packs.FindAsync(id);
        if (pack == null) return NotFound();

        if (!string.IsNullOrWhiteSpace(request.Name))
            pack.Name = request.Name.Trim();

        pack.Description = request.Description?.Trim() ?? pack.Description;
        pack.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return Ok();
    }

    [HttpDelete("{id}")]
    public async Task<ActionResult> DeletePack(int id)
    {
        var pack = await _db.Packs.FindAsync(id);
        if (pack == null) return NotFound();

        _db.Packs.Remove(pack);
        await _db.SaveChangesAsync();

        return NoContent();
    }

    [HttpPost("{id}/publish")]
    public async Task<ActionResult> TogglePublish(int id)
    {
        var pack = await _db.Packs
            .Include(p => p.Puzzles)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (pack == null) return NotFound();

        // Require at least 1 puzzle to publish
        if (!pack.IsPublished && pack.Puzzles.Count == 0)
            return BadRequest(new { message = "Cannot publish a pack with no puzzles." });

        pack.IsPublished = !pack.IsPublished;
        pack.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        return Ok(new { isPublished = pack.IsPublished });
    }
}
