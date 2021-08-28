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
        public RepetierDashboardHostView()
        {
            InitializeComponent(); 
            _viewModel = new RepetierDashboardHostViewModel(DialogCoordinator.Instance);
            DataContext = _viewModel;

            InterTabController.Partition = ApplicationName.RepetierServerProDashboard.ToString();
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

        public async Task OnViewVisible()
        {
            await _viewModel.OnViewVisible();
        }
    }
}
