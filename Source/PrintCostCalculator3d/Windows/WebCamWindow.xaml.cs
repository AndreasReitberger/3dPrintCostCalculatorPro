using MahApps.Metro.Controls.Dialogs;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using PrintCostCalculator3d.ViewModels;

namespace PrintCostCalculator3d.Windows
{
    /// <summary>
    /// Interaktionslogik für WebCamWindow.xaml
    /// </summary>
    public partial class WebCamWindow
    {
        readonly WebCamViewModel _viewModel;

        public WebCamWindow(IList<string> uris)
        {
            InitializeComponent();
            _viewModel = new WebCamViewModel(DialogCoordinator.Instance, uris);
            DataContext = _viewModel;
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
