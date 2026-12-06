using SQLite;

namespace TrackDay;

public class Result
{
    [PrimaryKey]
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid VehicleId { get; set; }
    public string VehicleName { get; set; }
    public string VehicleType { get; set; } = "";
    public string? VehicleImagePath { get; set; }
    public DateTime Date { get; set; } = DateTime.Now;
    public double DurationSeconds { get; set; }
    public double MaxSpeedKmh { get; set; }
    public double AverageSpeedKmh { get; set; }
    public double? ZeroTo50Seconds { get; set; }
    public double? ZeroTo100Seconds { get; set; }
    public double? Time100MetersSeconds { get; set; }
    public double? Time400MetersSeconds { get; set; }
    public double MaxAccelerationG { get; set; }
    public double MaxDecelerationG { get; set; }
    public double MaxLateralLeftG { get; set; }
    public double MaxLateralRightG { get; set; }

    public string ZeroTo50Text => FormatResult("0–50 km/h", ZeroTo50Seconds);
    public string ZeroTo100Text => FormatResult("0–100 km/h", ZeroTo100Seconds);
    public string Time100MetersText => FormatResult("100 m", Time100MetersSeconds);
    public string Time400MetersText => FormatResult("400 m", Time400MetersSeconds);

    private static string FormatResult(string name, double? value)
    {
        return value.HasValue ? $"{name}: {value.Value:F2} s" : $"{name}: —";
    }
}
