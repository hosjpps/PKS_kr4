using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ProductionManagement.Data;
using ProductionManagement.Models;

namespace ProductionManagement.Controllers;

public class ProductsController : Controller
{
    private readonly ProductionDbContext _db;

    public ProductsController(ProductionDbContext db) => _db = db;

    public async Task<IActionResult> Index(string? category, string? search)
    {
        var query = _db.Products.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(p => p.Category == category);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p => EF.Functions.Like(p.Name, $"%{search.Trim()}%"));

        ViewData["Search"] = search;
        ViewData["Category"] = category;
        ViewBag.Categories = await _db.Products
            .Where(p => p.Category != null)
            .Select(p => p.Category!)
            .Distinct()
            .OrderBy(c => c)
            .ToListAsync();

        return View(await query.OrderBy(p => p.Name).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var product = await _db.Products
            .AsNoTracking()
            .Include(p => p.Materials).ThenInclude(pm => pm.Material)
            .FirstOrDefaultAsync(p => p.Id == id);
        if (product is null) return NotFound();
        return View(product);
    }

    public async Task<IActionResult> Create()
    {
        await PopulateMaterialsAsync(null);
        return View(new Product());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Product model, int[] materialIds, decimal[] quantities)
    {
        ApplyMaterials(model, materialIds, quantities);

        if (!ModelState.IsValid)
        {
            await PopulateMaterialsAsync(model.Materials);
            return View(model);
        }

        _db.Products.Add(model);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Продукт «{model.Name}» создан.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var product = await _db.Products
            .Include(p => p.Materials)
            .FirstOrDefaultAsync(p => p.Id == id);
        if (product is null) return NotFound();
        await PopulateMaterialsAsync(product.Materials);
        return View(product);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Product model, int[] materialIds, decimal[] quantities)
    {
        if (id != model.Id) return BadRequest();

        var existing = await _db.Products
            .Include(p => p.Materials)
            .FirstOrDefaultAsync(p => p.Id == id);
        if (existing is null) return NotFound();

        if (!ModelState.IsValid)
        {
            ApplyMaterials(model, materialIds, quantities);
            await PopulateMaterialsAsync(model.Materials);
            return View(model);
        }

        existing.Name = model.Name;
        existing.Description = model.Description;
        existing.Specifications = model.Specifications;
        existing.Category = model.Category;
        existing.MinimalStock = model.MinimalStock;
        existing.ProductionTimePerUnit = model.ProductionTimePerUnit;

        existing.Materials.Clear();
        ApplyMaterials(existing, materialIds, quantities);

        await _db.SaveChangesAsync();
        TempData["Success"] = "Изменения сохранены.";
        return RedirectToAction(nameof(Details), new { id = existing.Id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var product = await _db.Products.FindAsync(id);
        if (product is null) return NotFound();
        _db.Products.Remove(product);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Продукт «{product.Name}» удалён.";
        return RedirectToAction(nameof(Index));
    }

    private static void ApplyMaterials(Product product, int[] materialIds, decimal[] quantities)
    {
        if (materialIds is null || quantities is null) return;
        var pairs = materialIds
            .Zip(quantities, (mid, qty) => (mid, qty))
            .Where(t => t.mid > 0 && t.qty > 0)
            .GroupBy(t => t.mid)
            .Select(g => g.First());

        foreach (var (materialId, quantity) in pairs)
        {
            product.Materials.Add(new ProductMaterial
            {
                MaterialId = materialId,
                QuantityNeeded = quantity
            });
        }
    }

    private async Task PopulateMaterialsAsync(IEnumerable<ProductMaterial>? selected)
    {
        var materials = await _db.Materials
            .AsNoTracking()
            .OrderBy(m => m.Name)
            .Select(m => new { m.Id, m.Name, m.UnitOfMeasure })
            .ToListAsync();
        ViewBag.AllMaterials = materials;
        ViewBag.SelectedMaterials = selected?
            .ToDictionary(pm => pm.MaterialId, pm => pm.QuantityNeeded)
            ?? new Dictionary<int, decimal>();
    }
}
