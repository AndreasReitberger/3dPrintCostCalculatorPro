using System.Threading.Tasks;
using System.Windows.Controls;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.ViewModels;

namespace PrintCostCalculator3d.Views
{
    /// <summary>
    /// Interaktionslogik für SettingsUpdateView.xaml
    /// </summary>
    public partial class SettingsUpdateView : UserControl
    {
        readonly SettingsUpdateViewModel _viewModel = new(DialogCoordinator.Instance);
        public SettingsUpdateView()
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
