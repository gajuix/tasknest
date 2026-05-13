namespace TaskNest.Core.Exceptions;

/// <summary>422 — İş kuralı ihlali: son owner silinemez, son admin kaldırılamaz vb.</summary>
public class BusinessRuleException : DomainException
{
    public override int StatusCode => 422;
    public override string ErrorCode { get; }

    public BusinessRuleException(string errorCode, string message)
        : base(message)
    {
        ErrorCode = errorCode;
    }
}
