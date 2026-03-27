namespace resource_api.Models;

// ═══════════════════════════════════════════
// Core Entities
// ═══════════════════════════════════════════

public class Pack
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsPublished { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public List<Puzzle> Puzzles { get; set; } = new();
}

public class Puzzle
{
    public int Id { get; set; }
    public int PackId { get; set; }
    public string AnswerWord { get; set; } = string.Empty;
    public string? Hint { get; set; }
    public int Difficulty { get; set; } = 1; // 1-5
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Pack Pack { get; set; } = null!;
    public List<PuzzleImage> PuzzleImages { get; set; } = new();
}

public class PuzzleImage
{
    public int Id { get; set; }
    public int PuzzleId { get; set; }
    public int ImageId { get; set; }
    public int Position { get; set; } // 1-4

    public Puzzle Puzzle { get; set; } = null!;
    public Image Image { get; set; } = null!;
}

public class Image
{
    public int Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string OriginalName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<ImageTag> ImageTags { get; set; } = new();
    public List<PuzzleImage> PuzzleImages { get; set; } = new();
}

public class Tag
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;

    public List<ImageTag> ImageTags { get; set; } = new();
}

public class ImageTag
{
    public int ImageId { get; set; }
    public int TagId { get; set; }

    public Image Image { get; set; } = null!;
    public Tag Tag { get; set; } = null!;
}

public class PlayerProgress
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public int PuzzleId { get; set; }
    public bool IsSolved { get; set; } = false;
    public int Attempts { get; set; } = 0;
    public int Score { get; set; } = 0;
    public DateTime? SolvedAt { get; set; }

    public Puzzle Puzzle { get; set; } = null!;
}

public class GameAttempt
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public int PuzzleId { get; set; }
    public string Guess { get; set; } = string.Empty;
    public bool IsCorrect { get; set; }
    public DateTime AttemptedAt { get; set; } = DateTime.UtcNow;

    public Puzzle Puzzle { get; set; } = null!;
}

// ═══════════════════════════════════════════
// DTOs
// ═══════════════════════════════════════════

public class PackDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsPublished { get; set; }
    public int PuzzleCount { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class PuzzleDto
{
    public int Id { get; set; }
    public int PackId { get; set; }
    public string? Hint { get; set; }
    public int Difficulty { get; set; }
    public List<string> ImageUrls { get; set; } = new();
    public int AnswerLength { get; set; }
    public string ScrambledLetters { get; set; } = string.Empty;
    // AnswerWord intentionally excluded for player-facing DTO
}

public class PuzzleAdminDto
{
    public int Id { get; set; }
    public int PackId { get; set; }
    public string AnswerWord { get; set; } = string.Empty;
    public string? Hint { get; set; }
    public int Difficulty { get; set; }
    public List<ImageDto> Images { get; set; } = new();
}

public class ImageDto
{
    public int Id { get; set; }
    public string Url { get; set; } = string.Empty;
    public string OriginalName { get; set; } = string.Empty;
    public List<string> Tags { get; set; } = new();
    public DateTime CreatedAt { get; set; }
}

public class TagDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int ImageCount { get; set; }
}

public class SubmitGuessRequest
{
    public int PuzzleId { get; set; }
    public string Guess { get; set; } = string.Empty;
}

public class SubmitGuessResponse
{
    public bool Correct { get; set; }
    public int ScoreDelta { get; set; }
    public bool NextAvailable { get; set; }
}

public class ProfileProgressDto
{
    public int TotalSolved { get; set; }
    public int TotalAttempts { get; set; }
    public int TotalScore { get; set; }
    public List<RecentPuzzleDto> RecentPuzzles { get; set; } = new();
}

public class RecentPuzzleDto
{
    public int PuzzleId { get; set; }
    public string PackName { get; set; } = string.Empty;
    public bool IsSolved { get; set; }
    public int Attempts { get; set; }
    public DateTime? SolvedAt { get; set; }
}

public class CreatePackRequest
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

public class CreatePuzzleRequest
{
    public int PackId { get; set; }
    public string AnswerWord { get; set; } = string.Empty;
    public string? Hint { get; set; }
    public int Difficulty { get; set; } = 1;
    public List<int> ImageIds { get; set; } = new(); // exactly 4
}

public class UpdatePuzzleRequest
{
    public string AnswerWord { get; set; } = string.Empty;
    public string? Hint { get; set; }
    public int Difficulty { get; set; } = 1;
    public List<int> ImageIds { get; set; } = new();
}
