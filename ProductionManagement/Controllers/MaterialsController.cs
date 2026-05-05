using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductionManagement.Data;
using ProductionManagement.Models;

namespace ProductionManagement.Controllers;

public class MaterialsController : Controller
{
    private readonly ProductionDbContext _db;

    public MaterialsController(ProductionDbContext db) => _db = db;

    public async Task<IActionResult> Index(bool lowStock = false)
    {
        var query = _db.Materials.AsNoTracking().AsQueryable();
        if (lowStock) query = query.Where(m => m.Quantity <= m.MinimalStock);
        ViewData["LowStock"] = lowStock;
        return View(await query.OrderBy(m => m.Name).ToListAsync());
    }

    public IActionResult Create() => View(new Material());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Material model)
    {
        if (!ModelState.IsValid) return View(model);
        _db.Materials.Add(model);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Материал «{model.Name}» добавлен.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var material = await _db.Materials.FindAsync(id);
        if (material is null) return NotFound();
        return View(material);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Material model)
    {
        if (id != model.Id) return BadRequest();
        if (!ModelState.IsValid) return View(model);

        var existing = await _db.Materials.FindAsync(id);
        if (existing is null) return NotFound();

        existing.Name = model.Name;
        existing.UnitOfMeasure = model.UnitOfMeasure;
        existing.Quantity = model.Quantity;
        existing.MinimalStock = model.MinimalStock;
        await _db.SaveChangesAsync();

        TempData["Success"] = "Изменения сохранены.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Replenish(int id, decimal amount)
    {
        if (amount <= 0)
        {
            TempData["Error"] = "Сумма пополнения должна быть положительной.";
            return RedirectToAction(nameof(Index));
        }

        var material = await _db.Materials.FindAsync(id);
        if (material is null) return NotFound();

        material.Quantity += amount;
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Запас «{material.Name}» пополнен на {amount} {material.UnitOfMeasure}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var material = await _db.Materials.FindAsync(id);
        if (material is null) return NotFound();
        _db.Materials.Remove(material);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Материал «{material.Name}» удалён.";
        return RedirectToAction(nameof(Index));
    }
}
