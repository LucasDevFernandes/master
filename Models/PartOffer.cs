namespace SitePecasEletricas.Models;

/// <summary>
/// Oferta bruta de uma loja parceira ou fonte de dados.
/// </summary>
public sealed class PartOffer
{
    // Nome comercial da peca.
    public required string Name { get; init; }

    // Categoria da peca para organizacao basica (controlador, bateria, etc.).
    public required string PieceName { get; init; }

    // Campos tecnicos podem vir de formas diferentes e precisam normalizacao.
    public required string Voltage { get; init; }
    public required string Power { get; init; }
    public required string ConnectorType { get; init; }
    public required string VehicleType { get; init; }

    // Valores usados no ranking.
    public required decimal Price { get; init; }
    public required int DeliveryDays { get; init; }

    // Reputacao em escala de 0 a 5.
    public required double SellerReputation { get; init; }

    // Sinaliza se o anuncio possui dados tecnicos suficientes.
    public required bool HasTechnicalDescription { get; init; }

    // Link de destino (pode virar link de afiliado no futuro).
    public required string SourceUrl { get; init; }
}
