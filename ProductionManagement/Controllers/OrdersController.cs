using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ProductionManagement.Data;
using ProductionManagement.Models;
using ProductionManagement.Services;

namespace ProductionManagement.Controllers;

public class OrdersController : Controller
{
    private readonly ProductionDbContext _db;
    private readonly WorkOrderTicker _ticker;

    public OrdersController(ProductionDbContext db, WorkOrderTicker ticker)
    {
        _db = db;
        _ticker = ticker;
    }

    public async Task<IActionResult> Index(string? status, DateTime? date)
    {
        await _ticker.TickAsync();
        var query = _db.WorkOrders
            .AsNoTracking()
            .Include(w => w.Product)
            .Include(w => w.ProductionLine)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status))
        {
            var canonical = WorkOrderStatus.All.FirstOrDefault(s => string.Equals(s, status, StringComparison.OrdinalIgnoreCase));
            if (canonical is not null)
                query = query.Where(w => w.Status == canonical);
        }

        if (date is { } d)
        {
            var startUtc = DateTime.SpecifyKind(d.Date, DateTimeKind.Utc);
            var endUtc = startUtc.AddDays(1);
            query = query.Where(w => w.StartDate >= startUtc && w.StartDate < endUtc);
        }

        ViewData["Status"] = status;
        ViewData["Date"]   = date?.ToString("yyyy-MM-dd");

        return View(await query.OrderByDescending(w => w.StartDate).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        await _ticker.TickAsync();
        var order = await _db.WorkOrders
            .AsNoTracking()
            .Include(w => w.Product).ThenInclude(p => p!.Materials).ThenInclude(pm => pm.Material)
            .Include(w => w.ProductionLine)
            .FirstOrDefaultAsync(w => w.Id == id);
        if (order is null) return NotFound();
        return View(order);
    }

    public async Task<IActionResult> Create()
    {
        await PopulateAsync(null, null);
        return View(new WorkOrder { StartDate = DateTime.UtcNow });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(WorkOrder model)
    {
        var product = await _db.Products
            .Include(p => p.Materials).ThenInclude(pm => pm.Material)
            .FirstOrDefaultAsync(p => p.Id == model.ProductId);
        if (product is null)
            ModelState.AddModelError(nameof(model.ProductId), "Выберите существующий продукт");

        ProductionLine? line = null;
        if (model.ProductionLineId is int lineId)
        {
            line = await _db.ProductionLines.FindAsync(lineId);
            if (line is null)
                ModelState.AddModelError(nameof(model.ProductionLineId), "Выбранная линия не существует");
        }

        if (!ModelState.IsValid)
        {
            await PopulateAsync(model.ProductId, model.ProductionLineId);
            return View(model);
        }

        var efficiency = line?.EfficiencyFactor ?? 1.0;
        if (model.StartDate.Kind == DateTimeKind.Unspecified)
            model.StartDate = DateTime.SpecifyKind(model.StartDate, DateTimeKind.Local).ToUniversalTime();
        else if (model.StartDate.Kind == DateTimeKind.Local)
            model.StartDate = model.StartDate.ToUniversalTime();

        model.EstimatedEndDate = ProductionCalculator.CalculateEndDate(
            model.StartDate, model.Quantity, product!.ProductionTimePerUnit, efficiency);
        model.Status = WorkOrderStatus.Pending;
        model.ProgressPercent = 0;

        _db.WorkOrders.Add(model);
        await _db.SaveChangesAsync();

        var shortages = product.Materials
            .Where(pm => pm.Material is null || pm.Material.Quantity < pm.QuantityNeeded * model.Quantity)
            .Select(pm => pm.Material?.Name ?? $"#{pm.MaterialId}")
            .ToList();

        TempData["Success"] = $"Заказ #{model.Id} создан, расчётное завершение {model.EstimatedEndDate:g}.";
        if (shortages.Count > 0)
            TempData["Error"] = "Внимание: для запуска заказа недостаточно материалов: " + string.Join(", ", shortages);

        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Start(int id)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

        var order = await _db.WorkOrders
            .Include(w => w.Product).ThenInclude(p => p!.Materials).ThenInclude(pm => pm.Material)
            .Include(w => w.ProductionLine)
            .FirstOrDefaultAsync(w => w.Id == id);
        if (order is null) return NotFound();

        if (order.Status != WorkOrderStatus.Pending)
        {
            TempData["Error"] = "Запустить можно только заказ в статусе Pending.";
            return RedirectToAction(nameof(Index));
        }

        if (order.ProductionLineId is null)
        {
            TempData["Error"] = "У заказа не выбрана производственная линия.";
            return RedirectToAction(nameof(Index));
        }

        if (order.ProductionLine!.Status != ProductionLineStatus.Active)
        {
            TempData["Error"] = "Линия остановлена. Сначала запустите её.";
            return RedirectToAction(nameof(Index));
        }

        if (order.ProductionLine.CurrentWorkOrderId is int currentId && currentId != order.Id)
        {
            TempData["Error"] = $"Линия уже выполняет заказ #{currentId}.";
            return RedirectToAction(nameof(Index));
        }

        var shortages = new List<string>();
        foreach (var pm in order.Product!.Materials)
        {
            var needed = pm.QuantityNeeded * order.Quantity;
            if (pm.Material is null || pm.Material.Quantity < needed)
                shortages.Add(pm.Material?.Name ?? $"#{pm.MaterialId}");
        }
        if (shortages.Count > 0)
        {
            TempData["Error"] = "Недостаточно материалов: " + string.Join(", ", shortages);
            return RedirectToAction(nameof(Index));
        }

        foreach (var pm in order.Product!.Materials)
            pm.Material!.Quantity -= pm.QuantityNeeded * order.Quantity;

        var now = DateTime.UtcNow;
        order.StartDate = now;
        order.EstimatedEndDate = ProductionCalculator.CalculateEndDate(
            now, order.Quantity, order.Product!.ProductionTimePerUnit, order.ProductionLine.EfficiencyFactor);
        order.Status = WorkOrderStatus.InProgress;
        order.ProgressPercent = 0;
        order.ProductionLine.CurrentWorkOrderId = order.Id;
        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        TempData["Success"] = $"Заказ #{order.Id} запущен на линии «{order.ProductionLine.Name}».";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

        var order = await _db.WorkOrders
            .Include(w => w.Product).ThenInclude(p => p!.Materials).ThenInclude(pm => pm.Material)
            .Include(w => w.ProductionLine)
            .FirstOrDefaultAsync(w => w.Id == id);
        if (order is null) return NotFound();

        if (order.Status is WorkOrderStatus.Completed or WorkOrderStatus.Cancelled)
        {
            TempData["Error"] = "Заказ уже завершён или отменён.";
            return RedirectToAction(nameof(Index));
        }

        if (order.Status == WorkOrderStatus.InProgress)
        {
            var refund = (100 - order.ProgressPercent) / 100m;
            if (refund > 0 && order.Product is not null)
            {
                foreach (var pm in order.Product.Materials)
                {
                    if (pm.Material is null) continue;
                    pm.Material.Quantity += pm.QuantityNeeded * order.Quantity * refund;
                }
            }
        }

        if (order.ProductionLine is { CurrentWorkOrderId: var cid } line && cid == order.Id)
            line.CurrentWorkOrderId = null;

        order.Status = WorkOrderStatus.Cancelled;
        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        TempData["Success"] = $"Заказ #{order.Id} отменён.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reschedule(int id, DateTime startDate)
    {
        var order = await _db.WorkOrders
            .Include(w => w.Product)
            .Include(w => w.ProductionLine)
            .FirstOrDefaultAsync(w => w.Id == id);
        if (order is null) return NotFound();

        if (order.Status is WorkOrderStatus.Completed or WorkOrderStatus.Cancelled)
        {
            TempData["Error"] = "Изменить срок завершённого/отменённого заказа нельзя.";
            return RedirectToAction(nameof(Index));
        }

        if (startDate.Kind == DateTimeKind.Unspecified)
            startDate = DateTime.SpecifyKind(startDate, DateTimeKind.Local).ToUniversalTime();
        else if (startDate.Kind == DateTimeKind.Local)
            startDate = startDate.ToUniversalTime();

        var efficiency = order.ProductionLine?.EfficiencyFactor ?? 1.0;
        order.StartDate = startDate;
        order.EstimatedEndDate = ProductionCalculator.CalculateEndDate(
            startDate, order.Quantity, order.Product!.ProductionTimePerUnit, efficiency);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Заказ #{order.Id} перенесён на {startDate:g}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Progress(int id, int percent)
    {
        if (percent < 0 || percent > 100)
        {
            TempData["Error"] = "Прогресс должен быть от 0 до 100.";
            return RedirectToAction(nameof(Index));
        }

        var order = await _db.WorkOrders
            .Include(w => w.ProductionLine)
            .FirstOrDefaultAsync(w => w.Id == id);
        if (order is null) return NotFound();

        if (order.Status != WorkOrderStatus.InProgress)
        {
            TempData["Error"] = "Прогресс можно обновлять только у заказов в работе.";
            return RedirectToAction(nameof(Index));
        }

        order.ProgressPercent = percent;
        if (percent >= 100)
        {
            order.Status = WorkOrderStatus.Completed;
            if (order.ProductionLine is { CurrentWorkOrderId: var cid } line && cid == order.Id)
                line.CurrentWorkOrderId = null;
        }
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var order = await _db.WorkOrders.FindAsync(id);
        if (order is null) return NotFound();
        _db.WorkOrders.Remove(order);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Заказ #{id} удалён.";
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateAsync(int? productId, int? lineId)
    {
        ViewBag.Products = new SelectList(
            await _db.Products.AsNoTracking().OrderBy(p => p.Name).Select(p => new { p.Id, p.Name, p.ProductionTimePerUnit }).ToListAsync(),
            "Id", "Name", productId);
        ViewBag.Lines = new SelectList(
            await _db.ProductionLines.AsNoTracking().OrderBy(l => l.Name).Select(l => new { l.Id, l.Name, l.Status }).ToListAsync(),
            "Id", "Name", lineId);
    }
}
