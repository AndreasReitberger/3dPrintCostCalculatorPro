using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.ViewModels;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace PrintCostCalculator3d.Views
{
    /// <summary>
    /// Interaktionslogik für SettingsExcelExporterView.xaml
    /// </summary>
    public partial class SettingsPdfExporterView : UserControl
    {
        readonly SettingsPdfExporterViewModel _viewModel = new(DialogCoordinator.Instance);

        public SettingsPdfExporterView()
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
