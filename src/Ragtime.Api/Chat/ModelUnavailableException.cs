namespace Ragtime.Api.Chat;

/// <summary>A model could not be reached, so there is nothing to answer with.</summary>
public sealed class ModelUnavailableException(Exception innerException)
    : Exception("The model is unavailable.", innerException);
