using System.Collections.Concurrent;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using Claims.Domain.Events;

namespace Claims.Infrastructure.Outbox;

/// <summary>
/// Stores outbox payloads as readable JSON (enums as strings). The same shape is what a
/// Kafka publisher would send to external consumers.
/// </summary>
public static class OutboxSerializer
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private static readonly ConcurrentDictionary<string, Type?> TypeCache = new();

    public static Type? ResolveEventType(string typeName)
    {
        if (string.IsNullOrWhiteSpace(typeName))
        {
            return null;
        }

        return TypeCache.GetOrAdd(typeName, name =>
            typeof(IDomainEvent).Assembly
                .GetTypes()
                .FirstOrDefault(t => t.Name == name && typeof(IDomainEvent).IsAssignableFrom(t) && !t.IsInterface));
    }

    public static IDomainEvent? Deserialize(string typeName, string payloadJson)
    {
        var type = ResolveEventType(typeName);
        return type is null ? null : JsonSerializer.Deserialize(payloadJson, type, Options) as IDomainEvent;
    }
}
