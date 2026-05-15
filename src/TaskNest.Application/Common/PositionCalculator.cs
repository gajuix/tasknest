namespace TaskNest.Application.Common;

/// <summary>
/// Kanban kart/kolon pozisyon hesabı.
/// Decimal ortalama algoritması: aynı iki öğe arasına sonsuz kez ekleme yapılabilir,
/// gap &lt; 0.001 olduğunda Hangfire job yeniden numaralandırma yapar (Phase 3).
/// </summary>
public static class PositionCalculator
{
    /// <summary>
    /// Yeni pozisyonu hesaplar.
    /// </summary>
    /// <param name="beforePosition">Önceki öğenin pozisyonu (null: listenin başına ekle)</param>
    /// <param name="afterPosition">Sonraki öğenin pozisyonu (null: listenin sonuna ekle)</param>
    public static decimal Calculate(decimal? beforePosition, decimal? afterPosition)
    {
        // Boş liste veya her ikisi de null → başlangıç değeri
        if (beforePosition is null && afterPosition is null)
            return 100m;

        // Listenin başına ekle: ilk öğenin yarısı
        if (beforePosition is null && afterPosition is not null)
            return afterPosition.Value / 2m;

        // Listenin sonuna ekle: son öğe + 100
        if (beforePosition is not null && afterPosition is null)
            return beforePosition.Value + 100m;

        // İki öğe arasına ekle: ortalama
        return (beforePosition!.Value + afterPosition!.Value) / 2m;
    }

    /// <summary>
    /// Gap &lt; 0.001 ise pozisyonların yeniden numaralandırılması gerekir.
    /// Phase 3'te Hangfire job bu durumu tetikler.
    /// </summary>
    public static bool NeedsRebalance(decimal before, decimal after)
        => (after - before) < 0.001m;
}
