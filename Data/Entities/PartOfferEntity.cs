namespace SitePecasEletricas.Data.Entities;

/// <summary>
/// Entidade persistida no banco SQLite.
/// Separar entidade de modelo de API facilita evolucoes futuras.
/// </summary>
public sealed class PartOfferEntity
{
    // Chave primaria auto incremento no SQLite.
    public int Id { get; set; }

    // Campos descritivos da oferta.
    public string Name { get; set; } = string.Empty;
    public string PieceName { get; set; } = string.Empty;

    // Campos tecnicos usados na regra de compatibilidade.
    public string Voltage { get; set; } = string.Empty;
    public string Power { get; set; } = string.Empty;
    public string ConnectorType { get; set; } = string.Empty;
    public string VehicleType { get; set; } = string.Empty;

    // Campos de ranking.
    public decimal Price { get; set; }
    public int DeliveryDays { get; set; }
    public double SellerReputation { get; set; }

    // Campo de qualidade dos dados tecnicos.
    public bool HasTechnicalDescription { get; set; }

    // Link de origem da oferta (pode conter afiliado no futuro).
    public string SourceUrl { get; set; } = string.Empty;

    // Origem da importacao para rastreabilidade.
    public string SourceName { get; set; } = string.Empty;

    // Ajuda em auditoria de atualizacao de preco/estoque.
    public DateTime UpdatedAtUtc { get; set; }
}
