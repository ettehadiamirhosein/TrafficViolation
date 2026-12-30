namespace TrafficViolation.Supabase.Models;

public sealed class Violation
{
    public string PersonNationalId { get; set; } = string.Empty;

    public string PlateNumber { get; set; } = string.Empty;

    public DateTime ViolationDateTime { get; set; }

    public string ViolationType { get; set; } = string.Empty;

    public decimal FineAmount { get; set; }
}
