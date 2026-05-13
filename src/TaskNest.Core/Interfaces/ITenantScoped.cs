namespace TaskNest.Core.Interfaces;

/// <summary>Tenant'a ait olan entity'lerin işaretleme arayüzü. Global query filter bu interface'e göre uygulanır.</summary>
public interface ITenantScoped
{
    Guid TenantId { get; set; }
}
