using System.Net.Http.Headers;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using SitePecasEletricas.Data.Entities;
using SitePecasEletricas.Models;
using SitePecasEletricas.Options;

namespace SitePecasEletricas.Services;

/// <summary>
/// Cliente HTTP para buscar ofertas em uma API externa de parceiro.
/// </summary>
public sealed class ExternalCatalogApiService : IExternalCatalogApiService
{
    private readonly HttpClient _httpClient;
    private readonly ExternalCatalogApiOptions _options;
    private readonly ILogger<ExternalCatalogApiService> _logger;

    public ExternalCatalogApiService(HttpClient httpClient, IOptions<ExternalCatalogApiOptions> options, ILogger<ExternalCatalogApiService> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<IReadOnlyList<PartOfferEntity>> FetchOffersAsync(CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled)
        {
            _logger.LogDebug("ExternalCatalogApi desabilitado por configuração. Nenhuma requisição será feita.");
            return Array.Empty<PartOfferEntity>();
        }

        if (string.Equals(_options.Provider, "mercadolivre", StringComparison.OrdinalIgnoreCase))
        {
            return await FetchFromMercadoLivreAsync(cancellationToken);
        }

        if (string.IsNullOrWhiteSpace(_options.BaseUrl))
        {
            _logger.LogError("ExternalCatalogApi.BaseUrl não configurada. Verifique appsettings.json.");
            throw new InvalidOperationException("ExternalCatalogApi.BaseUrl nao configurada.");
        }

        var requestUri = BuildUri(_options.BaseUrl, _options.OffersPath);
        _logger.LogInformation("Buscando ofertas na API externa. URL={RequestUri}", requestUri);

        using var request = new HttpRequestMessage(HttpMethod.Get, requestUri);
        request.Headers.UserAgent.ParseAdd("WebPecasBot/1.0 (+https://webpecas.local)");
        request.Headers.Accept.ParseAdd("application/json");

        // Se houver token, enviamos como bearer para compatibilidade com parceiros.
        if (!string.IsNullOrWhiteSpace(_options.BearerToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.BearerToken);
            _logger.LogDebug("Header Authorization adicionado à requisição externa.");
        }

        var sw = System.Diagnostics.Stopwatch.StartNew();
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        sw.Stop();

        _logger.LogInformation("Resposta da API externa: Status={StatusCode} Elapsed={ElapsedMs}ms URL={RequestUri}",
            (int)response.StatusCode, sw.ElapsedMilliseconds, requestUri);

        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        var payload = JsonSerializer.Deserialize<List<ExternalOfferDto>>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        if (payload is null || payload.Count == 0)
        {
            _logger.LogWarning("API externa retornou resposta vazia ou sem ofertas. URL={RequestUri}", requestUri);
            return Array.Empty<PartOfferEntity>();
        }

        _logger.LogInformation("API externa: {Count} ofertas recebidas. URL={RequestUri}", payload.Count, requestUri);
        return payload.Select(ToEntity).ToList();
    }

    private async Task<IReadOnlyList<PartOfferEntity>> FetchFromMercadoLivreAsync(CancellationToken cancellationToken)
    {
        var baseUrl = string.IsNullOrWhiteSpace(_options.BaseUrl)
            ? "https://api.mercadolibre.com"
            : _options.BaseUrl;

        var siteId = string.IsNullOrWhiteSpace(_options.MercadoLivreSiteId) ? "MLB" : _options.MercadoLivreSiteId;
        var maxPerTerm = Math.Clamp(_options.MaxResultsPerTerm, 1, 50);
        var terms = _options.SearchTerms
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (terms.Length == 0)
        {
            terms = ["controlador 48v", "bateria bike eletrica", "carregador bike eletrica", "motor bike eletrica"];
        }

        _logger.LogInformation("Iniciando coleta no Mercado Livre. Site={SiteId} Terms={TermsCount} MaxPerTerm={MaxPerTerm}",
            siteId, terms.Length, maxPerTerm);

        var offers = new List<PartOfferEntity>();
        var knownUrls = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var term in terms)
        {
            var endpoint = $"/sites/{siteId}/search";
            var requestUri = new Uri($"{baseUrl.TrimEnd('/')}{endpoint}?q={Uri.EscapeDataString(term)}&limit={maxPerTerm}", UriKind.Absolute);

            _logger.LogDebug("Mercado Livre request. Term={Term} URL={RequestUri}", term, requestUri);

            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, requestUri);
                request.Headers.UserAgent.ParseAdd("WebPecasBot/1.0 (+https://webpecas.local)");
                request.Headers.Accept.ParseAdd("application/json");
                using var response = await _httpClient.SendAsync(request, cancellationToken);

                if (response.StatusCode == HttpStatusCode.Forbidden)
                {
                    _logger.LogWarning("Mercado Livre API retornou 403 para o termo {Term}. Usando fallback web scraping.", term);
                    var scraped = await FetchFromMercadoLivreWebAsync(term, maxPerTerm, knownUrls, cancellationToken);
                    offers.AddRange(scraped);
                    continue;
                }

                response.EnsureSuccessStatusCode();

                var json = await response.Content.ReadAsStringAsync(cancellationToken);
                using var doc = JsonDocument.Parse(json);

                if (!doc.RootElement.TryGetProperty("results", out var results) || results.ValueKind != JsonValueKind.Array)
                {
                    _logger.LogWarning("Mercado Livre sem array de resultados para termo {Term}", term);
                    continue;
                }

                foreach (var item in results.EnumerateArray())
                {
                    var title = GetString(item, "title");
                    var permalink = GetString(item, "permalink");
                    var price = GetDecimal(item, "price");

                    if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(permalink) || price <= 0)
                    {
                        continue;
                    }

                    if (!knownUrls.Add(permalink))
                    {
                        continue;
                    }

                    var voltage = ExtractByRegex(title, @"\b(\d{2,3})\s*(v|volts?)\b", "V");
                    var power = ExtractByRegex(title, @"\b(\d{2,4})\s*(w|watts?)\b", "W");
                    var connector = InferConnectorType(title);
                    var vehicle = InferVehicleType(title);
                    var pieceName = InferPieceName(title, term);
                    var reputation = ParseSellerReputation(item);

                    offers.Add(new PartOfferEntity
                    {
                        Name = title,
                        PieceName = pieceName,
                        Voltage = voltage,
                        Power = power,
                        ConnectorType = connector,
                        VehicleType = vehicle,
                        Price = price,
                        DeliveryDays = 7,
                        SellerReputation = reputation,
                        HasTechnicalDescription = !string.IsNullOrWhiteSpace(voltage) || !string.IsNullOrWhiteSpace(power),
                        SourceUrl = permalink,
                        SourceName = "mercadolivre",
                        UpdatedAtUtc = DateTime.UtcNow
                    });
                }
            }
            catch (HttpRequestException ex)
            {
                _logger.LogWarning(ex, "Falha HTTP no termo {Term}. Tentando fallback web scraping.", term);
                var scraped = await FetchFromMercadoLivreWebAsync(term, maxPerTerm, knownUrls, cancellationToken);
                offers.AddRange(scraped);
            }
        }

        _logger.LogInformation("Mercado Livre retornou {Count} ofertas mapeadas.", offers.Count);
        return offers;
    }

    private async Task<List<PartOfferEntity>> FetchFromMercadoLivreWebAsync(
        string term,
        int maxPerTerm,
        HashSet<string> knownUrls,
        CancellationToken cancellationToken)
    {
        var termSlug = Uri.EscapeDataString(term).Replace("%20", "-").Replace("+", "-").ToLowerInvariant();
        var webUrl = new Uri($"https://lista.mercadolivre.com.br/{termSlug}", UriKind.Absolute);

        using var request = new HttpRequestMessage(HttpMethod.Get, webUrl);
        request.Headers.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/124.0.0.0 Safari/537.36");
        request.Headers.Accept.ParseAdd("text/html");

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        var html = await response.Content.ReadAsStringAsync(cancellationToken);
        var regex = new Regex("<a href=\\\"([^\\\"]+)\\\"[^>]*class=\\\"poly-component__title\\\"[^>]*>(.*?)</a>.*?aria-label=\\\"([^\\\"]+reais[^\\\"]*)\\\"", RegexOptions.IgnoreCase | RegexOptions.Singleline);
        var matches = regex.Matches(html);
        var offers = new List<PartOfferEntity>();

        foreach (Match match in matches.Take(maxPerTerm))
        {
            var url = WebUtility.HtmlDecode(match.Groups[1].Value);
            var titleRaw = match.Groups[2].Value;
            var title = WebUtility.HtmlDecode(Regex.Replace(titleRaw, "<.*?>", string.Empty)).Trim();
            var priceLabel = WebUtility.HtmlDecode(match.Groups[3].Value);
            var price = ParsePriceFromPortugueseLabel(priceLabel);

            if (string.IsNullOrWhiteSpace(url) || string.IsNullOrWhiteSpace(title) || price <= 0 || !knownUrls.Add(url))
            {
                continue;
            }

            var voltage = ExtractByRegex(title, @"\b(\d{2,3})\s*(v|volts?)\b", "V");
            var power = ExtractByRegex(title, @"\b(\d{2,4})\s*(w|watts?)\b", "W");

            offers.Add(new PartOfferEntity
            {
                Name = title,
                PieceName = InferPieceName(title, term),
                Voltage = voltage,
                Power = power,
                ConnectorType = InferConnectorType(title),
                VehicleType = InferVehicleType(title),
                Price = price,
                DeliveryDays = 7,
                SellerReputation = 4.0,
                HasTechnicalDescription = !string.IsNullOrWhiteSpace(voltage) || !string.IsNullOrWhiteSpace(power),
                SourceUrl = url,
                SourceName = "mercadolivre-web",
                UpdatedAtUtc = DateTime.UtcNow
            });
        }

        _logger.LogInformation("Fallback web Mercado Livre retornou {Count} ofertas para termo {Term}.", offers.Count, term);
        return offers;
    }

    private static decimal ParsePriceFromPortugueseLabel(string label)
    {
        // Exemplo: "55 reais com 49 centavos"
        var match = Regex.Match(label, @"(?<reais>\d+[\d\.]*)\s+reais(?:\s+com\s+(?<centavos>\d{1,2})\s+centavos)?", RegexOptions.IgnoreCase);
        if (!match.Success)
        {
            return 0m;
        }

        var reaisRaw = match.Groups["reais"].Value.Replace(".", string.Empty);
        var centavosRaw = match.Groups["centavos"].Success ? match.Groups["centavos"].Value.PadRight(2, '0') : "00";

        return decimal.TryParse($"{reaisRaw}.{centavosRaw}", out var parsed) ? parsed : 0m;
    }

    private static Uri BuildUri(string baseUrl, string path)
    {
        var normalizedPath = string.IsNullOrWhiteSpace(path) ? "/offers" : path;
        if (!normalizedPath.StartsWith('/'))
        {
            normalizedPath = "/" + normalizedPath;
        }

        return new Uri(baseUrl.TrimEnd('/') + normalizedPath, UriKind.Absolute);
    }

    private static PartOfferEntity ToEntity(ExternalOfferDto dto)
    {
        return new PartOfferEntity
        {
            Name = dto.Name,
            PieceName = dto.PieceName,
            Voltage = dto.Voltage,
            Power = dto.Power,
            ConnectorType = dto.ConnectorType,
            VehicleType = dto.VehicleType,
            Price = dto.Price,
            DeliveryDays = dto.DeliveryDays,
            SellerReputation = dto.SellerReputation,
            HasTechnicalDescription = dto.HasTechnicalDescription,
            SourceUrl = dto.SourceUrl,
            SourceName = "external-api",
            UpdatedAtUtc = DateTime.UtcNow
        };
    }

    private static string GetString(JsonElement item, string propertyName)
    {
        return item.TryGetProperty(propertyName, out var prop) && prop.ValueKind == JsonValueKind.String
            ? prop.GetString() ?? string.Empty
            : string.Empty;
    }

    private static decimal GetDecimal(JsonElement item, string propertyName)
    {
        if (!item.TryGetProperty(propertyName, out var prop))
        {
            return 0m;
        }

        return prop.ValueKind switch
        {
            JsonValueKind.Number => prop.GetDecimal(),
            JsonValueKind.String when decimal.TryParse(prop.GetString(), out var parsed) => parsed,
            _ => 0m
        };
    }

    private static string ExtractByRegex(string text, string pattern, string suffix)
    {
        var match = Regex.Match(text, pattern, RegexOptions.IgnoreCase);
        if (!match.Success)
        {
            return string.Empty;
        }

        var number = match.Groups[1].Value;
        return string.IsNullOrWhiteSpace(number) ? string.Empty : $"{number}{suffix}";
    }

    private static string InferConnectorType(string title)
    {
        var text = title.ToLowerInvariant();
        if (text.Contains("xt60")) return "xt60";
        if (text.Contains("anderson")) return "anderson";
        if (text.Contains("p4")) return "dc p4";
        return "indefinido";
    }

    private static string InferVehicleType(string title)
    {
        var text = title.ToLowerInvariant();
        if (text.Contains("patinete")) return "patinete";
        if (text.Contains("moto")) return "moto";
        if (text.Contains("bike") || text.Contains("bicicleta")) return "bike";
        return "bike";
    }

    private static string InferPieceName(string title, string term)
    {
        var text = $"{title} {term}".ToLowerInvariant();
        if (text.Contains("controlador")) return "controlador";
        if (text.Contains("bateria")) return "bateria";
        if (text.Contains("carregador")) return "carregador";
        if (text.Contains("motor")) return "motor";
        return "peca";
    }

    private static double ParseSellerReputation(JsonElement item)
    {
        if (!item.TryGetProperty("seller", out var seller) || seller.ValueKind != JsonValueKind.Object)
        {
            return 3.8d;
        }

        if (!seller.TryGetProperty("seller_reputation", out var repObj) || repObj.ValueKind != JsonValueKind.Object)
        {
            return 3.8d;
        }

        if (!repObj.TryGetProperty("level_id", out var levelProp) || levelProp.ValueKind != JsonValueKind.String)
        {
            return 3.8d;
        }

        var level = levelProp.GetString()?.ToLowerInvariant() ?? string.Empty;
        if (level.StartsWith("5_")) return 4.8d;
        if (level.StartsWith("4_")) return 4.3d;
        if (level.StartsWith("3_")) return 3.7d;
        if (level.StartsWith("2_")) return 3.2d;
        return 2.8d;
    }
}
