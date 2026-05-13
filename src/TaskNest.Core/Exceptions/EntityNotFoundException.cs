namespace TaskNest.Core.Exceptions;

/// <summary>404 — İstenen kaynak bulunamadı veya farklı tenant'a ait (varlık sızdırılmaz).</summary>
public class EntityNotFoundException : DomainException
{
    public override int StatusCode => 404;
    public override string ErrorCode { get; }

    public EntityNotFoundException(string entityName, Guid id)
        : base($"{entityName} bulunamadı. Id: {id}")
    {
        ErrorCode = $"{entityName.ToUpperInvariant()}_NOT_FOUND";
    }

    public EntityNotFoundException(string errorCode, string message)
        : base(message)
    {
        ErrorCode = errorCode;
    }
}
