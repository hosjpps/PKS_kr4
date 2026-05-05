using ProductionManagement.Models;

namespace ProductionManagement.Data;

public static class DbInitializer
{
    public static void Seed(ProductionDbContext db)
    {
        db.Database.EnsureCreated();
        if (db.Products.Any() || db.Materials.Any() || db.ProductionLines.Any()) return;

        var steel = new Material { Name = "Сталь листовая", Quantity = 1200m, UnitOfMeasure = "кг", MinimalStock = 200m };
        var bolt  = new Material { Name = "Болт М8", Quantity = 50m, UnitOfMeasure = "шт", MinimalStock = 500m };
        var paint = new Material { Name = "Краска эмаль", Quantity = 80m, UnitOfMeasure = "литр", MinimalStock = 30m };
        db.Materials.AddRange(steel, bolt, paint);

        var stool = new Product
        {
            Name = "Табурет промышленный",
            Description = "Стальной табурет для производственных помещений.",
            Category = "Мебель",
            MinimalStock = 10,
            ProductionTimePerUnit = 25,
            Specifications = "{\"высота\":450,\"нагрузка_кг\":150}"
        };
        var rack = new Product
        {
            Name = "Стеллаж складской",
            Description = "Сборный стеллаж 2000×1000×500.",
            Category = "Мебель",
            MinimalStock = 5,
            ProductionTimePerUnit = 90,
            Specifications = "{\"полок\":4,\"высота_мм\":2000}"
        };
        db.Products.AddRange(stool, rack);
        db.SaveChanges();

        db.ProductMaterials.AddRange(
            new ProductMaterial { ProductId = stool.Id, MaterialId = steel.Id, QuantityNeeded = 4m },
            new ProductMaterial { ProductId = stool.Id, MaterialId = bolt.Id,  QuantityNeeded = 8m },
            new ProductMaterial { ProductId = stool.Id, MaterialId = paint.Id, QuantityNeeded = 0.2m },
            new ProductMaterial { ProductId = rack.Id,  MaterialId = steel.Id, QuantityNeeded = 18m },
            new ProductMaterial { ProductId = rack.Id,  MaterialId = bolt.Id,  QuantityNeeded = 32m },
            new ProductMaterial { ProductId = rack.Id,  MaterialId = paint.Id, QuantityNeeded = 0.7m }
        );

        db.ProductionLines.AddRange(
            new ProductionLine { Name = "Линия №1", Status = ProductionLineStatus.Active,  EfficiencyFactor = 1.0 },
            new ProductionLine { Name = "Линия №2", Status = ProductionLineStatus.Stopped, EfficiencyFactor = 1.2 }
        );

        db.SaveChanges();
    }
}
