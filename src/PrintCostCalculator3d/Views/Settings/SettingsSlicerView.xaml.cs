using PrintCostCalculator3d.ViewModels;
using System.Windows.Controls;
using MahApps.Metro.Controls.Dialogs;
using System.Threading.Tasks;

namespace PrintCostCalculator3d.Views
{
    /// <summary>
    /// Interaktionslogik für SettingsSlicerView.xaml
    /// </summary>
    public partial class SettingsSlicerView : UserControl
    {
        readonly SettingsSlicerViewModel _viewModel = new(DialogCoordinator.Instance);

        public SettingsSlicerView()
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
