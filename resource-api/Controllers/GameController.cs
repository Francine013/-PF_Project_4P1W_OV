using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using resource_api.Data;
using resource_api.Models;

namespace resource_api.Controllers;

[ApiController]
[Route("game")]
[Authorize]
public class GameController : ControllerBase
{
    private readonly ResourceDbContext _db;

    public GameController(ResourceDbContext db) => _db = db;

    private string GetUserId() =>
        User.FindFirst(ClaimTypes.NameIdentifier)?.Value
        ?? User.FindFirst("sub")?.Value
        ?? throw new UnauthorizedAccessException();

    [HttpGet("/puzzles/next")]
    public async Task<ActionResult<PuzzleDto>> GetNextPuzzle([FromQuery] int packId)
    {
        var userId = GetUserId();

        // Get solved puzzle IDs for this user in this pack (cooldown: last 24 hours)
        var cooldownWindow = DateTime.UtcNow.AddHours(-24);
        var recentlySolvedIds = await _db.PlayerProgress
            .Where(pp => pp.UserId == userId && pp.IsSolved && pp.SolvedAt > cooldownWindow)
            .Select(pp => pp.PuzzleId)
            .ToListAsync();

        // Get puzzles in pack excluding recently solved
        var availablePuzzles = await _db.Puzzles
            .Where(p => p.PackId == packId && !recentlySolvedIds.Contains(p.Id))
            .Include(p => p.PuzzleImages)
                .ThenInclude(pi => pi.Image)
            .ToListAsync();

        if (!availablePuzzles.Any())
        {
            // All solved — check if pack has puzzles at all
            var totalInPack = await _db.Puzzles.CountAsync(p => p.PackId == packId);
            if (totalInPack == 0)
                return NotFound(new { message = "No puzzles in this pack." });

            var packScore = await _db.PlayerProgress
                .Where(pp => pp.UserId == userId && pp.Puzzle.PackId == packId && pp.IsSolved && pp.SolvedAt > cooldownWindow)
                .SumAsync(pp => pp.Score);

            return Ok(new { completed = true, message = "Pack completed! All puzzles solved recently.", score = packScore });
        }

        // Pick random puzzle
        var rng = new Random();
        var puzzle = availablePuzzles[rng.Next(availablePuzzles.Count)];

        var dto = new PuzzleDto
        {
            Id = puzzle.Id,
            PackId = puzzle.PackId,
            Hint = puzzle.Hint,
            Difficulty = puzzle.Difficulty,
            ImageUrls = puzzle.PuzzleImages
                .OrderBy(pi => pi.Position)
                .Select(pi => pi.Image.Url)
                .ToList(),
            AnswerLength = puzzle.AnswerWord.Length,
            ScrambledLetters = GenerateScrambledLetters(puzzle.AnswerWord)
        };

        return Ok(dto);
    }

    [HttpPost("submit")]
    public async Task<ActionResult<SubmitGuessResponse>> SubmitGuess([FromBody] SubmitGuessRequest request)
    {
        var userId = GetUserId();

        var puzzle = await _db.Puzzles
            .Include(p => p.Pack)
            .FirstOrDefaultAsync(p => p.Id == request.PuzzleId);

        if (puzzle == null)
            return NotFound(new { message = "Puzzle not found." });

        // Normalize guess: trim, lowercase, remove hyphens/spaces
        var normalizedGuess = NormalizeAnswer(request.Guess);
        var normalizedAnswer = NormalizeAnswer(puzzle.AnswerWord);
        var isCorrect = normalizedGuess == normalizedAnswer;

        // Record attempt
        _db.GameAttempts.Add(new GameAttempt
        {
            UserId = userId,
            PuzzleId = request.PuzzleId,
            Guess = request.Guess.Trim(),
            IsCorrect = isCorrect,
            AttemptedAt = DateTime.UtcNow
        });

        // Update progress
        var progress = await _db.PlayerProgress
            .FirstOrDefaultAsync(pp => pp.UserId == userId && pp.PuzzleId == request.PuzzleId);

        int scoreDelta = 0;

        if (progress == null)
        {
            progress = new PlayerProgress
            {
                UserId = userId,
                PuzzleId = request.PuzzleId,
                IsSolved = isCorrect,
                Attempts = 1,
                Score = isCorrect ? CalculateScore(puzzle.Difficulty, 1) : 0,
                SolvedAt = isCorrect ? DateTime.UtcNow : null
            };
            _db.PlayerProgress.Add(progress);
            scoreDelta = progress.Score;
        }
        else if (!progress.IsSolved)
        {
            progress.Attempts++;
            if (isCorrect)
            {
                progress.IsSolved = true;
                progress.SolvedAt = DateTime.UtcNow;
                scoreDelta = CalculateScore(puzzle.Difficulty, progress.Attempts);
                progress.Score = scoreDelta;
            }
        }

        await _db.SaveChangesAsync();

        // Check if more puzzles available
        var cooldownWindow = DateTime.UtcNow.AddHours(-24);
        var solvedIds = await _db.PlayerProgress
            .Where(pp => pp.UserId == userId && pp.PuzzleId != request.PuzzleId
                && pp.IsSolved && pp.SolvedAt > cooldownWindow
                && pp.Puzzle.PackId == puzzle.PackId)
            .Select(pp => pp.PuzzleId)
            .ToListAsync();

        // Include the current puzzle if just solved
        if (isCorrect) solvedIds.Add(request.PuzzleId);

        var totalInPack = await _db.Puzzles.CountAsync(p => p.PackId == puzzle.PackId);
        var nextAvailable = solvedIds.Count < totalInPack;

        return Ok(new SubmitGuessResponse
        {
            Correct = isCorrect,
            ScoreDelta = scoreDelta,
            NextAvailable = nextAvailable
        });
    }

    [HttpGet("/profile/progress")]
    public async Task<ActionResult<ProfileProgressDto>> GetProgress()
    {
        var userId = GetUserId();

        var progress = await _db.PlayerProgress
            .Where(pp => pp.UserId == userId)
            .Include(pp => pp.Puzzle)
                .ThenInclude(p => p.Pack)
            .ToListAsync();

        var totalAttempts = await _db.GameAttempts
            .CountAsync(ga => ga.UserId == userId);

        var dto = new ProfileProgressDto
        {
            TotalSolved = progress.Count(p => p.IsSolved),
            TotalAttempts = totalAttempts,
            TotalScore = progress.Sum(p => p.Score),
            RecentPuzzles = progress
                .OrderByDescending(p => p.SolvedAt ?? DateTime.MinValue)
                .Take(10)
                .Select(p => new RecentPuzzleDto
                {
                    PuzzleId = p.PuzzleId,
                    PackName = p.Puzzle.Pack.Name,
                    IsSolved = p.IsSolved,
                    Attempts = p.Attempts,
                    SolvedAt = p.SolvedAt
                }).ToList()
        };

        return Ok(dto);
    }

    [HttpPost("restart")]
    public async Task<ActionResult> RestartPack([FromQuery] int packId)
    {
        try
        {
            var userId = GetUserId();

            // Find all progress for this user in this pack
            // Using a join-based query to be safer
            var progressToClear = await _db.PlayerProgress
                .Where(pp => pp.UserId == userId)
                .Where(pp => _db.Puzzles.Any(p => p.Id == pp.PuzzleId && p.PackId == packId))
                .ToListAsync();

            if (progressToClear.Any())
            {
                _db.PlayerProgress.RemoveRange(progressToClear);
                await _db.SaveChangesAsync();
            }

            return Ok(new { message = "Pack progress reset." });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = $"Internal error: {ex.Message}" });
        }
    }

    private static string GenerateScrambledLetters(string answer, int totalCount = 12)
    {
        var letters = answer.ToUpperInvariant().Replace(" ", "").ToCharArray().ToList();
        var rng = new Random();
        var alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";

        while (letters.Count < totalCount)
        {
            letters.Add(alphabet[rng.Next(alphabet.Length)]);
        }

        return new string(letters.OrderBy(_ => rng.Next()).ToArray());
    }

    private static string NormalizeAnswer(string input) =>
        new string(input.Trim().ToLowerInvariant()
            .Where(c => char.IsLetterOrDigit(c))
            .ToArray());

    private static int CalculateScore(int difficulty, int attempts)
    {
        var baseScore = difficulty * 100;
        var penalty = (attempts - 1) * 20;
        return Math.Max(baseScore - penalty, 10);
    }
}
