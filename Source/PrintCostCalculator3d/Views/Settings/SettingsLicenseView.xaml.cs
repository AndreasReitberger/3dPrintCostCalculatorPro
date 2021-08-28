using PrintCostCalculator3d.ViewModels;
using System.Windows.Controls;
using MahApps.Metro.Controls.Dialogs;

namespace PrintCostCalculator3d.Views
{
    /// <summary>
    /// Interaktionslogik für SettingsLicenseView.xaml
    /// </summary>
    public partial class SettingsLicenseView : UserControl
    {
        #region ViewModel
        readonly SettingsLicenseViewModel _viewModel = new SettingsLicenseViewModel(DialogCoordinator.Instance);
        #endregion

        public SettingsLicenseView()
        {
            InitializeComponent();
            DataContext = _viewModel;
        }
    }
}
