namespace TaskNest.Core.Exceptions;

/// <summary>400 — Doğrulama hatası. Alan bazlı hata sözlüğü içerir.</summary>
public class ValidationException : DomainException
{
    public override int StatusCode => 400;
    public override string ErrorCode => "VALIDATION_ERROR";

    public IReadOnlyDictionary<string, string[]> Errors { get; }

    public ValidationException(IDictionary<string, string[]> errors)
        : base("Doğrulama hatası.")
    {
        Errors = new Dictionary<string, string[]>(errors);
    }
}
