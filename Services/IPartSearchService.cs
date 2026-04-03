using SitePecasEletricas.Models;

namespace SitePecasEletricas.Services;

/// <summary>
/// Contrato do servico que aplica as regras de busca e ranking.
/// </summary>
public interface IPartSearchService
{
    IReadOnlyList<PartOfferResult> Search(PartSearchRequest request);
}
