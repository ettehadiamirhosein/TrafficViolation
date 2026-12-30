namespace TrafficViolation.Supabase.Models;

public sealed class Person
{
    public string NationalId { get; set; } = string.Empty;

    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public byte[]? Image { get; set; }

    public string FullName => $"{FirstName} {LastName}".Trim();
}
