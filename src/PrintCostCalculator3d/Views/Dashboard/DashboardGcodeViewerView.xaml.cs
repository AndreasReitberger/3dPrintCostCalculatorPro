using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.ViewModels.Dashboard;
using System.Windows;
using System.Windows.Controls;

namespace PrintCostCalculator3d.Views.Dashboard
{
    /// <summary>
    /// Interaktionslogik für DashboardGcodeViewerView.xaml
    /// </summary>
    public partial class DashboardGcodeViewerView : UserControl
    {
        #region ViewModel
        readonly DashboardGcodeViewerViewModel _viewModel;

        public DashboardTabContentType TabContentType { get; set; }
        #endregion

        //public DashboardGcodeViewerView(string Name = "")
        public DashboardGcodeViewerView(DashboardTabContentType Name)
        {
            InitializeComponent();
            TabContentType = Name;
            DataContext = _viewModel = new DashboardGcodeViewerViewModel(DialogCoordinator.Instance, Name);
        }

        #region Methods
        void RefreshPreview(object sender, RoutedEventArgs e)
        {
            view2dGcode.Refresh();
            view3dGcode.Refresh();
        }

        public void CloseTab()
        {
            _viewModel.OnClose();
        }
        public void OnViewHide()
        {
            _viewModel.OnViewHide();
        }

        public void OnViewVisible()
        {
            DispatchManager.UpdateUIThreadSave(async () =>
            {
                await _viewModel.OnViewVisibleAsync();
            });
        }
        #endregion
    }
}
