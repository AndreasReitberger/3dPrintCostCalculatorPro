using AndreasReitberger;
using log4net;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.ViewModels;
using System.Threading.Tasks;
using System.Windows.Controls;

namespace PrintCostCalculator3d.Views
{
    /// <summary>
    /// Interaktionslogik für OctoPrintControlPanelView.xaml
    /// </summary>
    public partial class OctoPrintControlPanelView : UserControl
    {
        #region ViewModel
        readonly OctoPrintControlPanelViewModel _viewModel;
        #endregion

        public OctoPrintControlPanelView(string printer, OctoPrintServer server)
        {
            InitializeComponent();
            DataContext = _viewModel = new OctoPrintControlPanelViewModel(DialogCoordinator.Instance, printer, server);
        }

        #region Methods
        public void CloseTab()
        {
            _viewModel.OnClose();
        }
        public void OnViewHide()
        {
            _viewModel.OnViewHide();
        }

        public async Task OnViewVisibleAsync()
        {
            await _viewModel.OnViewVisibleAsync();
        }
        #endregion
    }
}
