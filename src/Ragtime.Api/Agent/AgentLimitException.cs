namespace Ragtime.Api.Agent;

/// <summary>The turn may not make another model call.</summary>
internal sealed class AgentLimitException() : Exception("The agent reached its limit.");
