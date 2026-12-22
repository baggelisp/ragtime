using Microsoft.EntityFrameworkCore;
using Ragtime.Api.Data.Entities;

namespace Ragtime.Api.Data;

public sealed class RagtimeDbContext(DbContextOptions<RagtimeDbContext> options) : DbContext(options)
{
    private const int StatusMaxLength = 16;

    // Names differ only when more than their case does, whatever the collation of the database is.
    private const string CaseInsensitiveCollation = "Latin1_General_100_CI_AS_SC";

    public DbSet<Collection> Collections => Set<Collection>();

    public DbSet<Document> Documents => Set<Document>();

    public DbSet<DocumentContent> DocumentContents => Set<DocumentContent>();

    public DbSet<Chunk> Chunks => Set<Chunk>();

    public DbSet<Conversation> Conversations => Set<Conversation>();

    public DbSet<Message> Messages => Set<Message>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Collection>(collection =>
        {
            collection.Property(entity => entity.Id).ValueGeneratedNever();
            collection.Property(entity => entity.Name)
                .HasMaxLength(Collection.NameMaxLength)
                .UseCollation(CaseInsensitiveCollation);
            collection.HasIndex(entity => new { entity.SessionId, entity.Name })
                .IsUnique()
                .HasFilter("[SessionId] IS NOT NULL");
            collection.HasIndex(entity => entity.Name)
                .IsUnique()
                .HasFilter("[SessionId] IS NULL");

            // Restricted, so that no cleanup can ever take documents along with a collection.
            collection.HasMany(entity => entity.Documents)
                .WithOne()
                .HasForeignKey(document => document.CollectionId)
                .OnDelete(DeleteBehavior.Restrict);
        });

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

        modelBuilder.Entity<Conversation>(conversation =>
        {
            conversation.Property(entity => entity.Id).ValueGeneratedNever();
            conversation.Property(entity => entity.Title).HasMaxLength(Conversation.TitleMaxLength);
            conversation.HasIndex(entity => new { entity.SessionId, entity.UpdatedAt });
            conversation.HasIndex(entity => entity.UpdatedAt);
        });

        modelBuilder.Entity<Message>(message =>
        {
            message.Property(entity => entity.Id).ValueGeneratedNever();
            message.Property(entity => entity.Question).HasMaxLength(Message.QuestionMaxLength);
            message.HasIndex(entity => new { entity.ConversationId, entity.Index }).IsUnique();
            message.HasOne<Conversation>()
                .WithMany(conversation => conversation.Messages)
                .HasForeignKey(entity => entity.ConversationId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
