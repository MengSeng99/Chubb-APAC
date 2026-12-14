using Claims.Application.Common.Interfaces;

namespace Claims.Infrastructure;

/// <summary>All timestamps are stored as UTC.</summary>
public sealed class SystemClock : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
}
