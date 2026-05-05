namespace ProductionManagement.Models;

public static class StatusDisplay
{
    public static string ForOrder(string status) => status switch
    {
        WorkOrderStatus.Pending    => "Ожидает",
        WorkOrderStatus.InProgress => "В работе",
        WorkOrderStatus.Completed  => "Выполнен",
        WorkOrderStatus.Cancelled  => "Отменён",
        _ => status
    };

    public static string ForOrderBadge(string status) => status switch
    {
        WorkOrderStatus.Pending    => "text-bg-secondary",
        WorkOrderStatus.InProgress => "text-bg-primary",
        WorkOrderStatus.Completed  => "text-bg-success",
        WorkOrderStatus.Cancelled  => "text-bg-warning",
        _ => "text-bg-light"
    };

    public static string ForLine(string status) => status switch
    {
        ProductionLineStatus.Active  => "Работает",
        ProductionLineStatus.Stopped => "Остановлена",
        _ => status
    };
}
