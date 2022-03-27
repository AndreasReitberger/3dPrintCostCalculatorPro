using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.ViewModels;
using System.Threading.Tasks;
using System.Windows.Controls;

namespace PrintCostCalculator3d.Views
{
    /// <summary>
    /// Interaktionslogik für SettingsPrintersView.xaml
    /// </summary>
    public partial class SettingsPrintersView : UserControl
    {
        readonly SettingsPrintersViewModel _viewModel = new(DialogCoordinator.Instance);

        public SettingsPrintersView()
        {
            InitializeComponent();
            DataContext = _viewModel;
        }

        public void OnViewHide()
        {
            _viewModel?.OnViewHide();
        }

        public async Task OnViewVisibleAsync()
        {
            await _viewModel?.OnViewVisibleAsync();
        }
    }
}
