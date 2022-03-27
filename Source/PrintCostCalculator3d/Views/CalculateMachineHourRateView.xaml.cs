using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.ViewModels;
using System.Threading.Tasks;
using System.Windows.Controls;

namespace PrintCostCalculator3d.Views
{
    /// <summary>
    /// Interaktionslogik für CalculateMachineHourRateView.xaml
    /// </summary>
    public partial class CalculateMachineHourRateView : UserControl
    {
        #region ViewModel
        readonly CalculateMachineHourRateViewModel _viewModel = new(DialogCoordinator.Instance);
        #endregion

        #region Constructor
        public CalculateMachineHourRateView()
        {
            InitializeComponent();
            DataContext = _viewModel;
        }
        #endregion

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
