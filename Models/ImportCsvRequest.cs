namespace SitePecasEletricas.Models;

/// <summary>
/// Payload para acionar importacao manual via endpoint administrativo.
/// </summary>
public sealed class ImportCsvRequest
{
    // Caminho relativo (a partir da raiz do projeto) ou absoluto do arquivo CSV.
    public string CsvPath { get; init; } = "data/offers.csv";

    // Define se a importacao deve substituir todo o catalogo atual.
    public bool ReplaceExisting { get; init; } = true;
}
