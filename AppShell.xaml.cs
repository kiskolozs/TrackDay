namespace TrackDay;
public partial class AppShell : Shell
{
    public AppShell(TrackDayDataService data)
    {
        InitializeComponent();
        FlyoutBehavior = FlyoutBehavior.Flyout;
        Items.Add(CreateMenuItem("Főoldal", () => new MainPage(new MainPageViewModel(data))));
        Items.Add(CreateMenuItem("Járművek", () => new Views.VehiclesPage(new VehiclesPageViewModel(data))));
        Items.Add(CreateMenuItem("Eredmények", () => new Views.ResultPage(new ResultPageViewModel(data))));
    }

    private static FlyoutItem CreateMenuItem(string title, Func<Page> createPage)
    {
        var item = new FlyoutItem { Title = title };
        item.Items.Add(new ShellContent { Title = title, ContentTemplate = new DataTemplate(createPage) });
        return item;
    }
}




