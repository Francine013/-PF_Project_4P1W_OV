using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using resource_api.Data;
using resource_api.Models;

namespace resource_api.Controllers;

[ApiController]
[Route("cms/tags")]
[Authorize(Roles = "admin")]
public class CmsTagsController : ControllerBase
{
    private readonly ResourceDbContext _db;

    public CmsTagsController(ResourceDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<TagDto>>> GetTags()
    {
        var tags = await _db.Tags
            .Include(t => t.ImageTags)
            .Select(t => new TagDto
            {
                Id = t.Id,
                Name = t.Name,
                ImageCount = t.ImageTags.Count
            }).ToListAsync();

        return Ok(tags);
    }

    [HttpPost]
    public async Task<ActionResult<TagDto>> CreateTag([FromBody] TagDto request)
    {
        var name = request.Name.ToLower().Trim();
        if (string.IsNullOrEmpty(name))
            return BadRequest(new { message = "Tag name is required." });

        var existing = await _db.Tags.FirstOrDefaultAsync(t => t.Name == name);
        if (existing != null)
            return Conflict(new { message = "Tag already exists." });

        var tag = new Tag { Name = name };
        _db.Tags.Add(tag);
        await _db.SaveChangesAsync();

        return Ok(new TagDto { Id = tag.Id, Name = tag.Name, ImageCount = 0 });
    }

    [HttpDelete("{id}")]
    public async Task<ActionResult> DeleteTag(int id)
    {
        var tag = await _db.Tags.FindAsync(id);
        if (tag == null) return NotFound();

        _db.Tags.Remove(tag);
        await _db.SaveChangesAsync();

        return NoContent();
    }
}
