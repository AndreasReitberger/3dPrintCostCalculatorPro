using MahApps.Metro.Controls.Dialogs;
using System.Windows.Controls;
using PrintCostCalculator3d.ViewModels;
using System.Threading.Tasks;

namespace PrintCostCalculator3d.Views
{
    /// <summary>
    /// Interaktionslogik für SettingsEventLoggerView.xaml
    /// </summary>
    public partial class SettingsEventLoggerView : UserControl
    {
        readonly SettingsEventLoggerViewModel _viewModel = new(DialogCoordinator.Instance);
        public SettingsEventLoggerView()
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
