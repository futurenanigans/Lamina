namespace Lamina;

/// <summary>Thrown when a service cannot be decorated, or when an undecorated service is requested and no registration
/// of it has been decorated.</summary>
public sealed class DecorationException : InvalidOperationException
{
    /// <summary>Creates the exception with the default message.</summary>
    public DecorationException()
    {
    }

    /// <summary>Creates the exception with <paramref name="message"/>.</summary>
    /// <param name="message">Names the service and the reason.</param>
    public DecorationException(string message)
        : base(message)
    {
    }

    /// <summary>Creates the exception with <paramref name="message"/> and the exception that caused it.</summary>
    /// <param name="message">Names the service and the reason.</param>
    /// <param name="innerException">The exception that caused this one.</param>
    public DecorationException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
