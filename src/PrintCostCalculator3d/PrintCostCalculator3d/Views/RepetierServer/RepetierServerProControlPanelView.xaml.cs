using AndreasReitberger;
using AndreasReitberger.API.Repetier;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.ViewModels;
using System.Threading.Tasks;
using System.Windows.Controls;

namespace PrintCostCalculator3d.Views
{
    /// <summary>
    /// Interaktionslogik für RepetierServerProControlPanelView.xaml
    /// </summary>
    public partial class RepetierServerProControlPanelView : UserControl
    {
        #region ViewModel
        readonly RepetierControlPanelViewModel _viewModel;
        #endregion

        public RepetierServerProControlPanelView(string printer, RepetierClient server)
        {
            InitializeComponent();
            DataContext = _viewModel = new RepetierControlPanelViewModel(DialogCoordinator.Instance, printer, server);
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
