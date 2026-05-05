namespace ProductionManagement.Services;

public static class ProductionCalculator
{
    public static int CalculateMinutes(int quantity, int timePerUnitMinutes, double efficiencyFactor)
    {
        if (quantity <= 0) return 0;
        if (timePerUnitMinutes <= 0) return 0;
        var factor = efficiencyFactor <= 0 ? 1.0 : efficiencyFactor;
        return (int)Math.Ceiling((quantity * (double)timePerUnitMinutes) / factor);
    }

    public static DateTime CalculateEndDate(DateTime start, int quantity, int timePerUnitMinutes, double efficiencyFactor)
        => start.AddMinutes(CalculateMinutes(quantity, timePerUnitMinutes, efficiencyFactor));
}
