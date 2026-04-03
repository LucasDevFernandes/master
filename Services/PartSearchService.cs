using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using SitePecasEletricas.Data;
using SitePecasEletricas.Data.Entities;
using SitePecasEletricas.Models;

namespace SitePecasEletricas.Services;

/// <summary>
/// Implementacao do mecanismo de busca com dados persistidos no SQLite.
/// </summary>
public sealed class PartSearchService : IPartSearchService
{
    // Threshold simples para remover vendedores com baixa confiabilidade.
    private const double MinReputation = 3.0;
    private const string CacheKeyPrefix = "search:";
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(10);

    private readonly AppDbContext _dbContext;
    private readonly ICacheService _cacheService;
    private readonly ILogger<PartSearchService> _logger;

    public PartSearchService(AppDbContext dbContext, ICacheService cacheService, ILogger<PartSearchService> logger)
    {
        _dbContext = dbContext;
        _cacheService = cacheService;
        _logger = logger;
    }

    public IReadOnlyList<PartOfferResult> Search(PartSearchRequest request)
    {
        var cacheKey = BuildCacheKey(request);
        _logger.LogInformation("Busca iniciada. Peca={PieceName} Veiculo={VehicleType} Tensao={Voltage} Potencia={Power} Conector={Connector} PrecoMax={MaxPrice} CacheKey={CacheKey}",
            request.PieceName, request.VehicleType, request.Voltage, request.Power, request.ConnectorType, request.MaxPrice, cacheKey);

        // Tenta retornar resultado do cache para evitar consulta ao banco.
        if (_cacheService.GetOrComputeAsync<IReadOnlyList<PartOfferResult>>(cacheKey,
            () => Task.FromResult<IReadOnlyList<PartOfferResult>>(ExecuteSearch(request, cacheKey)),
            CacheTtl).GetAwaiter().GetResult() is { } cachedResult)
        {
            return cachedResult;
        }

        return Array.Empty<PartOfferResult>();
    }

    private IReadOnlyList<PartOfferResult> ExecuteSearch(PartSearchRequest request, string cacheKey)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();

        // Leitura em modo no-tracking porque e uma consulta sem alteracao dos dados.
        var catalog = _dbContext.PartOffers
            .AsNoTracking()
            .Select(ToModel)
            .ToList();

        _logger.LogDebug("Catalogo carregado: {Total} ofertas disponíveis. CacheKey={CacheKey}", catalog.Count, cacheKey);

        // 1) Normaliza a entrada para comparar texto de forma consistente.
        var normalizedRequest = NormalizeRequest(request);

        // 2) Aplica regra de validacao tecnica (RN-02) e filtros obrigatorios.
        var technicallyCompatible = catalog
            .Where(offer => IsCompatible(offer, normalizedRequest))
            .ToList();

        _logger.LogDebug("Apos filtro de compatibilidade: {Count}/{Total} ofertas. CacheKey={CacheKey}",
            technicallyCompatible.Count, catalog.Count, cacheKey);

        // 3) Exclui resultados ruins (RN-05): baixa reputacao, pouco dado tecnico ou inconsistencias.
        var qualityApproved = technicallyCompatible
            .Where(offer => offer.HasTechnicalDescription)
            .Where(offer => offer.SellerReputation >= MinReputation)
            .Where(IsConsistent)
            .ToList();

        _logger.LogDebug("Apos filtro de qualidade (reputacao >= {MinRep}): {Count} ofertas. CacheKey={CacheKey}",
            MinReputation, qualityApproved.Count, cacheKey);

        // 4) Aplica filtro de preco maximo quando o usuario informar.
        if (normalizedRequest.MaxPrice is not null)
        {
            var beforePrice = qualityApproved.Count;
            qualityApproved = qualityApproved
                .Where(offer => offer.Price <= normalizedRequest.MaxPrice.Value)
                .ToList();
            _logger.LogDebug("Apos filtro de preco maximo ({MaxPrice}): {After}/{Before} ofertas. CacheKey={CacheKey}",
                normalizedRequest.MaxPrice, qualityApproved.Count, beforePrice, cacheKey);
        }

        // 5) Se nada passou, devolve lista vazia para o frontend mostrar feedback.
        if (qualityApproved.Count == 0)
        {
            sw.Stop();
            _logger.LogWarning("Nenhuma oferta encontrada para a busca. PieceName={PieceName} VehicleType={VehicleType} Elapsed={ElapsedMs}ms CacheKey={CacheKey}",
                request.PieceName, request.VehicleType, sw.ElapsedMilliseconds, cacheKey);
            return Array.Empty<PartOfferResult>();
        }

        // 6) Calcula score de custo-beneficio (RN-04) e ordena por menor score.
        var scored = ScoreOffers(qualityApproved)
            .OrderBy(x => x.Score)
            .ToList();

        sw.Stop();
        _logger.LogInformation("Busca concluida: {ResultCount} resultados em {ElapsedMs}ms. MelhorScore={BestScore} MenorPreco={MinPrice} CacheKey={CacheKey}",
            scored.Count, sw.ElapsedMilliseconds,
            scored.FirstOrDefault()?.Score,
            scored.FirstOrDefault()?.Offer?.Price,
            cacheKey);

        return scored;
    }

    private static string BuildCacheKey(PartSearchRequest request)
    {
        var piece = (request.PieceName ?? string.Empty).Trim().ToLowerInvariant();
        var vehicle = (request.VehicleType ?? string.Empty).Trim().ToLowerInvariant();
        var voltage = (request.Voltage ?? string.Empty).Trim().ToLowerInvariant();
        var power = (request.Power ?? string.Empty).Trim().ToLowerInvariant();
        var connector = (request.ConnectorType ?? string.Empty).Trim().ToLowerInvariant();
        var maxPrice = request.MaxPrice?.ToString("F2") ?? "";
        return $"{CacheKeyPrefix}{piece}|{vehicle}|{voltage}|{power}|{connector}|{maxPrice}";
    }

    private static PartOffer ToModel(PartOfferEntity entity)
    {
        // Mapeamento simples da entidade de banco para o modelo usado na regra.
        return new PartOffer
        {
            Name = entity.Name,
            PieceName = entity.PieceName,
            Voltage = entity.Voltage,
            Power = entity.Power,
            ConnectorType = entity.ConnectorType,
            VehicleType = entity.VehicleType,
            Price = entity.Price,
            DeliveryDays = entity.DeliveryDays,
            SellerReputation = entity.SellerReputation,
            HasTechnicalDescription = entity.HasTechnicalDescription,
            SourceUrl = entity.SourceUrl
        };
    }

    private static PartSearchRequest NormalizeRequest(PartSearchRequest request)
    {
        // Cada campo textual passa por uma normalizacao simples para evitar mismatch por formato.
        return new PartSearchRequest
        {
            PieceName = NormalizeText(request.PieceName),
            Voltage = NormalizeElectricalValue(request.Voltage, "V"),
            Power = NormalizeElectricalValue(request.Power, "W"),
            ConnectorType = NormalizeText(request.ConnectorType),
            VehicleType = NormalizeText(request.VehicleType),
            MaxPrice = request.MaxPrice
        };
    }

    private static bool IsCompatible(PartOffer offer, PartSearchRequest request)
    {
        // Normaliza dados da oferta antes de comparar com o pedido.
        var offerPieceName = NormalizeText(offer.PieceName);
        var offerVoltage = NormalizeElectricalValue(offer.Voltage, "V");
        var offerPower = NormalizeElectricalValue(offer.Power, "W");
        var offerConnector = NormalizeText(offer.ConnectorType);
        var offerVehicle = NormalizeText(offer.VehicleType);

        // Cada comparacao opcional so e aplicada se o usuario informou o campo correspondente.
        return MatchesOptional(request.PieceName, offerPieceName)
            && MatchesOptional(request.Voltage, offerVoltage)
            && MatchesOptional(request.Power, offerPower)
            && MatchesOptional(request.ConnectorType, offerConnector)
            && MatchesOptional(request.VehicleType, offerVehicle);
    }

    private static bool IsConsistent(PartOffer offer)
    {
        // Regra de consistencia basica: campos essenciais tecnicos nao podem estar vazios.
        return !string.IsNullOrWhiteSpace(offer.Voltage)
            && !string.IsNullOrWhiteSpace(offer.Power)
            && !string.IsNullOrWhiteSpace(offer.ConnectorType)
            && !string.IsNullOrWhiteSpace(offer.VehicleType);
    }

    private static IEnumerable<PartOfferResult> ScoreOffers(IReadOnlyList<PartOffer> offers)
    {
        // Normalizacao min-max para deixar os fatores no mesmo intervalo [0,1].
        var minPrice = offers.Min(x => x.Price);
        var maxPrice = offers.Max(x => x.Price);
        var minDelivery = offers.Min(x => x.DeliveryDays);
        var maxDelivery = offers.Max(x => x.DeliveryDays);

        foreach (var offer in offers)
        {
            var normalizedPrice = NormalizeMinMax(offer.Price, minPrice, maxPrice);
            var normalizedDelivery = NormalizeMinMax(offer.DeliveryDays, minDelivery, maxDelivery);

            // Reputacao maior e melhor, por isso convertemos para custo invertido.
            var normalizedReputationCost = 1d - (offer.SellerReputation / 5d);

            // Pesos simples de MVP (podem ser ajustados com dados reais).
            const double priceWeight = 0.60;
            const double deliveryWeight = 0.25;
            const double reputationWeight = 0.15;

            var score = (normalizedPrice * priceWeight)
                      + (normalizedDelivery * deliveryWeight)
                      + (normalizedReputationCost * reputationWeight);

            yield return new PartOfferResult
            {
                Offer = offer,
                Score = Math.Round(score, 4),
                ScoreExplanation =
                    $"Score = preco({normalizedPrice:0.###})*{priceWeight} + " +
                    $"prazo({normalizedDelivery:0.###})*{deliveryWeight} + " +
                    $"reputacaoInvertida({normalizedReputationCost:0.###})*{reputationWeight}"
            };
        }
    }

    private static bool MatchesOptional(string? requestedValue, string actualValue)
    {
        // Campo nao informado no pedido significa "nao filtrar por isso".
        if (string.IsNullOrWhiteSpace(requestedValue))
        {
            return true;
        }

        return string.Equals(requestedValue, actualValue, StringComparison.OrdinalIgnoreCase);
    }

    private static string NormalizeText(string? value)
    {
        // Remove espacos extras e padroniza para comparacao case-insensitive.
        return string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : value.Trim().ToLowerInvariant();
    }

    private static string NormalizeElectricalValue(string? rawValue, string unit)
    {
        if (string.IsNullOrWhiteSpace(rawValue))
        {
            return string.Empty;
        }

        // Captura o numero principal (ex.: "48 volts" -> 48; "1000 watts" -> 1000).
        var match = Regex.Match(rawValue, @"\d+([\.,]\d+)?");
        if (!match.Success)
        {
            return NormalizeText(rawValue);
        }

        var normalizedNumber = match.Value.Replace(',', '.');
        var parsed = double.Parse(normalizedNumber, CultureInfo.InvariantCulture);

        // Evita sufixo decimal desnecessario quando o numero for inteiro.
        var formattedNumber = parsed % 1 == 0
            ? parsed.ToString("0", CultureInfo.InvariantCulture)
            : parsed.ToString("0.##", CultureInfo.InvariantCulture);

        return $"{formattedNumber}{unit}".ToLowerInvariant();
    }

    private static double NormalizeMinMax(decimal value, decimal min, decimal max)
    {
        if (max == min)
        {
            // Quando todos os valores sao iguais, custo relativo neutro.
            return 0d;
        }

        return (double)((value - min) / (max - min));
    }

    private static double NormalizeMinMax(int value, int min, int max)
    {
        if (max == min)
        {
            return 0d;
        }

        return (double)(value - min) / (max - min);
    }
}
