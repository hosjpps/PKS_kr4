using Microsoft.AspNetCore.Mvc;
using ProductionManagement.Data;
using ProductionManagement.Services;

namespace ProductionManagement.Controllers.Api;

[ApiController]
[Route("api/calculate")]
public class CalculateApiController : ControllerBase
{
    private readonly ProductionDbContext _db;

    public CalculateApiController(ProductionDbContext db) => _db = db;

    public record ProductionRequest(int ProductId, int Quantity, int? LineId);

    public record ProductionResponse(int ProductId, int Quantity, int Minutes, double Hours, double Efficiency);

    [HttpPost("production")]
    public async Task<ActionResult<ProductionResponse>> Production([FromBody] ProductionRequest req)
    {
        if (req.Quantity <= 0) return ValidationProblem("Quantity must be positive");

        var product = await _db.Products.FindAsync(req.ProductId);
        if (product is null) return NotFound("Unknown product");

        var efficiency = 1.0;
        if (req.LineId is int lid)
        {
            var line = await _db.ProductionLines.FindAsync(lid);
            if (line is null) return NotFound("Unknown line");
            efficiency = line.EfficiencyFactor;
        }

        var minutes = ProductionCalculator.CalculateMinutes(req.Quantity, product.ProductionTimePerUnit, efficiency);
        return new ProductionResponse(product.Id, req.Quantity, minutes, Math.Round(minutes / 60.0, 2), efficiency);
    }
}
