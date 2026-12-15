namespace SupplyGrid360.Domain.Exceptions;

public abstract class DomainException : Exception
{
    public string ErrorCode { get; }

    protected DomainException(string message, string errorCode = "domain_error")
        : base(message)
    {
        ErrorCode = errorCode;
    }
}
