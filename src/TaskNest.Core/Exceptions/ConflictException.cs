namespace TaskNest.Core.Exceptions;

/// <summary>409 — Çakışma: duplicate slug, duplicate email vb.</summary>
public class ConflictException : DomainException
{
    public override int StatusCode => 409;
    public override string ErrorCode { get; }

    public ConflictException(string errorCode, string message)
        : base(message)
    {
        ErrorCode = errorCode;
    }
}
