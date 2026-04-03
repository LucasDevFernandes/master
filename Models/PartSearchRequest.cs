namespace SitePecasEletricas.Models;

/// <summary>
/// Representa os filtros informados pelo usuario na busca.
/// </summary>
public sealed class PartSearchRequest
{
    // Exemplo: "controlador", "bateria", "carregador".
    public string? PieceName { get; init; }

    // Exemplo esperado: 36V, 48V, 60V.
    public string? Voltage { get; init; }

    // Exemplo esperado: 500W, 1000W.
    public string? Power { get; init; }

    // Exemplo: XT60, Anderson, DC P4.
    public string? ConnectorType { get; init; }

    // Exemplo: bike, moto.
    public string? VehicleType { get; init; }

    // Filtro opcional de preco maximo para facilitar o uso.
    public decimal? MaxPrice { get; init; }
}
