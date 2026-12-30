namespace TrafficViolation.Supabase.Models;

public sealed class Car
{
    public string PlateNumber { get; set; } = string.Empty;

    public string VehicleType { get; set; } = string.Empty;

    public short ManufactureYear { get; set; }
}
