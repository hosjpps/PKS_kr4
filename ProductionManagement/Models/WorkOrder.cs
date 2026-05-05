using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProductionManagement.Models;

public static class WorkOrderStatus
{
    public const string Pending = "Pending";
    public const string InProgress = "InProgress";
    public const string Completed = "Completed";
    public const string Cancelled = "Cancelled";

    public static readonly string[] All = { Pending, InProgress, Completed, Cancelled };
}

public class WorkOrder
{
    public int Id { get; set; }

    [Required]
    [Display(Name = "Продукт")]
    public int ProductId { get; set; }

    [ForeignKey(nameof(ProductId))]
    public Product? Product { get; set; }

    [Display(Name = "Производственная линия")]
    public int? ProductionLineId { get; set; }

    [ForeignKey(nameof(ProductionLineId))]
    public ProductionLine? ProductionLine { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Количество должно быть положительным")]
    [Display(Name = "Количество")]
    public int Quantity { get; set; } = 1;

    [Display(Name = "Плановая дата начала")]
    [DataType(DataType.DateTime)]
    public DateTime StartDate { get; set; } = DateTime.UtcNow;

    [Display(Name = "Расчётная дата завершения")]
    [DataType(DataType.DateTime)]
    public DateTime EstimatedEndDate { get; set; } = DateTime.UtcNow.AddHours(1);

    [Required]
    [StringLength(20)]
    [Display(Name = "Статус")]
    public string Status { get; set; } = WorkOrderStatus.Pending;

    [Range(0, 100)]
    [Display(Name = "Прогресс, %")]
    public int ProgressPercent { get; set; }
}
