using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.ObjectModel;

namespace TrackDay;

public partial class ResultPageViewModel : ObservableObject
{
    private TrackDayDataService dataService;
    public ObservableCollection<Result> Results { get; } = new();
    public ResultPageViewModel(TrackDayDataService service) => dataService = service;

    public async Task LoadResults()
    {
        Results.Clear();
        foreach (var result in await dataService.GetResults()) Results.Add(result);
    }
}

