using Microsoft.AspNetCore.Mvc;
using SitePecasEletricas.Models;
using SitePecasEletricas.Services;

namespace SitePecasEletricas.Controllers;

/// <summary>
/// Controller responsavel pela busca de pecas compativeis.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class PartsController : ControllerBase
{
    private readonly IPartSearchService _partSearchService;
    private readonly ILogger<PartsController> _logger;

    // Injetamos o servico para manter controller simples e focado em HTTP.
    public PartsController(IPartSearchService partSearchService, ILogger<PartsController> logger)
    {
        _partSearchService = partSearchService;
        _logger = logger;
    }

    /// <summary>
    /// Busca pecas compativeis e ordena por melhor custo-beneficio.
    /// </summary>
    [HttpPost("search")]
    [ProducesResponseType(typeof(IReadOnlyList<PartOfferResult>), StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyList<PartOfferResult>> Search([FromBody] PartSearchRequest request)
    {
        _logger.LogInformation("POST /api/parts/search PieceName={PieceName} VehicleType={VehicleType} Voltage={Voltage} Power={Power} ConnectorType={Connector} MaxPrice={MaxPrice} IP={RemoteIp}",
            request.PieceName, request.VehicleType, request.Voltage, request.Power,
            request.ConnectorType, request.MaxPrice,
            HttpContext.Connection.RemoteIpAddress);

        var results = _partSearchService.Search(request);

        _logger.LogInformation("Busca retornou {Count} resultados para PieceName={PieceName}.",
            results.Count, request.PieceName);

        return Ok(results);
    }
}
