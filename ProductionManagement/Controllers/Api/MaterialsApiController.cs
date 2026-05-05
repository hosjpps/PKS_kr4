using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductionManagement.Data;
using ProductionManagement.Models;

namespace ProductionManagement.Controllers.Api;

[ApiController]
[Route("api/materials")]
public class MaterialsApiController : ControllerBase
{
    private readonly ProductionDbContext _db;

    public MaterialsApiController(ProductionDbContext db) => _db = db;

    public record MaterialDto(int Id, string Name, decimal Quantity, string Unit, decimal MinimalStock, bool LowStock);

    public record CreateMaterialDto(string Name, decimal Quantity, string Unit, decimal MinStock);

    /// <summary>
    /// Изменение запаса. <c>Amount</c> — дельта (положительная — пополнение, отрицательная — расход).
    /// Это согласовано со спецификацией («изменить количество на складе») и UI-кнопкой «Пополнить».
    /// </summary>
    public record StockChangeDto(decimal Amount);

    [HttpGet]
    public async Task<IEnumerable<MaterialDto>> Get([FromQuery(Name = "low_stock")] bool lowStock = false)
    {
        var query = _db.Materials.AsNoTracking().AsQueryable();
        if (lowStock) query = query.Where(m => m.Quantity <= m.MinimalStock);
        return await query
            .OrderBy(m => m.Name)
            .Select(m => new MaterialDto(m.Id, m.Name, m.Quantity, m.UnitOfMeasure, m.MinimalStock, m.Quantity <= m.MinimalStock))
            .ToListAsync();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<MaterialDto>> GetOne(int id)
    {
        var m = await _db.Materials.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (m is null) return NotFound();
        return new MaterialDto(m.Id, m.Name, m.Quantity, m.UnitOfMeasure, m.MinimalStock, m.IsLowStock);
    }

    [HttpPost]
    public async Task<ActionResult<MaterialDto>> Create([FromBody] CreateMaterialDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            return ValidationProblem("Имя обязательно");
        if (dto.Quantity < 0 || dto.MinStock < 0)
            return ValidationProblem("Количество и минимальный запас должны быть неотрицательными");
        if (string.IsNullOrWhiteSpace(dto.Unit))
            return ValidationProblem("Единица измерения обязательна");

        var entity = new Material
        {
            Name = dto.Name.Trim(),
            Quantity = dto.Quantity,
            UnitOfMeasure = dto.Unit.Trim(),
            MinimalStock = dto.MinStock
        };
        _db.Materials.Add(entity);
        await _db.SaveChangesAsync();

        var result = new MaterialDto(entity.Id, entity.Name, entity.Quantity, entity.UnitOfMeasure, entity.MinimalStock, entity.IsLowStock);
        return CreatedAtAction(nameof(GetOne), new { id = entity.Id }, result);
    }

    [HttpPut("{id:int}/stock")]
    public async Task<ActionResult<MaterialDto>> ChangeStock(int id, [FromBody] StockChangeDto dto)
    {
        var material = await _db.Materials.FindAsync(id);
        if (material is null) return NotFound();

        var newQty = material.Quantity + dto.Amount;
        if (newQty < 0)
            return ValidationProblem($"Запас не может стать отрицательным (текущий: {material.Quantity}, дельта: {dto.Amount})");

        material.Quantity = newQty;
        await _db.SaveChangesAsync();
        return new MaterialDto(material.Id, material.Name, material.Quantity, material.UnitOfMeasure, material.MinimalStock, material.IsLowStock);
    }
}
