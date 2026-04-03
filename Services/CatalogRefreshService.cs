using Microsoft.Extensions.Options;
using SitePecasEletricas.Options;

namespace SitePecasEletricas.Services;

/// <summary>
/// Atualiza catalogo com prioridade para API externa e fallback CSV.
/// </summary>
public sealed class CatalogRefreshService : ICatalogRefreshService
{
    private readonly IExternalCatalogApiService _externalCatalogApiService;
    private readonly ICatalogImportService _catalogImportService;
    private readonly IPriceHistoryService _priceHistoryService;
    private readonly ICacheService _cacheService;
    private readonly IWebHostEnvironment _environment;
    private readonly CatalogRefreshOptions _refreshOptions;
    private readonly ILogger<CatalogRefreshService> _logger;

    public CatalogRefreshService(
        IExternalCatalogApiService externalCatalogApiService,
        ICatalogImportService catalogImportService,
        IPriceHistoryService priceHistoryService,
        ICacheService cacheService,
        IWebHostEnvironment environment,
        IOptions<CatalogRefreshOptions> refreshOptions,
        ILogger<CatalogRefreshService> logger)
    {
        _externalCatalogApiService = externalCatalogApiService;
        _catalogImportService = catalogImportService;
        _priceHistoryService = priceHistoryService;
        _cacheService = cacheService;
        _environment = environment;
        _refreshOptions = refreshOptions.Value;
        _logger = logger;
    }

    public async Task<int> RefreshAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Iniciando atualização do catálogo.");
        var sw = System.Diagnostics.Stopwatch.StartNew();
        int count;

        // Tentamos API externa primeiro para aproximar de dados de mercado em tempo real.
        try
        {
            var externalOffers = await _externalCatalogApiService.FetchOffersAsync(cancellationToken);
            if (externalOffers.Count > 0)
            {
                await _catalogImportService.ReplaceCatalogAsync(externalOffers, cancellationToken);
                count = externalOffers.Count;

                sw.Stop();
                _logger.LogInformation("Catálogo atualizado via API externa: {Count} ofertas em {ElapsedMs}ms.",
                    count, sw.ElapsedMilliseconds);

                _cacheService.RemoveByPrefix("search:");
                return count;
            }
        }
        catch (Exception ex)
        {
            // Qualquer falha da API externa nao derruba o processo: caimos para CSV.
            _logger.LogWarning(ex, "Falha ao atualizar catálogo via API externa. Executando fallback CSV.");
        }

        var csvPath = Path.IsPathRooted(_refreshOptions.CsvFallbackPath)
            ? _refreshOptions.CsvFallbackPath
            : Path.Combine(_environment.ContentRootPath, _refreshOptions.CsvFallbackPath);

        _logger.LogInformation("Usando fallback CSV: {CsvPath}", csvPath);
        count = await _catalogImportService.ImportFromCsvAsync(csvPath, replaceExisting: true, cancellationToken);

        sw.Stop();
        _logger.LogInformation("Catálogo atualizado via CSV: {Count} ofertas em {ElapsedMs}ms.",
            count, sw.ElapsedMilliseconds);

        _cacheService.RemoveByPrefix("search:");
        _logger.LogDebug("Cache de buscas invalidado após atualização do catálogo.");

        return count;
    }
}
