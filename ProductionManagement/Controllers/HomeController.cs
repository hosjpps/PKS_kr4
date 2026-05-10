using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductionManagement.Data;
using ProductionManagement.Models;
using ProductionManagement.Services;

namespace ProductionManagement.Controllers;

public class HomeController : Controller
{
    private readonly ProductionDbContext _db;
    private readonly WorkOrderTicker _ticker;

    public HomeController(ProductionDbContext db, WorkOrderTicker ticker)
    {
        _db = db;
        _ticker = ticker;
    }

    public async Task<IActionResult> Index()
    {
        await _ticker.TickAsync();
        var summary = new DashboardSummary
        {
            ProductsCount      = await _db.Products.CountAsync(),
            MaterialsCount     = await _db.Materials.CountAsync(),
            LowStockMaterials  = await _db.Materials.CountAsync(m => m.Quantity <= m.MinimalStock),
            ActiveLines        = await _db.ProductionLines.CountAsync(l => l.Status == ProductionLineStatus.Active),
            PendingOrders      = await _db.WorkOrders.CountAsync(o => o.Status == WorkOrderStatus.Pending),
            InProgressOrders   = await _db.WorkOrders.CountAsync(o => o.Status == WorkOrderStatus.InProgress),
            CompletedOrders    = await _db.WorkOrders.CountAsync(o => o.Status == WorkOrderStatus.Completed)
        };
        return View(summary);
    }

    public IActionResult Error() => View();
}

public class DashboardSummary
{
    public int ProductsCount { get; set; }
    public int MaterialsCount { get; set; }
    public int LowStockMaterials { get; set; }
    public int ActiveLines { get; set; }
    public int PendingOrders { get; set; }
    public int InProgressOrders { get; set; }
    public int CompletedOrders { get; set; }
}
