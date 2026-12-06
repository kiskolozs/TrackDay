using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.Devices.Sensors;
using System.Collections.ObjectModel;

namespace TrackDay;

public partial class MainPageViewModel : ObservableObject
{
    private TrackDayDataService dataService;
    private System.Diagnostics.Stopwatch timer = new();
    private CancellationTokenSource? gpsTokenSource;
    private Vehicles? measuredVehicle;
    private Location? latestLocation;
    private Location? previousLocation;
    private Location? gpsStartLocation;
    private bool isArmed, timerStarted, gravityInitialized;
    private double gravityX, gravityY, gravityZ;
    private double distanceMeters, maxSpeed, speedSum;
    private double maxAccelerationG, maxDecelerationG, maxLateralLeftG, maxLateralRightG;
    private double gpsAccelerationG, gpsDecelerationG, gpsLateralLeftG, gpsLateralRightG;
    private double latestGpsSpeedKmh;
    private double? previousGpsBearing;
    private double? zeroTo50, zeroTo100, time100Meters, time400Meters;
    private int movementReadings, speedSamples;

    [ObservableProperty] 
    private string clock = "00:00.000";
    [ObservableProperty]
    private double currentSpeed;
    [ObservableProperty]
    private string status;
    [ObservableProperty]
    private bool isTiming;
    [ObservableProperty] 
    private Vehicles? selectedVehicle;
    [ObservableProperty]
    private string selectedVehicleText;
    public ObservableCollection<Vehicles> Vehicles { get; } = new();
    public MainPageViewModel(TrackDayDataService service) => dataService = service;

    partial void OnSelectedVehicleChanged(Vehicles? value)
    {
        SelectedVehicleText = value == null ? "Nincs kiválasztott jármű" : $"{value.Kind} · {value.Name}";
    }

    public async Task LoadVehicles()
    {
        Vehicles.Clear();
        foreach (var vehicle in await dataService.GetVehicles()) Vehicles.Add(vehicle);

        if (SelectedVehicle == null || !Vehicles.Any(vehicle => vehicle.Id == SelectedVehicle.Id))
            SelectedVehicle = Vehicles.FirstOrDefault(vehicle => vehicle.Kind == VehicleKind.Autó)
                ?? Vehicles.FirstOrDefault();
    }

    [RelayCommand]
    private void StartMeasurement()
    {
        if (isArmed) return;
        if (SelectedVehicle == null) { Status = "Nincs kiválasztott jármű."; return; }
        if (!Accelerometer.Default.IsSupported) { Status = "Gyorsulásmérő nem érhető el."; return; }

        try
        {
            measuredVehicle = SelectedVehicle;
            isArmed = true;
            timerStarted = false;
            IsTiming = false;
            movementReadings = speedSamples = 0;
            gravityInitialized = false;
            gravityX = gravityY = gravityZ = 0;
            distanceMeters = maxSpeed = speedSum = 0;
            maxAccelerationG = maxDecelerationG = maxLateralLeftG = maxLateralRightG = 0;
            gpsAccelerationG = gpsDecelerationG = gpsLateralLeftG = gpsLateralRightG = 0;
            latestGpsSpeedKmh = 0;
            previousGpsBearing = null;
            zeroTo50 = zeroTo100 = time100Meters = time400Meters = null;
            latestLocation = previousLocation = null;
            gpsStartLocation = null;
            Clock = "00:00.000";
            CurrentSpeed = 0;
            gpsTokenSource = new CancellationTokenSource();
            Accelerometer.Default.ReadingChanged += OnAccelerometerChanged;
            if (!Accelerometer.Default.IsMonitoring) Accelerometer.Default.Start(SensorSpeed.Game);
            _ = ReadGps(gpsTokenSource.Token);
            Status = "Mérés előkészítve.";
        }
        catch (Exception ex)
        {
            isArmed = false;
            StopSensors();
            Status = $"Nem indítható el: {ex.Message}";
        }
    }

    private void OnAccelerometerChanged(object? sender, AccelerometerChangedEventArgs e)
    {
        if (!isArmed) return;
        var a = e.Reading.Acceleration;
        if (!gravityInitialized)
        {
            gravityX = a.X;
            gravityY = a.Y;
            gravityZ = a.Z;
            gravityInitialized = true;
        }
        else
        {
            gravityX = 0.98 * gravityX + 0.02 * a.X;
            gravityY = 0.98 * gravityY + 0.02 * a.Y;
            gravityZ = 0.98 * gravityZ + 0.02 * a.Z;
        }

        var x = a.X - gravityX;
        var y = a.Y - gravityY;
        var z = a.Z - gravityZ;
        if (y > 0) maxAccelerationG = Math.Max(maxAccelerationG, y);
        if (y < 0) maxDecelerationG = Math.Max(maxDecelerationG, -y);
        if (x > 0) maxLateralRightG = Math.Max(maxLateralRightG, x);
        if (x < 0) maxLateralLeftG = Math.Max(maxLateralLeftG, -x);

        if (!IsTiming && Math.Sqrt(x * x + y * y + z * z) > 0.18) movementReadings++;
        else if (!IsTiming) movementReadings = 0;

        if (!timerStarted && !IsTiming && movementReadings >= 3)
            StartTimer(latestLocation);

    }

    private async Task UpdateClock()
    {
        while (IsTiming)
        {
            Clock = timer.Elapsed.ToString(@"hh\:mm\:ss\.fff");
            await Task.Delay(100);
        }
    }

    private async Task ReadGps(CancellationToken token)
    {
        try
        {
            while (!token.IsCancellationRequested)
            {
                var location = await Geolocation.Default.GetLocationAsync(
                    new GeolocationRequest(GeolocationAccuracy.Best, TimeSpan.FromSeconds(8)), token);
                if (location != null)
                {
                    var speed = CalculateSpeed(location, latestLocation);
                    if (isArmed)
                        MainThread.BeginInvokeOnMainThread(() =>
                        {
                            if (isArmed) CurrentSpeed = speed;
                        });

                    if (isArmed && latestLocation != null)
                        UpdateGpsGEstimates(latestLocation, location, latestGpsSpeedKmh, speed);

                    if (isArmed && !timerStarted)
                    {
                        gpsStartLocation ??= location;
                        var movedMeters = Location.CalculateDistance(gpsStartLocation, location, DistanceUnits.Kilometers) * 1000;
                        if (speed >= 3 || movedMeters >= 3)
                            StartTimer(location);
                    }

                    if (IsTiming) UpdatePerformanceData(location, speed);
                    latestLocation = location;
                    latestGpsSpeedKmh = speed;
                }
                await Task.Delay(1000, token);
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            MainThread.BeginInvokeOnMainThread(() => Status = $"GPS nem érhető el: {ex.Message}");
        }
    }

    private double CalculateSpeed(Location location, Location? lastLocation)
    {
        var speedMetersPerSecond = location.Speed ?? 0;
        if (speedMetersPerSecond <= 0.1 && lastLocation != null)
        {
            var elapsedSeconds = (location.Timestamp - lastLocation.Timestamp).TotalSeconds;
            if (elapsedSeconds > 0)
            {
                var distanceMeters = Location.CalculateDistance(lastLocation, location, DistanceUnits.Kilometers) * 1000;
                speedMetersPerSecond = distanceMeters / elapsedSeconds;
            }
        }

        return Math.Max(0, speedMetersPerSecond * 3.6);
    }

    private void UpdatePerformanceData(Location location, double speed)
    {
        var elapsed = timer.Elapsed.TotalSeconds;
        maxSpeed = Math.Max(maxSpeed, speed);
        speedSum += speed;
        speedSamples++;

        if (zeroTo50 == null && speed >= 50) zeroTo50 = elapsed;
        if (zeroTo100 == null && speed >= 100) zeroTo100 = elapsed;

        if (previousLocation != null)
            distanceMeters += Location.CalculateDistance(previousLocation, location, DistanceUnits.Kilometers) * 1000;
        previousLocation = location;
        if (time100Meters == null && distanceMeters >= 100) time100Meters = elapsed;
        if (time400Meters == null && distanceMeters >= 400) time400Meters = elapsed;
    }

    private void UpdateGpsGEstimates(Location previous, Location current, double previousSpeedKmh, double speedKmh)
    {
        var sampleSeconds = (current.Timestamp - previous.Timestamp).TotalSeconds;
        if (sampleSeconds <= 0.2 || sampleSeconds > 10) return;

        var speedChange = (speedKmh - previousSpeedKmh) / 3.6;
        var longitudinalG = speedChange / sampleSeconds / 9.80665;
        if (longitudinalG > 0.02) gpsAccelerationG = Math.Max(gpsAccelerationG, longitudinalG);
        if (longitudinalG < -0.02) gpsDecelerationG = Math.Max(gpsDecelerationG, -longitudinalG);

        var bearing = CalculateBearing(previous, current);
        if (previousGpsBearing.HasValue && (speedKmh + previousSpeedKmh) / 2 >= 10)
        {
            var changeDegrees = (bearing - previousGpsBearing.Value + 540) % 360 - 180;
            var averageSpeed = (speedKmh + previousSpeedKmh) / 7.2;
            var lateralG = averageSpeed * changeDegrees * Math.PI / 180 / sampleSeconds / 9.80665;
            if (lateralG > 0.02) gpsLateralRightG = Math.Max(gpsLateralRightG, lateralG);
            if (lateralG < -0.02) gpsLateralLeftG = Math.Max(gpsLateralLeftG, -lateralG);
        }
        previousGpsBearing = bearing;
    }

    private double CalculateBearing(Location start, Location end)
    {
        var startLatitude = start.Latitude * Math.PI / 180;
        var endLatitude = end.Latitude * Math.PI / 180;
        var longitudeDifference = (end.Longitude - start.Longitude) * Math.PI / 180;
        var y = Math.Sin(longitudeDifference) * Math.Cos(endLatitude);
        var x = Math.Cos(startLatitude) * Math.Sin(endLatitude)
            - Math.Sin(startLatitude) * Math.Cos(endLatitude) * Math.Cos(longitudeDifference);
        return (Math.Atan2(y, x) * 180 / Math.PI + 360) % 360;
    }

    private void StartTimer(Location? startLocation)
    {
        if (!isArmed || timerStarted) return;
        timerStarted = true;
        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (!isArmed) return;
            timer.Restart();
            IsTiming = true;
            previousLocation = startLocation ?? latestLocation;
            Status = "Mérés fut.";
            _ = UpdateClock();
        });
    }

    [RelayCommand]
    private async Task StopMeasurement()
    {
        if (!isArmed) return;
        var wasTiming = IsTiming;
        isArmed = false;
        timerStarted = false;
        IsTiming = false;
        timer.Stop();
        StopSensors();

        if (!wasTiming)
        {
            Status = "Mérés megszakítva.";
            ResetMeasurementValues();
            return;
        }

        var result = new Result
        {
            VehicleId = measuredVehicle!.Id,
            VehicleName = measuredVehicle.Name,
            VehicleType = measuredVehicle.Kind.ToString(),
            Date = DateTime.Now,
            DurationSeconds = timer.Elapsed.TotalSeconds,
            MaxSpeedKmh = maxSpeed,
            AverageSpeedKmh = speedSamples == 0 ? 0 : speedSum / speedSamples,
            MaxAccelerationG = Math.Max(maxAccelerationG, gpsAccelerationG),
            MaxDecelerationG = Math.Max(maxDecelerationG, gpsDecelerationG),
            MaxLateralLeftG = Math.Max(maxLateralLeftG, gpsLateralLeftG),
            MaxLateralRightG = Math.Max(maxLateralRightG, gpsLateralRightG),
            VehicleImagePath = measuredVehicle.ImagePath,
            ZeroTo50Seconds = zeroTo50,
            ZeroTo100Seconds = zeroTo100,
            Time100MetersSeconds = time100Meters,
            Time400MetersSeconds = time400Meters
        };

        try
        {
            await dataService.SaveResult(result);
            Status = "Eredmény elmentve.";
        }
        catch (Exception ex) { Status = $"Az eredményt nem sikerült menteni: {ex.Message}"; }

        ResetMeasurementValues();
    }

    private void ResetMeasurementValues()
    {
        timer.Reset();
        Clock = "00:00.000";
        CurrentSpeed = 0;
        movementReadings = speedSamples = 0;
        gravityInitialized = false;
        gravityX = gravityY = gravityZ = 0;
        distanceMeters = maxSpeed = speedSum = 0;
        maxAccelerationG = maxDecelerationG = maxLateralLeftG = maxLateralRightG = 0;
        gpsAccelerationG = gpsDecelerationG = gpsLateralLeftG = gpsLateralRightG = 0;
        latestGpsSpeedKmh = 0;
        previousGpsBearing = null;
        zeroTo50 = zeroTo100 = time100Meters = time400Meters = null;
        latestLocation = previousLocation = gpsStartLocation = null;
        measuredVehicle = null;
    }

    private void StopSensors()
    {
        gpsTokenSource?.Cancel();
        Accelerometer.Default.ReadingChanged -= OnAccelerometerChanged;
        if (Accelerometer.Default.IsMonitoring) Accelerometer.Default.Stop();
    }
}



