namespace TrafficViolation.Supabase.Models;

public sealed class PersonFineSummary
{
    public string NationalId { get; set; } = string.Empty;

    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public decimal TotalFine { get; set; }

    public int ViolationCount { get; set; }

    public string FullName => $"{FirstName} {LastName}".Trim();
}
