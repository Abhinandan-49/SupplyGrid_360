namespace SupplyGrid360.Domain.Exceptions;

public sealed class DuplicateEntityException : DomainException
{
    public DuplicateEntityException(string message)
        : base(message, "duplicate_entity")
    {
    }
}
