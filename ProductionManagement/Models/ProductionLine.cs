using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProductionManagement.Models;

public static class ProductionLineStatus
{
    public const string Active = "Active";
    public const string Stopped = "Stopped";

    public static readonly string[] All = { Active, Stopped };
}

public class ProductionLine
{
    public int Id { get; set; }

    [Required]
    [StringLength(120)]
    [Display(Name = "Название линии")]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(20)]
    [Display(Name = "Статус")]
    public string Status { get; set; } = ProductionLineStatus.Stopped;

    [Range(0.5, 2.0, ErrorMessage = "Коэффициент должен быть в диапазоне 0.5–2.0")]
    [Display(Name = "Коэффициент эффективности")]
    public double EfficiencyFactor { get; set; } = 1.0;

    [Display(Name = "Текущий заказ")]
    public int? CurrentWorkOrderId { get; set; }

    [ForeignKey(nameof(CurrentWorkOrderId))]
    public WorkOrder? CurrentWorkOrder { get; set; }

    public List<WorkOrder> AssignedWorkOrders { get; set; } = new();
}
