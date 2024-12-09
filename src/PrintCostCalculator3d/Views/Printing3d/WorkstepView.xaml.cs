using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.ViewModels.Printing3d;
using System.Threading.Tasks;
using System.Windows.Controls;

namespace PrintCostCalculator3d.Views.Printing3d
{
    /// <summary>
    /// Interaktionslogik für _3dPrintingWorkstepView.xaml
    /// </summary>
    public partial class WorkstepView : UserControl
    {
        #region ViewModel
        readonly WorkstepViewModel _viewModel = new(DialogCoordinator.Instance);
        #endregion

        public WorkstepView()
        {
            InitializeComponent();
            DataContext = _viewModel;
        }

        #region Methods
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
