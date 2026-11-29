namespace Lamina;

/// <summary>What a <see cref="ScanAttribute"/> does with a registration when earlier registrations are already in the
/// collection.</summary>
public enum RegistrationStrategy
{
    /// <summary>Adds the registration beside any earlier ones.</summary>
    Append = 0,
    /// <summary>Adds nothing when the same service type and key are already registered.</summary>
    Skip = 1,
    /// <summary>Throws a <see cref="DuplicateServiceRegistrationException"/> when the same service type and key are
    /// already registered.</summary>
    Throw = 2,
    /// <summary>Removes earlier registrations of the same service type and key, then adds the registration.</summary>
    ReplaceServiceType = 3,
    /// <summary>Removes earlier registrations with the same implementation type, whatever their service type and key,
    /// then adds the registration.</summary>
    ReplaceImplementationType = 4,
    /// <summary>Removes every earlier registration that <see cref="ReplaceServiceType"/> or
    /// <see cref="ReplaceImplementationType"/> would remove, then adds the registration.</summary>
    ReplaceAll = 5,
}
