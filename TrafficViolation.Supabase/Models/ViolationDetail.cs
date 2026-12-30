namespace TrafficViolation.Supabase.Models;

public sealed class ViolationDetail
{
    public DateTime ViolationDateTime { get; set; }

    public string PlateNumber { get; set; } = string.Empty;

    public string ViolationType { get; set; } = string.Empty;

    public decimal FineAmount { get; set; }
}
