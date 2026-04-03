using Microsoft.Extensions.Options;
using SitePecasEletricas.Options;

namespace SitePecasEletricas.Services;

/// <summary>
/// Job em background que atualiza o catalogo em intervalo fixo.
/// </summary>
public sealed class CatalogRefreshHostedService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly CatalogRefreshOptions _options;
    private readonly ILogger<CatalogRefreshHostedService> _logger;

    public CatalogRefreshHostedService(
        IServiceProvider serviceProvider,
        IOptions<CatalogRefreshOptions> options,
        ILogger<CatalogRefreshHostedService> logger)
    {
        _serviceProvider = serviceProvider;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            _logger.LogInformation("CatalogRefreshHostedService desabilitado por configuracao.");
            return;
        }

        var intervalHours = Math.Max(1, _options.IntervalHours);
        var delay = TimeSpan.FromHours(intervalHours);

        // Espera inicial curta para nao competir com bootstrap de startup.
        await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var refreshService = scope.ServiceProvider.GetRequiredService<ICatalogRefreshService>();

                var count = await refreshService.RefreshAsync(stoppingToken);
                _logger.LogInformation("Atualizacao periodica concluida com {Count} registros.", count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro na atualizacao periodica do catalogo.");
            }

            await Task.Delay(delay, stoppingToken);
        }
    }
}
