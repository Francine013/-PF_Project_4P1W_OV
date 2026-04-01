using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using resource_api.Data;
using resource_api.Models;

namespace resource_api.Controllers;

[ApiController]
[Route("packs")]
public class PacksController : ControllerBase
{
    private readonly ResourceDbContext _db;

    public PacksController(ResourceDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<PackDto>>> GetPacks([FromQuery] bool random = false)
    {
        var query = _db.Packs
            .Where(p => p.IsPublished)
            .Include(p => p.Puzzles);

        var packs = await query.Select(p => new PackDto
        {
            Id = p.Id,
            Name = p.Name,
            Description = p.Description,
            IsPublished = p.IsPublished,
            PuzzleCount = p.Puzzles.Count,
            CreatedAt = p.CreatedAt
        }).ToListAsync();

        if (random)
        {
            var rng = new Random();
            packs = packs.OrderBy(_ => rng.Next()).ToList();
        }

        return Ok(packs);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<PackDto>> GetPack(int id)
    {
        var pack = await _db.Packs
            .Include(p => p.Puzzles)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (pack == null) return NotFound();

        return Ok(new PackDto
        {
            Id = pack.Id,
            Name = pack.Name,
            Description = pack.Description,
            IsPublished = pack.IsPublished,
            PuzzleCount = pack.Puzzles.Count,
            CreatedAt = pack.CreatedAt
        });
    }
}
