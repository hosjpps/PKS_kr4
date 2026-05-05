using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TouristGuide.Data;
using TouristGuide.Models;

namespace TouristGuide.Controllers;

public class CitiesController : Controller
{
    private readonly TourismDbContext _db;

    public CitiesController(TourismDbContext db) => _db = db;

    public async Task<IActionResult> Index(string? search)
    {
        ViewData["Search"] = search;

        var cities = await _db.Cities.AsNoTracking().OrderBy(c => c.Name).ToListAsync();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var needle = search.Trim();
            cities = cities
                .Where(c => c.Name.Contains(needle, StringComparison.OrdinalIgnoreCase)
                         || c.Region.Contains(needle, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        return View(cities);
    }

    public async Task<IActionResult> Details(int id)
    {
        var city = await _db.Cities
            .AsNoTracking()
            .Include(c => c.Attractions)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (city is null) return NotFound();
        return View(city);
    }

    public IActionResult Create() => View(new City());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(City model)
    {
        if (!ModelState.IsValid) return View(model);
        _db.Cities.Add(model);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var city = await _db.Cities.FindAsync(id);
        if (city is null) return NotFound();
        return View(city);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, City model)
    {
        if (id != model.Id) return BadRequest();
        if (!ModelState.IsValid) return View(model);

        var existing = await _db.Cities.FindAsync(id);
        if (existing is null) return NotFound();

        existing.Name = model.Name;
        existing.Region = model.Region;
        existing.Population = model.Population;
        existing.ShortDescription = model.ShortDescription;
        existing.History = model.History;
        existing.PhotoUrl = model.PhotoUrl;
        existing.CoatOfArmsUrl = model.CoatOfArmsUrl;

        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Details), new { id = existing.Id });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var city = await _db.Cities.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
        if (city is null) return NotFound();
        return View(city);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var city = await _db.Cities.FindAsync(id);
        if (city is not null)
        {
            _db.Cities.Remove(city);
            await _db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }

    [Microsoft.AspNetCore.Mvc.ResponseCache(Duration = 0, Location = Microsoft.AspNetCore.Mvc.ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View();
}
