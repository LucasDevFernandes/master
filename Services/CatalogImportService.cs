using System.Globalization;
using SitePecasEletricas.Data;
using SitePecasEletricas.Data.Entities;

namespace SitePecasEletricas.Services;

/// <summary>
/// Importador simples de CSV para alimentar catalogo com baixo custo.
/// </summary>
public sealed class CatalogImportService : ICatalogImportService
{
    private readonly AppDbContext _dbContext;
    private readonly ILogger<CatalogImportService> _logger;

    public CatalogImportService(AppDbContext dbContext, ILogger<CatalogImportService> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<int> ImportFromCsvAsync(string csvPath, bool replaceExisting, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Iniciando importação CSV. Arquivo={CsvPath} SubstituirExistentes={ReplaceExisting}", csvPath, replaceExisting);

        if (!File.Exists(csvPath))
        {
            _logger.LogError("Arquivo CSV não encontrado: {CsvPath}", csvPath);
            throw new FileNotFoundException($"Arquivo CSV nao encontrado: {csvPath}");
        }

        // Lemos todas as linhas para processar em lote.
        var lines = await File.ReadAllLinesAsync(csvPath, cancellationToken);
        _logger.LogDebug("CSV lido: {LineCount} linhas (incluindo cabeçalho). Arquivo={CsvPath}", lines.Length, csvPath);

        // Se o arquivo nao tiver conteudo util, nao fazemos nada.
        if (lines.Length <= 1)
        {
            _logger.LogWarning("CSV vazio ou apenas com cabeçalho. Arquivo={CsvPath}", csvPath);
            return 0;
        }

        // Limpa dados antigos quando solicitado.
        if (replaceExisting)
        {
            var removed = _dbContext.PartOffers.Count();
            _dbContext.PartOffers.RemoveRange(_dbContext.PartOffers);
            await _dbContext.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Catálogo anterior removido: {Removed} ofertas excluídas.", removed);
        }

        var importedCount = 0;

        // Comecamos da linha 1 porque linha 0 e o cabecalho.
        for (var i = 1; i < lines.Length; i++)
        {
            var line = lines[i].Trim();

            // Ignora linha vazia para evitar erro de parse.
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var columns = ParseCsvLine(line);

            // Estrutura esperada tem 11 colunas.
            if (columns.Count < 11)
            {
                _logger.LogWarning("Linha {LineNumber} ignorada: esperava 11 colunas mas encontrou {ColumnCount}. Conteúdo={Line}",
                    i, columns.Count, line.Length > 100 ? line[..100] + "..." : line);
                continue;
            }

            var entity = new PartOfferEntity
            {
                Name = columns[0],
                PieceName = columns[1],
                Voltage = columns[2],
                Power = columns[3],
                ConnectorType = columns[4],
                VehicleType = columns[5],
                Price = ParseDecimal(columns[6]),
                DeliveryDays = ParseInt(columns[7]),
                SellerReputation = ParseDouble(columns[8]),
                HasTechnicalDescription = ParseBool(columns[9]),
                SourceUrl = columns[10],
                SourceName = Path.GetFileName(csvPath),
                UpdatedAtUtc = DateTime.UtcNow
            };

            _dbContext.PartOffers.Add(entity);
            importedCount++;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Importação CSV concluída: {Imported}/{TotalLines} ofertas importadas. Arquivo={CsvPath}",
            importedCount, lines.Length - 1, csvPath);

        return importedCount;
    }

    public async Task<int> ReplaceCatalogAsync(IReadOnlyCollection<PartOfferEntity> offers, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Substituindo catálogo completo: {NewCount} novas ofertas.", offers.Count);

        // Substituicao total para manter consistencia entre fontes de dados.
        var removed = _dbContext.PartOffers.Count();
        _dbContext.PartOffers.RemoveRange(_dbContext.PartOffers);
        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogDebug("{Removed} ofertas antigas removidas do banco.", removed);

        if (offers.Count == 0)
        {
            _logger.LogWarning("ReplaceCatalogAsync chamado com lista vazia. Catálogo ficou vazio.");
            return 0;
        }

        _dbContext.PartOffers.AddRange(offers);
        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Catálogo substituído com sucesso: {Count} ofertas salvas.", offers.Count);

        return offers.Count;
    }

    private static List<string> ParseCsvLine(string line)
    {
        // Parser manual basico com suporte a aspas para campos contendo virgula.
        var values = new List<string>();
        var current = new System.Text.StringBuilder();
        var insideQuotes = false;

        foreach (var ch in line)
        {
            if (ch == '"')
            {
                insideQuotes = !insideQuotes;
                continue;
            }

            if (ch == ',' && !insideQuotes)
            {
                values.Add(current.ToString().Trim());
                current.Clear();
                continue;
            }

            current.Append(ch);
        }

        // Adiciona a ultima coluna apos terminar a varredura.
        values.Add(current.ToString().Trim());

        return values;
    }

    private static decimal ParseDecimal(string value)
    {
        // Aceita ponto ou virgula decimal para facilitar importacao de varias fontes.
        var normalized = value.Replace(',', '.');

        return decimal.TryParse(normalized, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : 0m;
    }

    private static int ParseInt(string value)
    {
        return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : 0;
    }

    private static double ParseDouble(string value)
    {
        var normalized = value.Replace(',', '.');

        return double.TryParse(normalized, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : 0d;
    }

    private static bool ParseBool(string value)
    {
        // Aceita varias representacoes para facilitar CSV de fornecedores diferentes.
        var normalized = value.Trim().ToLowerInvariant();

        return normalized is "true" or "1" or "sim" or "yes";
    }
}
