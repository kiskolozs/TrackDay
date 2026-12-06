namespace TrackDay;
public partial class App : Application
{
    public App(TrackDayDataService service)
    {
        InitializeComponent();
        MainPage = new AppShell(service);
    }
}
