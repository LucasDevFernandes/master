using SitePecasEletricas.Data.Entities;

namespace SitePecasEletricas.Services;

/// <summary>
/// Contrato para coletar ofertas de um parceiro externo via API.
/// </summary>
public interface IExternalCatalogApiService
{
    Task<IReadOnlyList<PartOfferEntity>> FetchOffersAsync(CancellationToken cancellationToken = default);
}
