using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProductionManagement.Models;

public class Material
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Укажите наименование материала")]
    [StringLength(150)]
    [Display(Name = "Наименование")]
    public string Name { get; set; } = string.Empty;

    [Range(0, double.MaxValue)]
    [Display(Name = "Количество на складе")]
    [Column(TypeName = "decimal(18,3)")]
    public decimal Quantity { get; set; }

    [Required]
    [StringLength(20)]
    [Display(Name = "Единица измерения")]
    public string UnitOfMeasure { get; set; } = "шт";

    [Range(0, double.MaxValue)]
    [Display(Name = "Минимальный запас")]
    [Column(TypeName = "decimal(18,3)")]
    public decimal MinimalStock { get; set; }

    public bool IsLowStock => Quantity <= MinimalStock;

    public List<ProductMaterial> Products { get; set; } = new();
}
