using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductionManagement.Data;
using ProductionManagement.Models;
using ProductionManagement.Services;

namespace ProductionManagement.Controllers.Api;

[ApiController]
[Route("api/lines")]
public class LinesApiController : ControllerBase
{
    private readonly ProductionDbContext _db;
    private readonly WorkOrderTicker _ticker;

    public LinesApiController(ProductionDbContext db, WorkOrderTicker ticker)
    {
        _db = db;
        _ticker = ticker;
    }

    public record LineDto(int Id, string Name, string Status, double Efficiency, int? CurrentWorkOrderId);

    public record StatusDto(string Status);

    public record ScheduleItemDto(int OrderId, int ProductId, string Product, int Quantity,
                                  DateTime StartDate, DateTime EndDate, string Status, int Progress);

    [HttpGet]
    public async Task<IEnumerable<LineDto>> Get([FromQuery(Name = "available")] bool available = false)
    {
        var query = _db.ProductionLines.AsNoTracking().AsQueryable();
        if (available)
        {
            query = query.Where(l => l.Status == ProductionLineStatus.Active && l.CurrentWorkOrderId == null);
        }
        return await query
            .OrderBy(l => l.Name)
            .Select(l => new LineDto(l.Id, l.Name, l.Status, l.EfficiencyFactor, l.CurrentWorkOrderId))
            .ToListAsync();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<LineDto>> GetOne(int id)
    {
        var l = await _db.ProductionLines.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (l is null) return NotFound();
        return new LineDto(l.Id, l.Name, l.Status, l.EfficiencyFactor, l.CurrentWorkOrderId);
    }

    [HttpPut("{id:int}/status")]
    public async Task<ActionResult<LineDto>> SetStatus(int id, [FromBody] StatusDto dto)
    {
        if (string.IsNullOrEmpty(dto.Status) ||
            !ProductionLineStatus.All.Any(s => string.Equals(s, dto.Status, StringComparison.OrdinalIgnoreCase)))
        {
            return ValidationProblem($"Status must be one of: {string.Join(", ", ProductionLineStatus.All)}");
        }

        var canonical = ProductionLineStatus.All.First(s => string.Equals(s, dto.Status, StringComparison.OrdinalIgnoreCase));

        var line = await _db.ProductionLines.FindAsync(id);
        if (line is null) return NotFound();

        if (canonical == ProductionLineStatus.Stopped && line.CurrentWorkOrderId is not null)
        {
            return Conflict($"Нельзя остановить линию: на ней выполняется заказ #{line.CurrentWorkOrderId}.");
        }

        line.Status = canonical;
        await _db.SaveChangesAsync();
        return new LineDto(line.Id, line.Name, line.Status, line.EfficiencyFactor, line.CurrentWorkOrderId);
    }

    [HttpGet("{id:int}/schedule")]
    public async Task<ActionResult<IEnumerable<ScheduleItemDto>>> GetSchedule(int id)
    {
        await _ticker.TickAsync();
        var exists = await _db.ProductionLines.AnyAsync(l => l.Id == id);
        if (!exists) return NotFound();

        return await _db.WorkOrders
            .AsNoTracking()
            .Where(w => w.ProductionLineId == id)
            .OrderBy(w => w.StartDate)
            .Select(w => new ScheduleItemDto(
                w.Id, w.ProductId, w.Product!.Name, w.Quantity,
                w.StartDate, w.EstimatedEndDate, w.Status, w.ProgressPercent))
            .ToListAsync();
    }
}
