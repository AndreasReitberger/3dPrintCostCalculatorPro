//Additional
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.ViewModels.Printing3d;
using System.Threading.Tasks;
using System.Windows.Controls;

namespace PrintCostCalculator3d.Views.Printing3d
{
    /// <summary>
    /// Interaktionslogik für _3dPrintingMaterialView.xaml
    /// </summary>
    public partial class MaterialView : UserControl
    {
        #region ViewModel
        readonly MaterialViewModel _viewModel = new(DialogCoordinator.Instance);
        #endregion

        public MaterialView()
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
