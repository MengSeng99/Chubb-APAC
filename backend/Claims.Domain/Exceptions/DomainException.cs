namespace Claims.Domain.Exceptions;

/// <summary>A business rule was broken. Maps to HTTP 400 / 409 at the API boundary.</summary>
public class DomainException : Exception
{
    public DomainException(string message) : base(message)
    {
    }
}

/// <summary>The requested claim status change is not part of the claims lifecycle.</summary>
public sealed class InvalidStatusTransitionException : DomainException
{
    public InvalidStatusTransitionException(string from, string to, string reason)
        : base($"Cannot move claim from {from} to {to}. {reason}")
    {
    }
}
