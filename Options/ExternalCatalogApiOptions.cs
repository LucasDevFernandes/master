namespace SitePecasEletricas.Options;

/// <summary>
/// Configuracoes para consumir uma API externa de catalogo.
/// </summary>
public sealed class ExternalCatalogApiOptions
{
    public const string SectionName = "ExternalCatalogApi";

    // Habilita tentativa de sincronizacao via API antes do fallback CSV.
    public bool Enabled { get; set; } = false;

    // URL base do parceiro (ex.: https://api.parceiro.com).
    public string BaseUrl { get; set; } = string.Empty;

    // Provider da fonte externa: generic ou mercadolivre.
    public string Provider { get; set; } = "generic";

    // Caminho do endpoint que retorna a lista de ofertas.
    public string OffersPath { get; set; } = "/offers";

    // Site id usado no provider Mercado Livre (MLB = Brasil).
    public string MercadoLivreSiteId { get; set; } = "MLB";

    // Termos usados para consultar API externa quando o provider precisa de query.
    public string[] SearchTerms { get; set; } = Array.Empty<string>();

    // Limite de resultados por termo em providers de busca.
    public int MaxResultsPerTerm { get; set; } = 20;

    // Timeout em segundos para nao travar o job de atualizacao.
    public int TimeoutSeconds { get; set; } = 12;

    // Token opcional caso o parceiro exija autenticacao bearer.
    public string BearerToken { get; set; } = string.Empty;
}
