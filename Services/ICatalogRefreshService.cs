namespace SitePecasEletricas.Services;

/// <summary>
/// Contrato para atualizar catalogo por API externa com fallback para CSV.
/// </summary>
public interface ICatalogRefreshService
{
    Task<int> RefreshAsync(CancellationToken cancellationToken = default);
}
