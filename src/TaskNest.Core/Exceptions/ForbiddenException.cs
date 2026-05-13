namespace TaskNest.Core.Exceptions;

/// <summary>403 — Yetki yok. Sadece kullanıcının varlığını bildiği kaynaklar için kullanılır; yoksa 404 döndür.</summary>
public class ForbiddenException : DomainException
{
    public override int StatusCode => 403;
    public override string ErrorCode { get; }

    public ForbiddenException(string errorCode, string message)
        : base(message)
    {
        ErrorCode = errorCode;
    }
}
