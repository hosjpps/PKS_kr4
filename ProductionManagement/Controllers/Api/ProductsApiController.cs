using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductionManagement.Data;
using ProductionManagement.Models;

namespace ProductionManagement.Controllers.Api;

[ApiController]
[Route("api/products")]
public class ProductsApiController : ControllerBase
{
    private readonly ProductionDbContext _db;

    public ProductsApiController(ProductionDbContext db) => _db = db;

    public record ProductDto(int Id, string Name, string? Category, int ProductionTimePerUnit, int MinimalStock);

    public record ProductMaterialDto(int MaterialId, string Name, decimal QuantityNeeded, string Unit);

    public record CreateProductDto(string Name, int ProdTime, string? Category, string? Description);

    [HttpGet]
    public async Task<IEnumerable<ProductDto>> Get([FromQuery(Name = "category")] string? category)
    {
        var query = _db.Products.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(p => p.Category == category);
        return await query
            .OrderBy(p => p.Name)
            .Select(p => new ProductDto(p.Id, p.Name, p.Category, p.ProductionTimePerUnit, p.MinimalStock))
            .ToListAsync();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProductDto>> GetOne(int id)
    {
        var p = await _db.Products.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (p is null) return NotFound();
        return new ProductDto(p.Id, p.Name, p.Category, p.ProductionTimePerUnit, p.MinimalStock);
    }

    [HttpGet("{id:int}/materials")]
    public async Task<ActionResult<IEnumerable<ProductMaterialDto>>> GetMaterials(int id)
    {
        var exists = await _db.Products.AnyAsync(p => p.Id == id);
        if (!exists) return NotFound();

        var list = await _db.ProductMaterials
            .AsNoTracking()
            .Where(pm => pm.ProductId == id)
            .Include(pm => pm.Material)
            .Select(pm => new ProductMaterialDto(
                pm.MaterialId,
                pm.Material!.Name,
                pm.QuantityNeeded,
                pm.Material!.UnitOfMeasure))
            .ToListAsync();
        return list;
    }

    [HttpPost]
    public async Task<ActionResult<ProductDto>> Create([FromBody] CreateProductDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name)) return ValidationProblem("Имя обязательно");
        if (dto.ProdTime <= 0) return ValidationProblem("ProdTime должен быть положительным");

        var entity = new Product
        {
            Name = dto.Name.Trim(),
            ProductionTimePerUnit = dto.ProdTime,
            Category = string.IsNullOrWhiteSpace(dto.Category) ? null : dto.Category.Trim(),
            Description = dto.Description
        };
        _db.Products.Add(entity);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetOne), new { id = entity.Id },
            new ProductDto(entity.Id, entity.Name, entity.Category, entity.ProductionTimePerUnit, entity.MinimalStock));
    }
}
