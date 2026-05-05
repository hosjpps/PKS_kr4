using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TouristGuide.Data;
using TouristGuide.Models;

namespace TouristGuide.Controllers;

public class AttractionsController : Controller
{
    private readonly TourismDbContext _db;

    public AttractionsController(TourismDbContext db) => _db = db;

    public async Task<IActionResult> Details(int id)
    {
        var attraction = await _db.Attractions
            .AsNoTracking()
            .Include(a => a.City)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (attraction is null) return NotFound();
        return View(attraction);
    }

    public async Task<IActionResult> Create(int? cityId)
    {
        await PopulateCitiesAsync(cityId);
        return View(new Attraction { CityId = cityId ?? 0 });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Attraction model)
    {
        if (!await _db.Cities.AnyAsync(c => c.Id == model.CityId))
            ModelState.AddModelError(nameof(model.CityId), "Выбранный город не существует");

        if (!ModelState.IsValid)
        {
            await PopulateCitiesAsync(model.CityId);
            return View(model);
        }

        _db.Attractions.Add(model);
        await _db.SaveChangesAsync();
        return RedirectToAction("Details", "Cities", new { id = model.CityId });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var attraction = await _db.Attractions.FindAsync(id);
        if (attraction is null) return NotFound();
        await PopulateCitiesAsync(attraction.CityId);
        return View(attraction);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Attraction model)
    {
        if (id != model.Id) return BadRequest();

        if (!await _db.Cities.AnyAsync(c => c.Id == model.CityId))
            ModelState.AddModelError(nameof(model.CityId), "Выбранный город не существует");

        if (!ModelState.IsValid)
        {
            await PopulateCitiesAsync(model.CityId);
            return View(model);
        }

        var existing = await _db.Attractions.FindAsync(id);
        if (existing is null) return NotFound();

        existing.Name = model.Name;
        existing.CityId = model.CityId;
        existing.ShortDescription = model.ShortDescription;
        existing.History = model.History;
        existing.PhotoUrl = model.PhotoUrl;
        existing.OpeningHours = model.OpeningHours;
        existing.AdmissionPrice = model.AdmissionPrice;

        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Details), new { id = existing.Id });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var attraction = await _db.Attractions
            .AsNoTracking()
            .Include(a => a.City)
            .FirstOrDefaultAsync(a => a.Id == id);
        if (attraction is null) return NotFound();
        return View(attraction);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var attraction = await _db.Attractions.FindAsync(id);
        if (attraction is null) return RedirectToAction("Index", "Cities");

        var cityId = attraction.CityId;
        _db.Attractions.Remove(attraction);
        await _db.SaveChangesAsync();
        return RedirectToAction("Details", "Cities", new { id = cityId });
    }

    private async Task PopulateCitiesAsync(int? selected)
    {
        var cities = await _db.Cities
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new { c.Id, c.Name })
            .ToListAsync();
        ViewBag.Cities = new SelectList(cities, "Id", "Name", selected);
    }
}
