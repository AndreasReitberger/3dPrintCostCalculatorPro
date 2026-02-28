
using PrintCostCalculator3d.ViewModels;
using System.Windows.Controls;
using MahApps.Metro.Controls.Dialogs;
using System.Threading.Tasks;

namespace PrintCostCalculator3d.Views
{
    public partial class SettingsLicenseView : UserControl
    {
        #region ViewModel

        readonly SettingsLicenseViewModel _viewModel = new(DialogCoordinator.Instance);

        #endregion

        public SettingsLicenseView()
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
