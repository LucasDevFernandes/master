using Microsoft.AspNetCore.Mvc;
using SitePecasEletricas.Data;

namespace SitePecasEletricas.Controllers;

/// <summary>
/// Endpoints de saude para monitoramento e uptime checks.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class HealthController : ControllerBase
{
    private readonly AppDbContext _dbContext;
    private readonly ILogger<HealthController> _logger;

    public HealthController(AppDbContext dbContext, ILogger<HealthController> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    /// <summary>
    /// Verifica se a API esta no ar.
    /// </summary>
    [HttpGet]
    public ActionResult<object> Get()
    {
        _logger.LogDebug("GET /api/health verificado. IP={RemoteIp}", HttpContext.Connection.RemoteIpAddress);
        return Ok(new
        {
            status = "ok",
            service = "sitepecaseletricas",
            utcNow = DateTime.UtcNow
        });
    }

    /// <summary>
    /// Verifica conectividade basica com banco e quantidade de ofertas.
    /// </summary>
    [HttpGet("db")]
    public ActionResult<object> Db()
    {
        _logger.LogDebug("GET /api/health/db verificado. IP={RemoteIp}", HttpContext.Connection.RemoteIpAddress);

        try
        {
            // Count simples para validar consulta e tabela sem custo alto.
            var offersCount = _dbContext.PartOffers.Count();
            _logger.LogDebug("Banco acessível: {OffersCount} ofertas no banco.", offersCount);

            return Ok(new
            {
                status = "ok",
                offersCount,
                utcNow = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Falha ao verificar banco de dados no health check.");
            return StatusCode(503, new { status = "unhealthy", error = ex.Message });
        }
    }
}
