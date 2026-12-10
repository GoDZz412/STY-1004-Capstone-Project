namespace IoTPlatform.Application.Exceptions;

/// <summary>Thrown by application services when a requested entity does not exist.</summary>
public sealed class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message) { }

    public NotFoundException(string entityName, object key)
        : base($"{entityName} with id '{key}' was not found.") { }
}
