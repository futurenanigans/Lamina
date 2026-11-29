namespace Lamina;

/// <summary>Thrown by a scan with <see cref="RegistrationStrategy.Throw"/> when the service type and key it registers
/// are already registered.</summary>
public sealed class DuplicateServiceRegistrationException : InvalidOperationException
{
    /// <summary>Creates the exception with the default message.</summary>
    public DuplicateServiceRegistrationException()
    {
    }

    /// <summary>Creates the exception with <paramref name="message"/>.</summary>
    /// <param name="message">Names the service that is already registered.</param>
    public DuplicateServiceRegistrationException(string message)
        : base(message)
    {
    }

    /// <summary>Creates the exception with <paramref name="message"/> and the exception that caused it.</summary>
    /// <param name="message">Names the service that is already registered.</param>
    /// <param name="innerException">The exception that caused this one.</param>
    public DuplicateServiceRegistrationException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
