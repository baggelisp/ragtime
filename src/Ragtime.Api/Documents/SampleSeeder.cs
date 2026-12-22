using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Ragtime.Api.Ai;
using Ragtime.Api.Collections;
using Ragtime.Api.Data;
using Ragtime.Api.Data.Entities;

namespace Ragtime.Api.Documents;

/// <summary>
/// Makes the sample documents match the files in the samples folder. It only marks them as processing; the
/// ingestion worker does the rest.
/// </summary>
internal sealed class SampleSeeder(
    RagtimeDbContext database,
    IOptions<DocumentsOptions> options,
    IHostEnvironment environment,
    AiSettings aiSettings,
    TimeProvider timeProvider)
{
    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        var files = FindSampleFiles();
        var samples = await database.Documents
            .Include(document => document.Content)
            .Where(document => document.SessionId == null)
            .ToListAsync(cancellationToken);

        database.Documents.RemoveRange(samples.Where(sample => !files.ContainsKey(sample.Name)));
        await KeepSampleCollectionAsync(files.Count > 0, cancellationToken);

        foreach (var (name, path) in files)
        {
            var sample = samples.FirstOrDefault(candidate => candidate.Name == name);
            if (sample is null)
            {
                sample = new Document
                {
                    Name = name,
                    CreatedAt = timeProvider.GetUtcNow(),
                    CollectionId = Collection.SampleId,
                };
                database.Documents.Add(sample);
            }
            else if (!IsOutdated(sample))
            {
                continue;
            }

            sample.Status = DocumentStatus.Processing;
            sample.FailureCode = null;
            sample.IngestionAttempts = 0;
            sample.Content ??= new DocumentContent
            {
                DocumentId = sample.Id,
                Bytes = await File.ReadAllBytesAsync(path, cancellationToken),
            };
        }

        await database.SaveChangesAsync(cancellationToken);
    }

    /// <summary>The collection exists exactly while there are samples.</summary>
    private async Task KeepSampleCollectionAsync(bool hasSamples, CancellationToken cancellationToken)
    {
        var collection = await database.Collections.SingleOrDefaultAsync(
            candidate => candidate.Id == Collection.SampleId,
            cancellationToken);

        if (hasSamples && collection is null)
        {
            database.Collections.Add(new Collection
            {
                Id = Collection.SampleId,
                Name = CollectionName.Sample,
                CreatedAt = timeProvider.GetUtcNow(),
            });
        }
        else if (!hasSamples && collection is not null)
        {
            database.Collections.Remove(collection);
        }
    }

    /// <summary>
    /// A failed sample gets another try, and vectors of another model cannot be searched. A sample still processing
    /// needs nothing unless it has lost its file.
    /// </summary>
    private bool IsOutdated(Document sample) => sample.Status switch
    {
        DocumentStatus.Processing => sample.Content is null,
        DocumentStatus.Failed => true,
        _ => sample.EmbeddingModel != aiSettings.EmbeddingModel,
    };

    /// <summary>The supported files by document name.</summary>
    private Dictionary<string, string> FindSampleFiles()
    {
        var folder = Path.Combine(environment.ContentRootPath, options.Value.SamplesPath);
        if (!Directory.Exists(folder)) return [];

        return Directory.EnumerateFiles(folder)
            .Where(path => DocumentFileTypes.DecideTypeOrNull(path) is not null)
            .GroupBy(path => DocumentName.Clean(Path.GetFileName(path)))
            .ToDictionary(group => group.Key, group => group.Order().First());
    }
}
