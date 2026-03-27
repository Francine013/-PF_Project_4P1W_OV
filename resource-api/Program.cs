using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using resource_api.Data;
using resource_api.Models;

var builder = WebApplication.CreateBuilder(args);

// Database
builder.Services.AddDbContext<ResourceDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")
        ?? "Data Source=resource.db"));

// JWT Authentication (same key as auth-api)
var jwtKey = builder.Configuration["Jwt:Key"] ?? "SuperSecretKeyForDev_AtLeast32Characters!";
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "4pics1word-auth";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "4pics1word-app";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddControllers();

// CORS
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins("http://localhost:5173", "http://localhost:3000")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

var app = builder.Build();

// Auto-migrate & seed
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ResourceDbContext>();
    db.Database.EnsureCreated();

    // Seed sample data if empty
    if (!db.Packs.Any())
    {
        // Create sample images (using placeholder URLs)
        var images = new List<Image>();
        var animalNames = new[] { "cat", "dog", "bird", "fish", "horse", "lion", "bear", "rabbit" };
        var foodNames = new[] { "pizza", "burger", "sushi", "pasta", "cake", "taco", "bread", "salad" };

        foreach (var name in animalNames)
        {
            images.Add(new Image
            {
                FileName = $"{name}.jpg",
                Url = $"https://placehold.co/400x400/2563eb/white?text={name.ToUpper()}",
                OriginalName = $"{name}.jpg",
                CreatedAt = DateTime.UtcNow
            });
        }

        foreach (var name in foodNames)
        {
            images.Add(new Image
            {
                FileName = $"{name}.jpg",
                Url = $"https://placehold.co/400x400/dc2626/white?text={name.ToUpper()}",
                OriginalName = $"{name}.jpg",
                CreatedAt = DateTime.UtcNow
            });
        }

        // New local images for Math and Clothes
        var mathImages = new[] { "mathematics.png", "mathematics2.png", "mathematics3.png", "mathematics4.png" };
        var clothesImages = new[] { "clothes1.png", "clothes2.png", "clothes3.jpg", "clothes4.jpeg" };
        var englishImages = new[]
        {
            "https://tse3.mm.bing.net/th/id/OIP.3rXrGfpuxTmsQgVjpqnsaAHaE9?rs=1&pid=ImgDetMain&o=7&rm=3",
            "https://cambridge-community.org.uk/professional-development/gswaflen/assets/Zbpz0prY91/gettyimages-1430112785-4096x2731.jpg",
            "https://media.springernature.com/full/springer-static/cover-hires/book/978-1-349-18511-5",
            "https://tse3.mm.bing.net/th/id/OIP.A1awsYnR-AK2C6r4h-njuwHaEK?rs=1&pid=ImgDetMain&o=7&rm=3"
        };

        foreach (var img in mathImages)
        {
            images.Add(new Image { FileName = img, Url = $"/puzzles/{img}", OriginalName = img, CreatedAt = DateTime.UtcNow });
        }

        foreach (var img in clothesImages)
        {
            images.Add(new Image { FileName = img, Url = $"/puzzles/{img}", OriginalName = img, CreatedAt = DateTime.UtcNow });
        }

        foreach (var url in englishImages)
        {
            images.Add(new Image { FileName = "english_clue.jpg", Url = url, OriginalName = "English Clue", CreatedAt = DateTime.UtcNow });
        }

        db.Images.AddRange(images);
        await db.SaveChangesAsync();

        // Create tags
        var animalTag = new Tag { Name = "animal" };
        var foodTag = new Tag { Name = "food" };
        var eduTag = new Tag { Name = "education" };
        var fashTag = new Tag { Name = "lifestyle" };
        db.Tags.AddRange(animalTag, foodTag, eduTag, fashTag);
        await db.SaveChangesAsync();

        // Tag images
        for (int i = 0; i < 8; i++)
            db.ImageTags.Add(new ImageTag { ImageId = images[i].Id, TagId = animalTag.Id });
        for (int i = 8; i < 16; i++)
            db.ImageTags.Add(new ImageTag { ImageId = images[i].Id, TagId = foodTag.Id });
        
        // Math images (16-19)
        for (int i = 16; i < 20; i++)
            db.ImageTags.Add(new ImageTag { ImageId = images[i].Id, TagId = eduTag.Id });
        
        // Clothes images (20-23)
        for (int i = 20; i < 24; i++)
            db.ImageTags.Add(new ImageTag { ImageId = images[i].Id, TagId = fashTag.Id });
        
        // English images (24-27)
        for (int i = 24; i < 28; i++)
            db.ImageTags.Add(new ImageTag { ImageId = images[i].Id, TagId = eduTag.Id });
            
        await db.SaveChangesAsync();

        // Create packs
        var animalPack = new Pack { Name = "Animal Kingdom", Description = "Guess the animal from 4 clue images!", IsPublished = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
        var foodPack = new Pack { Name = "Food Frenzy", Description = "Can you guess the food?", IsPublished = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
        var eduPack = new Pack { Name = "Academic Pack", Description = "Test your school knowledge!", IsPublished = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
        var lifestylePack = new Pack { Name = "Life & Style Pack", Description = "Daily life items and fashion.", IsPublished = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };

        db.Packs.AddRange(animalPack, foodPack, eduPack, lifestylePack);
        await db.SaveChangesAsync();

        // Create puzzles
        var mathPuzzle = new Puzzle { PackId = eduPack.Id, AnswerWord = "MATHEMATICS", Hint = "Numbers and formulas", Difficulty = 2, CreatedAt = DateTime.UtcNow };
        var englishPuzzle = new Puzzle { PackId = eduPack.Id, AnswerWord = "ENGLISH", Hint = "Language and literature", Difficulty = 1, CreatedAt = DateTime.UtcNow };
        var clothesPuzzle = new Puzzle { PackId = lifestylePack.Id, AnswerWord = "CLOTHES", Hint = "Things you wear", Difficulty = 1, CreatedAt = DateTime.UtcNow };
        var puzzle1 = new Puzzle { PackId = animalPack.Id, AnswerWord = "PETS", Hint = "Domestic companions", Difficulty = 1, CreatedAt = DateTime.UtcNow };
        var puzzle2 = new Puzzle { PackId = animalPack.Id, AnswerWord = "WILD", Hint = "Not tame", Difficulty = 2, CreatedAt = DateTime.UtcNow };
        var puzzle3 = new Puzzle { PackId = foodPack.Id, AnswerWord = "FAST", Hint = "Quick service", Difficulty = 1, CreatedAt = DateTime.UtcNow };
        var puzzle4 = new Puzzle { PackId = foodPack.Id, AnswerWord = "MEAL", Hint = "Breakfast, lunch, or dinner", Difficulty = 2, CreatedAt = DateTime.UtcNow };

        db.Puzzles.AddRange(mathPuzzle, englishPuzzle, clothesPuzzle, puzzle1, puzzle2, puzzle3, puzzle4);
        await db.SaveChangesAsync();

        // Attach images
        for (int i = 0; i < 4; i++) db.PuzzleImages.Add(new PuzzleImage { PuzzleId = mathPuzzle.Id, ImageId = images[16 + i].Id, Position = i + 1 });
        for (int i = 0; i < 4; i++) db.PuzzleImages.Add(new PuzzleImage { PuzzleId = englishPuzzle.Id, ImageId = images[24 + i].Id, Position = i + 1 });
        for (int i = 0; i < 4; i++) db.PuzzleImages.Add(new PuzzleImage { PuzzleId = clothesPuzzle.Id, ImageId = images[20 + i].Id, Position = i + 1 });
        for (int i = 0; i < 4; i++) db.PuzzleImages.Add(new PuzzleImage { PuzzleId = puzzle1.Id, ImageId = images[i].Id, Position = i + 1 });
        for (int i = 4; i < 8; i++) db.PuzzleImages.Add(new PuzzleImage { PuzzleId = puzzle2.Id, ImageId = images[i].Id, Position = i - 3 });
        for (int i = 8; i < 12; i++) db.PuzzleImages.Add(new PuzzleImage { PuzzleId = puzzle3.Id, ImageId = images[i].Id, Position = i - 7 });
        for (int i = 12; i < 16; i++) db.PuzzleImages.Add(new PuzzleImage { PuzzleId = puzzle4.Id, ImageId = images[i].Id, Position = i - 11 });

        await db.SaveChangesAsync();
    }
}

app.UseCors();
app.UseStaticFiles(); // Serve uploaded images from wwwroot
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
