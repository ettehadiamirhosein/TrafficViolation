namespace TrafficViolation.Supabase.Models;

public sealed class PersonPlateFineSummary
{
    public string PlateNumber { get; set; } = string.Empty;

    public decimal TotalFine { get; set; }

    public int ViolationCount { get; set; }
}
