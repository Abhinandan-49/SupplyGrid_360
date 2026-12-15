using SupplyGrid360.Application.Abstractions;

namespace SupplyGrid360.Infrastructure.Time;

public sealed class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
}
