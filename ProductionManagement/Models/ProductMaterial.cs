using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProductionManagement.Models;

public class ProductMaterial
{
    public int ProductId { get; set; }
    public Product? Product { get; set; }

    public int MaterialId { get; set; }
    public Material? Material { get; set; }

    [Range(0.0001, double.MaxValue, ErrorMessage = "Количество должно быть положительным")]
    [Display(Name = "Расход на единицу продукта")]
    [Column(TypeName = "decimal(18,4)")]
    public decimal QuantityNeeded { get; set; }
}
