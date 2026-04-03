namespace SitePecasEletricas.Models;

/// <summary>
/// DTO esperado da API externa de catalogo.
/// </summary>
public sealed class ExternalOfferDto
{
    public string Name { get; set; } = string.Empty;
    public string PieceName { get; set; } = string.Empty;
    public string Voltage { get; set; } = string.Empty;
    public string Power { get; set; } = string.Empty;
    public string ConnectorType { get; set; } = string.Empty;
    public string VehicleType { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int DeliveryDays { get; set; }
    public double SellerReputation { get; set; }
    public bool HasTechnicalDescription { get; set; }
    public string SourceUrl { get; set; } = string.Empty;
}
