using TrackDay;
namespace TrackDay.Views;
public partial class VehiclesPage : ContentPage
{
    public VehiclesPage(VehiclesPageViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
        KindPicker.ItemsSource = Enum.GetValues<VehicleKind>();
        Appearing += async (sender, args) => await viewModel.LoadVehicles();
    }
}
