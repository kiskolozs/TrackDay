using TrackDay;
namespace TrackDay.Views;
public partial class ResultPage : ContentPage
{
    public ResultPage(ResultPageViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
        Appearing += async (sender, args) => await viewModel.LoadResults();
    }
}
