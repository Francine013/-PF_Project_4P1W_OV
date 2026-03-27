using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using resource_api.Data;
using resource_api.Models;

namespace resource_api.Controllers;

[ApiController]
[Route("cms/puzzles")]
[Authorize(Roles = "admin")]
public class CmsPuzzlesController : ControllerBase
{
    private readonly ResourceDbContext _db;

    public CmsPuzzlesController(ResourceDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<PuzzleAdminDto>>> GetPuzzles([FromQuery] int? packId = null)
    {
        var query = _db.Puzzles
            .Include(p => p.PuzzleImages).ThenInclude(pi => pi.Image).ThenInclude(i => i.ImageTags).ThenInclude(it => it.Tag)
            .AsQueryable();

        if (packId.HasValue)
            query = query.Where(p => p.PackId == packId.Value);

        var puzzles = await query.Select(p => new PuzzleAdminDto
        {
            Id = p.Id,
            PackId = p.PackId,
            AnswerWord = p.AnswerWord,
            Hint = p.Hint,
            Difficulty = p.Difficulty,
            Images = p.PuzzleImages.OrderBy(pi => pi.Position).Select(pi => new ImageDto
            {
                Id = pi.Image.Id,
                Url = pi.Image.Url,
                OriginalName = pi.Image.OriginalName,
                Tags = pi.Image.ImageTags.Select(it => it.Tag.Name).ToList(),
                CreatedAt = pi.Image.CreatedAt
            }).ToList()
        }).ToListAsync();

        return Ok(puzzles);
    }

    [HttpPost]
    public async Task<ActionResult<PuzzleAdminDto>> CreatePuzzle([FromBody] CreatePuzzleRequest request)
    {
        // Validate
        if (string.IsNullOrWhiteSpace(request.AnswerWord))
            return BadRequest(new { message = "Answer word is required." });

        if (request.ImageIds.Count != 4)
            return BadRequest(new { message = "Exactly 4 images are required." });

        var pack = await _db.Packs.FindAsync(request.PackId);
        if (pack == null)
            return BadRequest(new { message = "Pack not found." });

        // Verify all images exist
        var images = await _db.Images.Where(i => request.ImageIds.Contains(i.Id)).ToListAsync();
        if (images.Count != 4)
            return BadRequest(new { message = "One or more images not found." });

        // Check uniqueness within pack
        var duplicate = await _db.Puzzles.AnyAsync(p =>
            p.PackId == request.PackId &&
            p.AnswerWord.ToLower() == request.AnswerWord.ToLower().Trim());
        if (duplicate)
            return Conflict(new { message = "A puzzle with this answer already exists in this pack." });

        var puzzle = new Puzzle
        {
            PackId = request.PackId,
            AnswerWord = request.AnswerWord.Trim(),
            Hint = request.Hint?.Trim(),
            Difficulty = Math.Clamp(request.Difficulty, 1, 5),
            CreatedAt = DateTime.UtcNow
        };

        _db.Puzzles.Add(puzzle);
        await _db.SaveChangesAsync();

        // Attach images
        for (int i = 0; i < request.ImageIds.Count; i++)
        {
            _db.PuzzleImages.Add(new PuzzleImage
            {
                PuzzleId = puzzle.Id,
                ImageId = request.ImageIds[i],
                Position = i + 1
            });
        }

        await _db.SaveChangesAsync();

        return Ok(new PuzzleAdminDto
        {
            Id = puzzle.Id,
            PackId = puzzle.PackId,
            AnswerWord = puzzle.AnswerWord,
            Hint = puzzle.Hint,
            Difficulty = puzzle.Difficulty,
            Images = images.Select((img, idx) => new ImageDto
            {
                Id = img.Id,
                Url = img.Url,
                OriginalName = img.OriginalName,
                Tags = new List<string>(),
                CreatedAt = img.CreatedAt
            }).ToList()
        });
    }

    [HttpPut("{id}")]
    public async Task<ActionResult> UpdatePuzzle(int id, [FromBody] UpdatePuzzleRequest request)
    {
        var puzzle = await _db.Puzzles
            .Include(p => p.PuzzleImages)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (puzzle == null) return NotFound();

        if (!string.IsNullOrWhiteSpace(request.AnswerWord))
            puzzle.AnswerWord = request.AnswerWord.Trim();

        puzzle.Hint = request.Hint?.Trim();
        puzzle.Difficulty = Math.Clamp(request.Difficulty, 1, 5);

        // Update images if provided
        if (request.ImageIds.Count == 4)
        {
            _db.PuzzleImages.RemoveRange(puzzle.PuzzleImages);
            for (int i = 0; i < request.ImageIds.Count; i++)
            {
                _db.PuzzleImages.Add(new PuzzleImage
                {
                    PuzzleId = puzzle.Id,
                    ImageId = request.ImageIds[i],
                    Position = i + 1
                });
            }
        }

        await _db.SaveChangesAsync();
        return Ok();
    }

    [HttpDelete("{id}")]
    public async Task<ActionResult> DeletePuzzle(int id)
    {
        var puzzle = await _db.Puzzles.FindAsync(id);
        if (puzzle == null) return NotFound();

        _db.Puzzles.Remove(puzzle);
        await _db.SaveChangesAsync();

        return NoContent();
    }
}
