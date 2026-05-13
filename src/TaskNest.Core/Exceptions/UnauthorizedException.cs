namespace TaskNest.Core.Exceptions;

/// <summary>401 — Kimlik doğrulama başarısız.</summary>
public class UnauthorizedException : DomainException
{
    public override int StatusCode => 401;
    public override string ErrorCode { get; }

    public UnauthorizedException(string errorCode, string message)
        : base(message)
    {
        ErrorCode = errorCode;
    }
}
