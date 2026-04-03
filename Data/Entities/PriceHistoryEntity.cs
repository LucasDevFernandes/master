namespace SitePecasEletricas.Data.Entities;

/// <summary>
/// Rastreia o preço de cada oferta ao longo do tempo.
/// Permite identificar tendências, alertas e analytics.
/// </summary>
public sealed class PriceHistoryEntity
{
    public int Id { get; set; }

    // FK para PartOfferEntity
    public int PartOfferId { get; set; }
    public PartOfferEntity? PartOffer { get; set; }

    // Preço no dia/hora do histórico
    public decimal Price { get; set; }

    // Quando foi registrado
    public DateTime RecordedAtUtc { get; set; }

    // Fonte (pode vir de qual lugar - API externa, CSV, etc)
    public string SourceName { get; set; } = "catalog-refresh";
}
