using MahApps.Metro.Controls.Dialogs;
using System.Windows;
using System.Windows.Controls;
using PrintCostCalculator3d.ViewModels;
using System.Threading.Tasks;

namespace PrintCostCalculator3d.Views
{
    /// <summary>
    /// Interaktionslogik für OctoPrintDashboardHostView.xaml
    /// </summary>
    public partial class OctoPrintDashboardHostView : UserControl
    {
        readonly OctoPrintDashboardHostViewModel _viewModel;
        public OctoPrintDashboardHostView(string server)
        {
            InitializeComponent();
            _viewModel = new OctoPrintDashboardHostViewModel(DialogCoordinator.Instance, server);
            DataContext = _viewModel;

            InterTabController.Partition = ApplicationName.OctoPrintDashboard.ToString();
        }


        void ContextMenu_Opened(object? sender, RoutedEventArgs e)
        {
            if (sender is ContextMenu menu)
                menu.DataContext = _viewModel;
        }

        void ListBoxItem_MouseDoubleClick(object? sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
            {

            }
        }
        public void CloseTab()
        {
            _viewModel.OnClose();
        }
        //public void AddTab(string host)
        public async Task AddTab(string host)
        {
            await _viewModel.AddTab(host);
        }

        public void OnViewHide()
        {
            _viewModel.OnViewHide();
        }

        public async Task OnViewVisibleAsync()
        {
            await _viewModel.OnViewVisibleAsync();
        }
    }
}
