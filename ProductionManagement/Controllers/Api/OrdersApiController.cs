using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductionManagement.Data;
using ProductionManagement.Models;
using ProductionManagement.Services;

namespace ProductionManagement.Controllers.Api;

[ApiController]
[Route("api/orders")]
public class OrdersApiController : ControllerBase
{
    private readonly ProductionDbContext _db;
    private readonly WorkOrderTicker _ticker;

    public OrdersApiController(ProductionDbContext db, WorkOrderTicker ticker)
    {
        _db = db;
        _ticker = ticker;
    }

    public record OrderDto(int Id, int ProductId, string Product, int Quantity,
                           int? LineId, string? Line, string Status, int Progress,
                           DateTime StartDate, DateTime EndDate,
                           IReadOnlyList<string>? MaterialShortages = null);

    public record OrderDetailsDto(OrderDto Header, IEnumerable<MaterialDemandDto> Materials);

    public record MaterialDemandDto(int MaterialId, string Material, decimal PerUnit, decimal Total, string Unit, decimal CurrentStock);

    public record CreateOrderDto(int ProductId, int Quantity, int? LineId, DateTime? StartDate);

    public record ProgressDto(int Percent);

    [HttpGet]
    public async Task<ActionResult<IEnumerable<OrderDto>>> Get([FromQuery] string? status, [FromQuery] string? date)
    {
        await _ticker.TickAsync();
        var query = _db.WorkOrders
            .AsNoTracking()
            .Include(w => w.Product)
            .Include(w => w.ProductionLine)
            .AsQueryable();

        if (string.Equals(status, "active", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(w => w.Status == WorkOrderStatus.Pending || w.Status == WorkOrderStatus.InProgress);
        }
        else if (!string.IsNullOrWhiteSpace(status))
        {
            var canonical = WorkOrderStatus.All.FirstOrDefault(s => string.Equals(s, status, StringComparison.OrdinalIgnoreCase));
            if (canonical is null)
                return BadRequest($"Unknown status. Allowed: {string.Join(", ", WorkOrderStatus.All)}, active");
            query = query.Where(w => w.Status == canonical);
        }

        if (string.Equals(date, "today", StringComparison.OrdinalIgnoreCase))
        {
            var start = DateTime.SpecifyKind(DateTime.UtcNow.Date, DateTimeKind.Utc);
            var end = start.AddDays(1);
            query = query.Where(w => w.StartDate >= start && w.StartDate < end);
        }
        else if (DateTime.TryParse(date, out var d))
        {
            var start = DateTime.SpecifyKind(d.Date, DateTimeKind.Utc);
            var end = start.AddDays(1);
            query = query.Where(w => w.StartDate >= start && w.StartDate < end);
        }

        var rows = await query
            .OrderByDescending(w => w.StartDate)
            .Select(w => new
            {
                w.Id, w.ProductId, ProductName = w.Product!.Name,
                w.Quantity, w.ProductionLineId,
                LineName = w.ProductionLine != null ? w.ProductionLine.Name : null,
                w.Status, w.ProgressPercent, w.StartDate, w.EstimatedEndDate
            })
            .ToListAsync();

        return rows.Select(r => new OrderDto(
            r.Id, r.ProductId, r.ProductName, r.Quantity,
            r.ProductionLineId, r.LineName,
            r.Status, r.ProgressPercent, r.StartDate, r.EstimatedEndDate)).ToList();
    }

    [HttpGet("{id:int}/details")]
    public async Task<ActionResult<OrderDetailsDto>> GetDetails(int id)
    {
        await _ticker.TickAsync();
        var order = await _db.WorkOrders
            .AsNoTracking()
            .Include(w => w.Product).ThenInclude(p => p!.Materials).ThenInclude(pm => pm.Material)
            .Include(w => w.ProductionLine)
            .FirstOrDefaultAsync(w => w.Id == id);
        if (order is null) return NotFound();

        var header = new OrderDto(
            order.Id, order.ProductId, order.Product!.Name, order.Quantity,
            order.ProductionLineId, order.ProductionLine?.Name,
            order.Status, order.ProgressPercent, order.StartDate, order.EstimatedEndDate);

        var demands = order.Product.Materials.Select(pm => new MaterialDemandDto(
            pm.MaterialId,
            pm.Material!.Name,
            pm.QuantityNeeded,
            pm.QuantityNeeded * order.Quantity,
            pm.Material.UnitOfMeasure,
            pm.Material.Quantity));

        return new OrderDetailsDto(header, demands);
    }

    [HttpPost]
    public async Task<ActionResult<OrderDto>> Create([FromBody] CreateOrderDto dto)
    {
        if (dto.Quantity <= 0) return ValidationProblem("Quantity must be positive");

        var product = await _db.Products
            .Include(p => p.Materials).ThenInclude(pm => pm.Material)
            .FirstOrDefaultAsync(p => p.Id == dto.ProductId);
        if (product is null) return ValidationProblem("Unknown ProductId");

        ProductionLine? line = null;
        if (dto.LineId is int lid)
        {
            line = await _db.ProductionLines.FindAsync(lid);
            if (line is null) return ValidationProblem("Unknown LineId");
        }

        var startDate = dto.StartDate ?? DateTime.UtcNow;
        var efficiency = line?.EfficiencyFactor ?? 1.0;
        var endDate = ProductionCalculator.CalculateEndDate(startDate, dto.Quantity, product.ProductionTimePerUnit, efficiency);

        var shortages = product.Materials
            .Where(pm => pm.Material is null || pm.Material.Quantity < pm.QuantityNeeded * dto.Quantity)
            .Select(pm => pm.Material?.Name ?? $"#{pm.MaterialId}")
            .ToList();

        var order = new WorkOrder
        {
            ProductId = product.Id,
            Quantity = dto.Quantity,
            ProductionLineId = line?.Id,
            StartDate = startDate,
            EstimatedEndDate = endDate,
            Status = WorkOrderStatus.Pending
        };
        _db.WorkOrders.Add(order);
        await _db.SaveChangesAsync();

        var result = new OrderDto(order.Id, product.Id, product.Name, order.Quantity,
            order.ProductionLineId, line?.Name, order.Status, order.ProgressPercent,
            order.StartDate, order.EstimatedEndDate,
            shortages.Count > 0 ? shortages : null);
        return CreatedAtAction(nameof(GetDetails), new { id = order.Id }, result);
    }

    [HttpPut("{id:int}/progress")]
    public async Task<ActionResult<OrderDto>> UpdateProgress(int id, [FromBody] ProgressDto dto)
    {
        if (dto.Percent < 0 || dto.Percent > 100)
            return ValidationProblem("Percent must be in [0;100]");

        var order = await _db.WorkOrders
            .Include(w => w.Product)
            .Include(w => w.ProductionLine)
            .FirstOrDefaultAsync(w => w.Id == id);
        if (order is null) return NotFound();

        if (order.Status is WorkOrderStatus.Cancelled or WorkOrderStatus.Completed)
            return Conflict("Order is already completed or cancelled");

        if (order.Status != WorkOrderStatus.InProgress)
            return Conflict("Order is not in progress. Start it first via /Orders/Start (UI) so materials are reserved.");

        order.ProgressPercent = dto.Percent;
        if (dto.Percent >= 100)
        {
            order.Status = WorkOrderStatus.Completed;
            if (order.ProductionLine is { CurrentWorkOrderId: var cid } line && cid == order.Id)
                line.CurrentWorkOrderId = null;
        }

        await _db.SaveChangesAsync();
        return new OrderDto(order.Id, order.ProductId, order.Product!.Name, order.Quantity,
            order.ProductionLineId, order.ProductionLine?.Name,
            order.Status, order.ProgressPercent, order.StartDate, order.EstimatedEndDate);
    }
}
