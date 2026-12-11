namespace IoTPlatform.Application.Exceptions;

/// <summary>Thrown by application services when a request clashes with existing data (e.g. duplicate serial number).</summary>
public sealed class ConflictException : Exception
{
    public ConflictException(string message) : base(message) { }
}