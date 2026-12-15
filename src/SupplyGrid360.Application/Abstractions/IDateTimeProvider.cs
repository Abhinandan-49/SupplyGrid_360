namespace SupplyGrid360.Application.Abstractions;

public interface IDateTimeProvider
{
    DateTime UtcNow { get; }
}
