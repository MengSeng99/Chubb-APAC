using Claims.Domain.Events;

namespace Claims.Domain.Common;

/// <summary>
/// Base type for aggregate roots. Domain events are collected in memory and
/// dispatched to the outbox by the persistence layer inside the same transaction.
/// </summary>
public abstract class Entity
{
    private readonly List<IDomainEvent> _domainEvents = new();

    public Guid Id { get; protected set; } = Guid.NewGuid();

    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    protected void AddDomainEvent(IDomainEvent domainEvent) => _domainEvents.Add(domainEvent);

    public void ClearDomainEvents() => _domainEvents.Clear();
}
