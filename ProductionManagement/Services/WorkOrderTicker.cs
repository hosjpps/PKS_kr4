using Microsoft.EntityFrameworkCore;
using ProductionManagement.Data;
using ProductionManagement.Models;

namespace ProductionManagement.Services;

/// Продвигает прогресс активных заказов по времени:
/// процент = elapsed / total. По достижении 100% — переводит в Completed
/// и снимает ссылку CurrentWorkOrderId с линии.
public class WorkOrderTicker
{
    private readonly ProductionDbContext _db;

    public WorkOrderTicker(ProductionDbContext db) => _db = db;

    public async Task TickAsync()
    {
        var inProgress = await _db.WorkOrders
            .Include(w => w.ProductionLine)
            .Where(w => w.Status == WorkOrderStatus.InProgress)
            .ToListAsync();

        if (inProgress.Count == 0) return;

        var now = DateTime.UtcNow;
        var changed = false;

        foreach (var w in inProgress)
        {
            var totalSeconds = (w.EstimatedEndDate - w.StartDate).TotalSeconds;
            int pct;
            if (totalSeconds <= 0)
            {
                pct = 100;
            }
            else
            {
                var elapsed = (now - w.StartDate).TotalSeconds;
                pct = (int)Math.Clamp(elapsed / totalSeconds * 100.0, 0, 100);
            }

            if (pct > w.ProgressPercent)
            {
                w.ProgressPercent = pct;
                changed = true;
            }

            if (pct >= 100 && w.Status != WorkOrderStatus.Completed)
            {
                w.Status = WorkOrderStatus.Completed;
                w.ProgressPercent = 100;
                if (w.ProductionLine is { } line && line.CurrentWorkOrderId == w.Id)
                    line.CurrentWorkOrderId = null;
                changed = true;
            }
        }

        if (changed) await _db.SaveChangesAsync();
    }
}
