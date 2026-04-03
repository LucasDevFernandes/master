namespace SitePecasEletricas.Services;

/// <summary>
/// Interface para servico de historico de preco.
/// </summary>
public interface IPriceHistoryService
{
    /// <summary>
    /// Registra o preco atual de uma oferta no historico.
    /// </summary>
    Task RecordPriceAsync(int partOfferId, decimal price, string sourceName = "catalog-refresh");

    /// <summary>
    /// Retorna historico de precos (ultimos N dias) de uma oferta.
    /// </summary>
    Task<List<(DateTime RecordedAtUtc, decimal Price)>> GetPriceHistoryAsync(int partOfferId, int lastDays = 30);

    /// <summary>
    /// Retorna o preço médio dos últimos N dias para uma peça.
    /// </summary>
    Task<decimal?> GetAveragePriceAsync(int partOfferId, int lastDays = 7);

    /// <summary>
    /// Limpa histórico muito antigo (ex: > 90 dias).
    /// </summary>
    Task CleanupOldHistoryAsync(int olderThanDays = 90);
}
