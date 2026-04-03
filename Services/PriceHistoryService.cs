using Microsoft.EntityFrameworkCore;
using SitePecasEletricas.Data;
using SitePecasEletricas.Data.Entities;

namespace SitePecasEletricas.Services;

/// <summary>
/// Servico para rastrear e gerenciar historico de precos.
/// </summary>
public sealed class PriceHistoryService : IPriceHistoryService
{
    private readonly AppDbContext _dbContext;
    private readonly ILogger<PriceHistoryService> _logger;

    public PriceHistoryService(AppDbContext dbContext, ILogger<PriceHistoryService> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task RecordPriceAsync(int partOfferId, decimal price, string sourceName = "catalog-refresh")
    {
        _logger.LogDebug("Registrando histórico de preço. OfferId={OfferId} Price={Price} Source={Source}",
            partOfferId, price, sourceName);

        var history = new PriceHistoryEntity
        {
            PartOfferId = partOfferId,
            Price = price,
            RecordedAtUtc = DateTime.UtcNow,
            SourceName = sourceName
        };

        _dbContext.PriceHistories.Add(history);
        await _dbContext.SaveChangesAsync();
    }

    public async Task<List<(DateTime RecordedAtUtc, decimal Price)>> GetPriceHistoryAsync(int partOfferId, int lastDays = 30)
    {
        var since = DateTime.UtcNow.AddDays(-lastDays);

        var history = await _dbContext.PriceHistories
            .Where(x => x.PartOfferId == partOfferId && x.RecordedAtUtc >= since)
            .OrderBy(x => x.RecordedAtUtc)
            .Select(x => new { x.RecordedAtUtc, x.Price })
            .AsNoTracking()
            .ToListAsync();

        return history.Select(x => (x.RecordedAtUtc, x.Price)).ToList();
    }

    public async Task<decimal?> GetAveragePriceAsync(int partOfferId, int lastDays = 7)
    {
        var since = DateTime.UtcNow.AddDays(-lastDays);

        var avg = await _dbContext.PriceHistories
            .Where(x => x.PartOfferId == partOfferId && x.RecordedAtUtc >= since)
            .AsNoTracking()
            .AverageAsync(x => (decimal?)x.Price);

        return avg;
    }

    public async Task CleanupOldHistoryAsync(int olderThanDays = 90)
    {
        var cutoff = DateTime.UtcNow.AddDays(-olderThanDays);
        _logger.LogInformation("Iniciando limpeza do histórico de preços. Removendo registros anteriores a {Cutoff} (>{Days} dias).",
            cutoff, olderThanDays);

        var oldRecords = await _dbContext.PriceHistories
            .Where(x => x.RecordedAtUtc < cutoff)
            .ToListAsync();

        if (oldRecords.Any())
        {
            _dbContext.PriceHistories.RemoveRange(oldRecords);
            await _dbContext.SaveChangesAsync();
            _logger.LogInformation("Limpeza concluída: {Count} registros removidos.", oldRecords.Count);
        }
        else
        {
            _logger.LogDebug("Nenhum registro antigo encontrado para remover.");
        }
    }
}
