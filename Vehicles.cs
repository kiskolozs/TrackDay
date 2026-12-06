using CommunityToolkit.Mvvm.ComponentModel;
using SQLite;

namespace TrackDay;

public enum VehicleKind
{
    Autó,
    Motor
}

public partial class Vehicles : ObservableObject
{
    [ObservableProperty]
    [property: PrimaryKey]
    Guid id = Guid.NewGuid();

    [ObservableProperty]
    string name;

    [ObservableProperty]
    VehicleKind kind;

    [ObservableProperty]
    string? imagePath;
}

