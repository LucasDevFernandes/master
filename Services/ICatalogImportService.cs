namespace SitePecasEletricas.Services;

using SitePecasEletricas.Data.Entities;

/// <summary>
/// Contrato de importacao de ofertas vindas de fonte externa (CSV nesta etapa).
/// </summary>
public interface ICatalogImportService
{
    /// <summary>
    /// Importa dados de um CSV para o banco.
    /// </summary>
    /// <param name="csvPath">Caminho fisico do CSV.</param>
    /// <param name="replaceExisting">Se true, limpa dados atuais antes de inserir os novos.</param>
    /// <returns>Quantidade de linhas importadas.</returns>
    Task<int> ImportFromCsvAsync(string csvPath, bool replaceExisting, CancellationToken cancellationToken = default);

    /// <summary>
    /// Substitui o catalogo atual por uma lista de entidades pronta para persistencia.
    /// </summary>
    Task<int> ReplaceCatalogAsync(IReadOnlyCollection<PartOfferEntity> offers, CancellationToken cancellationToken = default);
}
