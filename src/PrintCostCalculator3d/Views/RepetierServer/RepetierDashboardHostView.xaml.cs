using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.ViewModels;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace PrintCostCalculator3d.Views
{
    /// <summary>
    /// Interaktionslogik für RepetierDashboardHostView.xaml
    /// </summary>
    public partial class RepetierDashboardHostView : UserControl
    {
        readonly RepetierDashboardHostViewModel _viewModel;
        public RepetierDashboardHostView(string server)
        {
            InitializeComponent();
            _viewModel = new RepetierDashboardHostViewModel(DialogCoordinator.Instance, server);
            DataContext = _viewModel;

            InterTabController.Partition = ApplicationName.RepetierServerProDashboard.ToString();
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
        public void AddTab(string host)
        {
            _ = _viewModel.AddTab(host);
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
