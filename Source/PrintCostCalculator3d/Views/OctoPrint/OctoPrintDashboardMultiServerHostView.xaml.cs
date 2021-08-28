using MahApps.Metro.Controls.Dialogs;
using System.Windows;
using System.Windows.Controls;
using PrintCostCalculator3d.ViewModels;

namespace PrintCostCalculator3d.Views
{
    /// <summary>
    /// Interaktionslogik für OctoPrintDashboardHostView.xaml
    /// </summary>
    public partial class OctoPrintDashboardMultiServerHostView : UserControl
    {
        readonly OctoPrintDashboardMultiServerHostViewModel _viewModel;
        public OctoPrintDashboardMultiServerHostView()
        {
            InitializeComponent(); _viewModel = new OctoPrintDashboardMultiServerHostViewModel(DialogCoordinator.Instance);
            DataContext = _viewModel;

            InterTabController.Partition = "OctoPrintMultiServerDashboard"; //ApplicationName.OctoPrintMultiServerDashboard.ToString();
        }


        void ContextMenu_Opened(object sender, RoutedEventArgs e)
        {
            if (sender is ContextMenu menu)
                menu.DataContext = _viewModel;
        }

        void ListBoxItem_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
            {

            }
        }

        public void AddTab(string host)
        {
            _viewModel.AddTab(host);
        }

        public void OnViewHide()
        {
            _viewModel.OnViewHide();
        }

        public void OnViewVisible()
        {
            _viewModel.OnViewVisible();
        }
    }
}
