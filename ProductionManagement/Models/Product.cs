using System.ComponentModel.DataAnnotations;

namespace ProductionManagement.Models;

public class Product
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Укажите наименование")]
    [StringLength(150)]
    [Display(Name = "Наименование")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Описание")]
    public string? Description { get; set; }

    [Display(Name = "Технические характеристики (JSON)")]
    public string? Specifications { get; set; }

    [StringLength(80)]
    [Display(Name = "Категория")]
    public string? Category { get; set; }

    [Range(0, 1_000_000)]
    [Display(Name = "Минимальный запас")]
    public int MinimalStock { get; set; }

    [Range(1, 100_000, ErrorMessage = "Время производства должно быть положительным")]
    [Display(Name = "Время производства, мин/шт")]
    public int ProductionTimePerUnit { get; set; } = 1;

    public List<ProductMaterial> Materials { get; set; } = new();
    public List<WorkOrder> WorkOrders { get; set; } = new();
}
