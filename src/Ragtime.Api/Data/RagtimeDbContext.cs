using Microsoft.EntityFrameworkCore;
using Ragtime.Api.Data.Entities;

namespace Ragtime.Api.Data;

public sealed class RagtimeDbContext(DbContextOptions<RagtimeDbContext> options) : DbContext(options)
{
    private const int StatusMaxLength = 16;

    public DbSet<Document> Documents => Set<Document>();

    public DbSet<DocumentContent> DocumentContents => Set<DocumentContent>();

    public DbSet<Chunk> Chunks => Set<Chunk>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Document>(document =>
        {
            document.Property(entity => entity.Id).ValueGeneratedNever();
            document.Property(entity => entity.Name).HasMaxLength(Document.NameMaxLength);
            document.Property(entity => entity.Status).HasConversion<string>().HasMaxLength(StatusMaxLength);
            document.Property(entity => entity.FailureCode).HasMaxLength(Document.FailureCodeMaxLength);
            document.Property(entity => entity.EmbeddingModel).HasMaxLength(Document.EmbeddingModelMaxLength);
            document.HasIndex(entity => new { entity.SessionId, entity.CreatedAt });
            document.HasIndex(entity => entity.Status);
            document.HasOne(entity => entity.Content)
                .WithOne()
                .HasForeignKey<DocumentContent>(content => content.DocumentId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<DocumentContent>(content =>
        {
            content.ToTable("DocumentContents");
            content.HasKey(entity => entity.DocumentId);
            content.Property(entity => entity.DocumentId).ValueGeneratedNever();
        });

        modelBuilder.Entity<Chunk>(chunk =>
        {
            chunk.Property(entity => entity.Id).ValueGeneratedNever();
            chunk.Property(entity => entity.Embedding).HasColumnType($"vector({Chunk.EmbeddingDimensions})");
            chunk.HasIndex(entity => new { entity.DocumentId, entity.Index }).IsUnique();
            chunk.HasOne(entity => entity.Document)
                .WithMany(document => document.Chunks)
                .HasForeignKey(entity => entity.DocumentId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
