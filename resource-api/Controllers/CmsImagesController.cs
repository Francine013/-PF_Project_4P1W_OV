using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using resource_api.Data;
using resource_api.Models;

namespace resource_api.Controllers;

[ApiController]
[Route("cms/images")]
[Authorize(Roles = "admin")]
public class CmsImagesController : ControllerBase
{
    private readonly ResourceDbContext _db;
    private readonly IWebHostEnvironment _env;

    public CmsImagesController(ResourceDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    [HttpGet]
    public async Task<ActionResult<List<ImageDto>>> GetImages([FromQuery] string? tag = null)
    {
        var query = _db.Images.Include(i => i.ImageTags).ThenInclude(it => it.Tag).AsQueryable();

        if (!string.IsNullOrEmpty(tag))
            query = query.Where(i => i.ImageTags.Any(it => it.Tag.Name == tag));

        var images = await query.Select(i => new ImageDto
        {
            Id = i.Id,
            Url = i.Url,
            OriginalName = i.OriginalName,
            Tags = i.ImageTags.Select(it => it.Tag.Name).ToList(),
            CreatedAt = i.CreatedAt
        }).ToListAsync();

        return Ok(images);
    }

    [HttpPost]
    public async Task<ActionResult<ImageDto>> UploadImage(IFormFile? file, [FromForm] string? url)
    {
        string fileName;
        string imageUrl;

        if (file != null)
        {
            // Validate file type
            var allowedTypes = new[] { "image/jpeg", "image/png", "image/gif", "image/webp" };
            if (!allowedTypes.Contains(file.ContentType.ToLower()))
                return BadRequest(new { message = "Invalid file type. Allowed: jpg, png, gif, webp" });

            // Validate file size (5MB max)
            if (file.Length > 5 * 1024 * 1024)
                return BadRequest(new { message = "File too large. Max 5MB." });

            // Save file
            var uploadsDir = Path.Combine(_env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot"), "uploads");
            Directory.CreateDirectory(uploadsDir);

            fileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
            var filePath = Path.Combine(uploadsDir, fileName);

            using var stream = new FileStream(filePath, FileMode.Create);
            await file.CopyToAsync(stream);

            imageUrl = $"/uploads/{fileName}";

            var image = new Image
            {
                FileName = fileName,
                Url = imageUrl,
                OriginalName = file.FileName,
                CreatedAt = DateTime.UtcNow
            };

            _db.Images.Add(image);
            await _db.SaveChangesAsync();

            return Ok(new ImageDto
            {
                Id = image.Id,
                Url = image.Url,
                OriginalName = image.OriginalName,
                Tags = new List<string>(),
                CreatedAt = image.CreatedAt
            });
        }
        else if (!string.IsNullOrEmpty(url))
        {
            var image = new Image
            {
                FileName = Path.GetFileName(new Uri(url).AbsolutePath),
                Url = url,
                OriginalName = url,
                CreatedAt = DateTime.UtcNow
            };

            _db.Images.Add(image);
            await _db.SaveChangesAsync();

            return Ok(new ImageDto
            {
                Id = image.Id,
                Url = image.Url,
                OriginalName = image.OriginalName,
                Tags = new List<string>(),
                CreatedAt = image.CreatedAt
            });
        }

        return BadRequest(new { message = "Provide either a file upload or URL." });
    }

    [HttpDelete("{id}")]
    public async Task<ActionResult> DeleteImage(int id)
    {
        var image = await _db.Images.FindAsync(id);
        if (image == null) return NotFound();

        // Delete physical file if local
        if (image.Url.StartsWith("/uploads/"))
        {
            var filePath = Path.Combine(_env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot"), image.Url.TrimStart('/'));
            if (System.IO.File.Exists(filePath))
                System.IO.File.Delete(filePath);
        }

        _db.Images.Remove(image);
        await _db.SaveChangesAsync();

        return NoContent();
    }

    [HttpPost("{id}/tags")]
    public async Task<ActionResult> AddTag(int id, [FromBody] TagDto tagDto)
    {
        var image = await _db.Images.FindAsync(id);
        if (image == null) return NotFound();

        var tag = await _db.Tags.FirstOrDefaultAsync(t => t.Name == tagDto.Name.ToLower().Trim());
        if (tag == null)
        {
            tag = new Tag { Name = tagDto.Name.ToLower().Trim() };
            _db.Tags.Add(tag);
            await _db.SaveChangesAsync();
        }

        var exists = await _db.ImageTags.AnyAsync(it => it.ImageId == id && it.TagId == tag.Id);
        if (!exists)
        {
            _db.ImageTags.Add(new ImageTag { ImageId = id, TagId = tag.Id });
            await _db.SaveChangesAsync();
        }

        return Ok();
    }

    [HttpDelete("{id}/tags/{tagName}")]
    public async Task<ActionResult> RemoveTag(int id, string tagName)
    {
        var tag = await _db.Tags.FirstOrDefaultAsync(t => t.Name == tagName.ToLower().Trim());
        if (tag == null) return NotFound();

        var imageTag = await _db.ImageTags.FirstOrDefaultAsync(it => it.ImageId == id && it.TagId == tag.Id);
        if (imageTag == null) return NotFound();

        _db.ImageTags.Remove(imageTag);
        await _db.SaveChangesAsync();

        return NoContent();
    }
}
