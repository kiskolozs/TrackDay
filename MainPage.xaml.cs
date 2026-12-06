namespace TrackDay;
public partial class MainPage : ContentPage
{
    public MainPage(MainPageViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
        Appearing += async (sender, args) => await viewModel.LoadVehicles();
    }
}
