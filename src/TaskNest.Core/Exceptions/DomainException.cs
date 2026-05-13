namespace TaskNest.Core.Exceptions;

/// <summary>Tüm domain exception'larının temel sınıfı. HTTP durum kodu ve hata kodu zorunludur.</summary>
public abstract class DomainException : Exception
{
    public abstract int StatusCode { get; }
    public abstract string ErrorCode { get; }

    protected DomainException(string message) : base(message) { }
}
