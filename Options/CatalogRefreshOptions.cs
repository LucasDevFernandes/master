namespace SitePecasEletricas.Options;

/// <summary>
/// Configuracoes da rotina automatica de atualizacao de catalogo.
/// </summary>
public sealed class CatalogRefreshOptions
{
    public const string SectionName = "CatalogRefresh";

    // Liga/desliga o job periodico.
    public bool Enabled { get; set; } = true;

    // Intervalo em horas para cumprir RN-07 (ex.: 6 horas).
    public int IntervalHours { get; set; } = 6;

    // Caminho CSV de fallback quando API externa estiver indisponivel.
    public string CsvFallbackPath { get; set; } = "data/offers.csv";
}
