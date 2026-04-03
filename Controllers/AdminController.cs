using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SitePecasEletricas.Data;
using SitePecasEletricas.Models;
using SitePecasEletricas.Options;
using SitePecasEletricas.Services;

namespace SitePecasEletricas.Controllers;

/// <summary>
/// Endpoints administrativos para operacoes internas do catalogo.
/// Usa JWT para autenticacao (em adicao ao header key legado opcional).
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class AdminController : ControllerBase
{
    private readonly ICatalogImportService _catalogImportService;
    private readonly ICatalogRefreshService _catalogRefreshService;
    private readonly IPriceHistoryService _priceHistoryService;
    private readonly IJwtService _jwtService;
    private readonly AppDbContext _dbContext;
    private readonly IWebHostEnvironment _environment;
    private readonly AdminOptions _adminOptions;
    private readonly ILogger<AdminController> _logger;

    public AdminController(
        ICatalogImportService catalogImportService,
        ICatalogRefreshService catalogRefreshService,
        IPriceHistoryService priceHistoryService,
        IJwtService jwtService,
        AppDbContext dbContext,
        IWebHostEnvironment environment,
        IOptions<AdminOptions> adminOptions,
        ILogger<AdminController> logger)
    {
        _catalogImportService = catalogImportService;
        _catalogRefreshService = catalogRefreshService;
        _priceHistoryService = priceHistoryService;
        _jwtService = jwtService;
        _dbContext = dbContext;
        _environment = environment;
        _adminOptions = adminOptions.Value;
        _logger = logger;
    }

    /// <summary>
    /// Gera um token JWT para uso em futuras requisicões autenticadas.
    /// Usa a chave admin configurada para validacao.
    /// </summary>
    [HttpPost("generate-token")]
    public ActionResult<object> GenerateToken([FromBody] GenerateTokenRequest request)
    {
        if (!ValidateAdminCredentials(request.AdminApiKey))
        {
            return Unauthorized(new { message = "Admin API key invalida." });
        }

        var token = _jwtService.GenerateToken($"admin-{DateTime.UtcNow.Ticks}", "admin");
        _logger.LogInformation("Novo token JWT gerado para admin.");

        return Ok(new
        {
            token,
            expiresIn = 1440, // minutos
            type = "Bearer"
        });
    }

    /// <summary>
    /// Importa ofertas de um CSV para o banco SQLite.
    /// Requer autenticacao: JWT ou header key admin.
    /// </summary>
    [HttpPost("import-csv")]
    [Authorize]
    public async Task<ActionResult<object>> ImportCsv([FromBody] ImportCsvRequest request, CancellationToken cancellationToken)
    {
        var resolvedPath = Path.IsPathRooted(request.CsvPath)
            ? request.CsvPath
            : Path.Combine(_environment.ContentRootPath, request.CsvPath);

        if (!System.IO.File.Exists(resolvedPath))
        {
            return BadRequest(new { message = $"Arquivo CSV nao encontrado: {resolvedPath}" });
        }

        var importedCount = await _catalogImportService.ImportFromCsvAsync(
            resolvedPath,
            request.ReplaceExisting,
            cancellationToken);

        _logger.LogInformation("Importacao CSV concluida: {Count} ofertas", importedCount);

        return Ok(new
        {
            importedCount,
            resolvedPath,
            replacedExisting = request.ReplaceExisting,
            timestamp = DateTime.UtcNow
        });
    }

    /// <summary>
    /// Aciona a rotina de refresh imediato(API externa com fallback CSV).
    /// </summary>
    [HttpPost("refresh-now")]
    [Authorize]
    public async Task<ActionResult<object>> RefreshNow(CancellationToken cancellationToken)
    {
        var refreshedCount = await _catalogRefreshService.RefreshAsync(cancellationToken);
        _logger.LogInformation("Refresh manual concluido: {Count} ofertas", refreshedCount);

        return Ok(new
        {
            refreshedCount,
            source = "external-api-then-csv-fallback",
            timestamp = DateTime.UtcNow
        });
    }

    /// <summary>
    /// Retorna dashboard com stats do catalogo (total de ofertas, veiculos, etc).
    /// </summary>
    [HttpGet("dashboard")]
    [Authorize]
    public async Task<ActionResult<object>> GetDashboard()
    {
        try
        {
            var totalOffers = await _dbContext.PartOffers.CountAsync();
            var byVehicle = await _dbContext.PartOffers
                .GroupBy(x => x.VehicleType)
                .Select(g => new { vehicleType = g.Key, count = g.Count() })
                .ToListAsync();

            var byPiece = await _dbContext.PartOffers
                .GroupBy(x => x.PieceName)
                .Select(g => new { pieceName = g.Key, count = g.Count() })
                .OrderByDescending(x => x.count)
                .Take(10)
                .ToListAsync();

            var priceStats = await _dbContext.PartOffers
                .Select(x => x.Price)
                .ToListAsync();

            var avgPrice = priceStats.Any() ? priceStats.Average() : 0m;
            var minPrice = priceStats.Any() ? priceStats.Min() : 0m;
            var maxPrice = priceStats.Any() ? priceStats.Max() : 0m;

            return Ok(new
            {
                totalOffers,
                byVehicle,
                topPieces = byPiece,
                priceStats = new { average = avgPrice, min = minPrice, max = maxPrice },
                timestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao gerar dashboard");
            return StatusCode(500, new { message = "Erro ao gerar dashboard" });
        }
    }

    /// <summary>
    /// Retorna historico de preco de uma oferta especifica.
    /// </summary>
    [HttpGet("price-history/{offerId}")]
    [Authorize]
    public async Task<ActionResult<object>> GetPriceHistory(int offerId, [FromQuery] int lastDays = 30)
    {
        try
        {
            var offer = await _dbContext.PartOffers.FirstOrDefaultAsync(x => x.Id == offerId);
            if (offer == null)
            {
                return NotFound(new { message = "Oferta nao encontrada" });
            }

            var history = await _priceHistoryService.GetPriceHistoryAsync(offerId, lastDays);
            var avgPrice = await _priceHistoryService.GetAveragePriceAsync(offerId, 7);

            return Ok(new
            {
                offerId,
                offerName = offer.Name,
                currentPrice = offer.Price,
                priceHistory = history.Select(x => new { date = x.RecordedAtUtc, price = x.Price }),
                averagePrice7Days = avgPrice,
                lastDays,
                timestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao obter historico de preco");
            return StatusCode(500, new { message = "Erro ao obter historico" });
        }
    }

    /// <summary>
    /// Limpa historico de precos muito antigo (> 90 dias por padrao).
    /// </summary>
    [HttpPost("cleanup-price-history")]
    [Authorize(Roles = "admin")]
    public async Task<ActionResult<object>> CleanupPriceHistory([FromQuery] int olderThanDays = 90)
    {
        try
        {
            await _priceHistoryService.CleanupOldHistoryAsync(olderThanDays);
            _logger.LogInformation("Limpeza de historico concluida: {Days} dias removidos", olderThanDays);

            return Ok(new
            {
                message = $"Historico anterior a {olderThanDays} dias removido",
                timestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao limpar historico");
            return StatusCode(500, new { message = "Erro ao limpar historico" });
        }
    }

    /// <summary>
    /// Retorna lista de todas as ofertas (com paginacao).
    /// </summary>
    [HttpGet("offers")]
    [Authorize]
    public async Task<ActionResult<object>> ListOffers([FromQuery] int skip = 0, [FromQuery] int take = 50)
    {
        try
        {
            var total = await _dbContext.PartOffers.CountAsync();
            var offers = await _dbContext.PartOffers
                .OrderBy(x => x.Id)
                .Skip(skip)
                .Take(Math.Min(take, 200))
                .AsNoTracking()
                .ToListAsync();

            return Ok(new
            {
                total,
                skip,
                take,
                count = offers.Count,
                offers = offers.Select(x => new
                {
                    x.Id,
                    x.Name,
                    x.PieceName,
                    x.Voltage,
                    x.Power,
                    x.ConnectorType,
                    x.VehicleType,
                    x.Price,
                    x.DeliveryDays,
                    x.SellerReputation
                }),
                timestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao listar ofertas");
            return StatusCode(500, new { message = "Erro ao listar ofertas" });
        }
    }

    private bool ValidateAdminCredentials(string? providedKey)
    {
        if (string.IsNullOrEmpty(providedKey))
        {
            return false;
        }

        return string.Equals(providedKey, _adminOptions.ApiKey, StringComparison.Ordinal);
    }
}

/// <summary>
/// Request para gerar novo token JWT.
/// </summary>
public sealed class GenerateTokenRequest
{
    public string AdminApiKey { get; set; } = string.Empty;
}

