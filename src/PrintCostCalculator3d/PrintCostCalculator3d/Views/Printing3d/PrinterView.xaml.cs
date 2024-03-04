using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.ViewModels.Printing3d;
using System.Threading.Tasks;
using System.Windows.Controls;

namespace PrintCostCalculator3d.Views.Printing3d
{
    /// <summary>
    /// Interaktionslogik für _3dPrintingPrinterView.xaml
    /// </summary>
    public partial class PrinterView : UserControl
    {
        #region ViewModel
        readonly PrinterViewModel _viewModel = new(DialogCoordinator.Instance);
        #endregion

        public PrinterView()
        {
            InitializeComponent();
            DataContext = _viewModel;
        }

        #region Events
        void ContextMenu_Opened(object? sender, System.Windows.RoutedEventArgs e)
        {
            if (sender is ContextMenu menu)
                menu.DataContext = _viewModel;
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
