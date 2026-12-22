using System.ComponentModel;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using Ragtime.Api.Chat;
using Ragtime.Api.Documents;

namespace Ragtime.Api.Agent;

/// <summary>
/// The three read-only tools. Their parameters are only what to look for: whose documents and which collections come
/// from the turn's scope, which the model never sees and cannot name.
/// </summary>
internal sealed class AgentTools(
    PassageSearch passageSearch,
    DocumentSummarizer summarizer,
    IOptions<AgentOptions> options)
{
    private const string SearchName = "search_documents";
    private const string ListName = "list_documents";
    private const string SummarizeName = "summarize_document";
    private const string QueryArgument = "query";
    private const string DocumentArgument = "documentId";
    private const int QueryMaxLength = 1000;
    private const int DetailMaxLength = 200;
    private const string NoSuchDocument = "There is no such document.";

    // Tested on llama3.2:3b, which cites and stays with the passages far more often when told so right after them.
    private const string AnswerFromPassages =
        "Answer only from these passages and put the number in square brackets after each claim, like [1]. "
        + "If they do not answer the question, say only that the documents do not say.";

    public IReadOnlyList<AgentTool> Create(AgentTurn turn) =>
    [
        new AgentTool(
            AIFunctionFactory.Create(
                ([Description("What to look for, as a few words or a question.")] string query,
                    CancellationToken cancellationToken) => SearchAsync(turn, query, cancellationToken),
                SearchName,
                "Searches the documents by meaning and returns the closest numbered passages."),
            (arguments, _) => Task.FromResult(DecideQueryDetailOrNull(arguments))),
        new AgentTool(
            AIFunctionFactory.Create(
                (CancellationToken cancellationToken) => ListAsync(turn, cancellationToken),
                ListName,
                "Lists the documents with their ids."),
            (_, _) => Task.FromResult<string?>(null)),
        new AgentTool(
            AIFunctionFactory.Create(
                // Naming list_documents here makes llama3.2:3b pass "list_documents" as the value.
                ([Description("The id or the file name of the document.")] string documentId,
                    CancellationToken cancellationToken) => SummarizeAsync(turn, documentId, cancellationToken),
                SummarizeName,
                "Summarises one whole document."),
            async (arguments, cancellationToken) =>
                (await FindDocumentOrNullAsync(turn, ReadOrNull(arguments, DocumentArgument), cancellationToken))
                    ?.Name),
    ];

    private async Task<string> SearchAsync(AgentTurn turn, string query, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(query)) throw new ToolFailedException("Say what to look for.");

        var found = await passageSearch.FindAsync(
            turn.Scope with
            {
                Text = TextCut.ToLength(query, QueryMaxLength),
                Count = options.Value.PassagesPerSearch,
            },
            cancellationToken);
        if (found.Count == 0) return "Nothing was found.";

        var result = new StringBuilder();
        foreach (var passage in found) result.Append(Describe(turn, passage));

        return result.Append(AnswerFromPassages).ToString();
    }

    /// <summary>A passage the model has not seen comes with its text, if the turn still has room for it.</summary>
    private static string Describe(AgentTurn turn, Passage passage)
    {
        if (turn.Passages.FindNumberOrNull(passage.ChunkId) is { } shown)
        {
            return $"[{shown}] {passage.DocumentName}: shown above.\n\n";
        }

        var tokens = TextChunker.CountTokens(passage.Text);
        if (tokens > turn.TokensLeft) return "No room for more passages. Answer from the ones you have.\n\n";

        turn.Spend(tokens);

        return $"[{turn.Passages.Add(passage)}] {passage.DocumentName}\n{passage.Text}\n\n";
    }

    private async Task<string> ListAsync(AgentTurn turn, CancellationToken cancellationToken)
    {
        var documents = await passageSearch.Searchable(turn.Scope)
            .OrderBy(document => document.Name)
            .Select(document => new { document.Id, document.Name })
            .ToListAsync(cancellationToken);

        return string.Join('\n', documents.Select(document => $"{document.Name} (id: {document.Id})"));
    }

    private async Task<string> SummarizeAsync(AgentTurn turn, string documentId, CancellationToken cancellationToken)
    {
        var document = await FindDocumentOrNullAsync(turn, documentId, cancellationToken);
        if (document is not null) return await summarizer.SummarizeAsync(turn, document, cancellationToken);

        // With the choices in front of it, a model that guessed can call again with a real one.
        var documents = await ListAsync(turn, cancellationToken);

        throw new ToolFailedException($"{NoSuchDocument} Call {SummarizeName} again with one of these:\n{documents}");
    }

    /// <summary>
    /// By id, by name, or by words that fit only one name, because that is what small models pass. Always within the
    /// scope, so a document outside it is as unknown as one that does not exist.
    /// </summary>
    private async Task<FoundDocument?> FindDocumentOrNullAsync(
        AgentTurn turn,
        string? reference,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(reference)) return null;

        var documents = await passageSearch.Searchable(turn.Scope)
            .OrderBy(document => document.CreatedAt)
            .Select(document => new FoundDocument(document.Id, document.Name))
            .ToListAsync(cancellationToken);

        return Guid.TryParse(reference, out var id)
            ? documents.FirstOrDefault(document => document.Id == id)
            : DocumentReference.FindOrNull(documents, reference);
    }

    private static string? DecideQueryDetailOrNull(AIFunctionArguments arguments)
    {
        var query = ReadOrNull(arguments, QueryArgument);

        return string.IsNullOrWhiteSpace(query) ? null : TextCut.ToLength(query, DetailMaxLength);
    }

    private static string? ReadOrNull(AIFunctionArguments arguments, string name) =>
        arguments.TryGetValue(name, out var value) ? value?.ToString() : null;
}
