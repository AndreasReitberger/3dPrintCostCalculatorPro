using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.ViewModels;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace PrintCostCalculator3d.Views
{
    /// <summary>
    /// Interaktionslogik für OctoPrintDashboardHostView.xaml
    /// </summary>
    public partial class RepetierDashboardMultiServerHostView : UserControl
    {
        readonly RepetierDashboardMultiServerHostViewModel _viewModel = new(DialogCoordinator.Instance);
        public RepetierDashboardMultiServerHostView()
        {
            InitializeComponent();
            DataContext = _viewModel;

            InterTabController.Partition = "RepetierServerMultiServerDashboard";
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
