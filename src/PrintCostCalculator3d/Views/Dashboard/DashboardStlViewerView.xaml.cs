using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.ViewModels.Dashboard;
using System.Threading.Tasks;
using System.Windows.Controls;
using PrintCostCalculator3d.Models;

namespace PrintCostCalculator3d.Views.Dashboard
{
    /// <summary>
    /// Interaktionslogik für DashboardStlViewerView.xaml
    /// </summary>
    public partial class DashboardStlViewerView : UserControl
    {
        #region ViewModel
        readonly DashboardStlViewerViewModel _viewModel;
        public DashboardTabContentType TabContentType { get; set; }
        #endregion


        //public DashboardStlViewerView(string Name = "")
        public DashboardStlViewerView(DashboardTabContentType Name)
        {
            InitializeComponent();
            TabContentType = Name;
            DataContext = _viewModel = new DashboardStlViewerViewModel(DialogCoordinator.Instance, Name);

        }
        public DashboardStlViewerView(DashboardTabContentType Name, Stl stlFile)
        {
            InitializeComponent();
            TabContentType = Name;
            DataContext = _viewModel = new DashboardStlViewerViewModel(DialogCoordinator.Instance, Name, stlFile);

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
