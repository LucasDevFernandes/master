namespace SitePecasEletricas.Models;

/// <summary>
/// Retorno final da API para exibicao ordenada no frontend.
/// </summary>
public sealed class PartOfferResult
{
    // Dados da oferta aprovada nas validacoes.
    public required PartOffer Offer { get; init; }

    // Menor score = melhor custo-beneficio.
    public required double Score { get; init; }

    // Detalhes para transparencia do ranking e aprendizado.
    public required string ScoreExplanation { get; init; }
}
