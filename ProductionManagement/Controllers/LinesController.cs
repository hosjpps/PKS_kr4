using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductionManagement.Data;
using ProductionManagement.Models;
using ProductionManagement.Services;

namespace ProductionManagement.Controllers;

public class LinesController : Controller
{
    private readonly ProductionDbContext _db;
    private readonly WorkOrderTicker _ticker;

    public LinesController(ProductionDbContext db, WorkOrderTicker ticker)
    {
        _db = db;
        _ticker = ticker;
    }

    public async Task<IActionResult> Index()
    {
        await _ticker.TickAsync();
        var lines = await _db.ProductionLines
            .AsNoTracking()
            .Include(l => l.CurrentWorkOrder).ThenInclude(w => w!.Product)
            .Include(l => l.AssignedWorkOrders).ThenInclude(w => w.Product)
            .OrderBy(l => l.Name)
            .ToListAsync();
        return View(lines);
    }

    public IActionResult Create() => View(new ProductionLine());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProductionLine model)
    {
        if (!ProductionLineStatus.All.Contains(model.Status))
            ModelState.AddModelError(nameof(model.Status), "Неизвестный статус");

        if (!ModelState.IsValid) return View(model);

        _db.ProductionLines.Add(model);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Линия «{model.Name}» добавлена.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var line = await _db.ProductionLines.FindAsync(id);
        if (line is null) return NotFound();
        return View(line);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ProductionLine model)
    {
        if (id != model.Id) return BadRequest();
        if (!ProductionLineStatus.All.Contains(model.Status))
            ModelState.AddModelError(nameof(model.Status), "Неизвестный статус");
        if (!ModelState.IsValid) return View(model);

        var existing = await _db.ProductionLines.FindAsync(id);
        if (existing is null) return NotFound();

        existing.Name = model.Name;
        existing.Status = model.Status;
        existing.EfficiencyFactor = model.EfficiencyFactor;
        await _db.SaveChangesAsync();

        TempData["Success"] = "Изменения сохранены.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(int id)
    {
        var line = await _db.ProductionLines.FindAsync(id);
        if (line is null) return NotFound();

        if (line.Status == ProductionLineStatus.Active && line.CurrentWorkOrderId is not null)
        {
            TempData["Error"] = $"Нельзя остановить линию: на ней выполняется заказ #{line.CurrentWorkOrderId}.";
            return RedirectToAction(nameof(Index));
        }

        line.Status = line.Status == ProductionLineStatus.Active
            ? ProductionLineStatus.Stopped
            : ProductionLineStatus.Active;
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Линия «{line.Name}» — {StatusDisplay.ForLine(line.Status).ToLowerInvariant()}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> StartNext(int id)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

        var line = await _db.ProductionLines
            .Include(l => l.AssignedWorkOrders).ThenInclude(w => w.Product)
                .ThenInclude(p => p!.Materials).ThenInclude(pm => pm.Material)
            .FirstOrDefaultAsync(l => l.Id == id);
        if (line is null) return NotFound();

        if (line.Status != ProductionLineStatus.Active)
        {
            TempData["Error"] = "Линия остановлена. Сначала запустите её.";
            return RedirectToAction(nameof(Index));
        }
        if (line.CurrentWorkOrderId is not null)
        {
            TempData["Error"] = $"На линии уже выполняется заказ #{line.CurrentWorkOrderId}.";
            return RedirectToAction(nameof(Index));
        }

        var next = line.AssignedWorkOrders
            .Where(w => w.Status == WorkOrderStatus.Pending)
            .OrderBy(w => w.StartDate)
            .FirstOrDefault();
        if (next is null)
        {
            TempData["Error"] = "В очереди нет ожидающих заказов.";
            return RedirectToAction(nameof(Index));
        }

        var shortages = next.Product!.Materials
            .Where(pm => pm.Material is null || pm.Material.Quantity < pm.QuantityNeeded * next.Quantity)
            .Select(pm => pm.Material?.Name ?? $"#{pm.MaterialId}")
            .ToList();
        if (shortages.Count > 0)
        {
            TempData["Error"] = "Недостаточно материалов для запуска: " + string.Join(", ", shortages);
            return RedirectToAction(nameof(Index));
        }

        foreach (var pm in next.Product!.Materials)
            pm.Material!.Quantity -= pm.QuantityNeeded * next.Quantity;

        var now = DateTime.UtcNow;
        next.StartDate = now;
        next.EstimatedEndDate = Services.ProductionCalculator.CalculateEndDate(
            now, next.Quantity, next.Product!.ProductionTimePerUnit, line.EfficiencyFactor);
        next.Status = WorkOrderStatus.InProgress;
        next.ProgressPercent = 0;
        line.CurrentWorkOrderId = next.Id;

        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        TempData["Success"] = $"Запущен заказ #{next.Id} ({next.Product!.Name} × {next.Quantity}) на линии «{line.Name}».";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetEfficiency(int id, double efficiency)
    {
        if (efficiency < 0.5 || efficiency > 2.0)
        {
            TempData["Error"] = "Коэффициент эффективности должен быть в диапазоне 0.5–2.0.";
            return RedirectToAction(nameof(Index));
        }
        var line = await _db.ProductionLines.FindAsync(id);
        if (line is null) return NotFound();
        line.EfficiencyFactor = efficiency;
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Эффективность линии «{line.Name}» — {efficiency:F2}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var line = await _db.ProductionLines.FindAsync(id);
        if (line is null) return NotFound();
        _db.ProductionLines.Remove(line);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Линия «{line.Name}» удалена.";
        return RedirectToAction(nameof(Index));
    }
}
