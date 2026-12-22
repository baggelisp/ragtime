using Ragtime.Api.Chat;

namespace Ragtime.Api.Agent;

/// <param name="Scope">
/// The question, the visitor and the chosen collections. The tools are bound to it, and the model cannot change it.
/// </param>
public sealed record AgentRequest(PassageQuery Scope, Guid? ConversationId, IReadOnlyList<PastExchange> History);
