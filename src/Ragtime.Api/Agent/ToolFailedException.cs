namespace Ragtime.Api.Agent;

/// <summary>An expected failure of a tool. The message is written for the model to read.</summary>
internal sealed class ToolFailedException(string message) : Exception(message);
