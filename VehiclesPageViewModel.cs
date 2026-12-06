using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;

namespace TrackDay;

public partial class VehiclesPageViewModel : ObservableObject
{
    private TrackDayDataService dataService;
    private Vehicles? editingVehicle;

    [ObservableProperty] private string name = "";
    [ObservableProperty] private VehicleKind kind;
    [ObservableProperty] private string? imagePath;
    [ObservableProperty] private string status = "";
    public ObservableCollection<Vehicles> Vehicles { get; } = new();

    public VehiclesPageViewModel(TrackDayDataService service) => dataService = service;

    public async Task LoadVehicles()
    {
        Vehicles.Clear();
        foreach (var vehicle in await dataService.GetVehicles()) Vehicles.Add(vehicle);
    }

    [RelayCommand]
    private async Task SaveVehicle()
    {
        if (string.IsNullOrWhiteSpace(Name)) { Status = "Írd be a jármű nevét."; return; }
        var vehicle = editingVehicle ?? new Vehicles();
        vehicle.Name = Name.Trim();
        vehicle.Kind = Kind;
        vehicle.ImagePath = ImagePath;
        await dataService.SaveVehicle(vehicle);
        await LoadVehicles();
        ClearForm();
        Status = "Jármű elmentve.";
    }
[RelayCommand]
    private void Edit(Vehicles vehicle)
    {
        editingVehicle = vehicle;
        Name = vehicle.Name;
        Kind = vehicle.Kind;
        ImagePath = vehicle.ImagePath;
        Status = "Jármű módosítása.";
    }

    [RelayCommand]
    private async Task Delete(Vehicles vehicle)
    {
        await dataService.DeleteVehicle(vehicle.Id);
        await LoadVehicles();
        Status = "Jármű törölve.";
    }

    [RelayCommand]
    private Task PickImage() => ChooseImage(false);

    [RelayCommand]
    private Task TakePhoto() => ChooseImage(true);

    private async Task ChooseImage(bool useCamera)
    {
        try
        {
            FileResult? file;
            if (useCamera)
            {
                if (!MediaPicker.Default.IsCaptureSupported)
                {
                    Status = "A kamera nem érhető el ezen az eszközön.";
                    return;
                }

                var permission = await Permissions.CheckStatusAsync<Permissions.Camera>();
                if (permission != PermissionStatus.Granted)
                    permission = await Permissions.RequestAsync<Permissions.Camera>();
                if (permission != PermissionStatus.Granted)
                {
                    Status = "A kamera használatához engedély szükséges.";
                    return;
                }

                file = await MediaPicker.Default.CapturePhotoAsync();
            }
            else
            {
                file = await MediaPicker.Default.PickPhotoAsync();
            }
            if (file == null) return;

            var path = Path.Combine(FileSystem.AppDataDirectory,
                $"vehicle_{Guid.NewGuid()}{Path.GetExtension(file.FileName)}");
            using var input = await file.OpenReadAsync();
            using var output = File.Create(path);
            await input.CopyToAsync(output);
            ImagePath = path;
        }
        catch (Exception ex) { Status = $"A kép nem érhető el: {ex.Message}"; }
    }

    private void ClearForm()
    {
        editingVehicle = null;
        Name = "";
        Kind = VehicleKind.Autó;
        ImagePath = null;
    }
}



