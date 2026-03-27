using Microsoft.EntityFrameworkCore;
using resource_api.Models;

namespace resource_api.Data;

public class ResourceDbContext : DbContext
{
    public ResourceDbContext(DbContextOptions<ResourceDbContext> options) : base(options) { }

    public DbSet<Pack> Packs => Set<Pack>();
    public DbSet<Puzzle> Puzzles => Set<Puzzle>();
    public DbSet<PuzzleImage> PuzzleImages => Set<PuzzleImage>();
    public DbSet<Image> Images => Set<Image>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<ImageTag> ImageTags => Set<ImageTag>();
    public DbSet<PlayerProgress> PlayerProgress => Set<PlayerProgress>();
    public DbSet<GameAttempt> GameAttempts => Set<GameAttempt>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // ImageTag composite key
        modelBuilder.Entity<ImageTag>()
            .HasKey(it => new { it.ImageId, it.TagId });

        modelBuilder.Entity<ImageTag>()
            .HasOne(it => it.Image)
            .WithMany(i => i.ImageTags)
            .HasForeignKey(it => it.ImageId);

        modelBuilder.Entity<ImageTag>()
            .HasOne(it => it.Tag)
            .WithMany(t => t.ImageTags)
            .HasForeignKey(it => it.TagId);

        // Puzzle → Pack
        modelBuilder.Entity<Puzzle>()
            .HasOne(p => p.Pack)
            .WithMany(pk => pk.Puzzles)
            .HasForeignKey(p => p.PackId);

        // PuzzleImage → Puzzle, Image
        modelBuilder.Entity<PuzzleImage>()
            .HasOne(pi => pi.Puzzle)
            .WithMany(p => p.PuzzleImages)
            .HasForeignKey(pi => pi.PuzzleId);

        modelBuilder.Entity<PuzzleImage>()
            .HasOne(pi => pi.Image)
            .WithMany(i => i.PuzzleImages)
            .HasForeignKey(pi => pi.ImageId);

        // PlayerProgress
        modelBuilder.Entity<PlayerProgress>()
            .HasOne(pp => pp.Puzzle)
            .WithMany()
            .HasForeignKey(pp => pp.PuzzleId);

        modelBuilder.Entity<PlayerProgress>()
            .HasIndex(pp => new { pp.UserId, pp.PuzzleId })
            .IsUnique();

        // GameAttempt
        modelBuilder.Entity<GameAttempt>()
            .HasOne(ga => ga.Puzzle)
            .WithMany()
            .HasForeignKey(ga => ga.PuzzleId);

        // Tag unique name
        modelBuilder.Entity<Tag>()
            .HasIndex(t => t.Name)
            .IsUnique();
    }
}
