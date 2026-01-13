using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.ViewModels;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace PrintCostCalculator3d.Views
{
    /// <summary>
    /// Interaktionslogik für SettingsExcelExporterView.xaml
    /// </summary>
    public partial class SettingsExcelExporterView : UserControl
    {
        readonly SettingsExcelExporterViewModel _viewModel = new(DialogCoordinator.Instance);

        public SettingsExcelExporterView()
        {
            InitializeComponent();
            DataContext = _viewModel;
        }

        public void OnViewHide()
        {
            _viewModel?.OnViewHide();
        }

        public async Task OnViewVisibleAsync()
        {
            await _viewModel?.OnViewVisibleAsync();
        }

        void TextBoxLocation_Drop(object? sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(DataFormats.FileDrop))
                return;

            string[]? files = (string[])e.Data.GetData(DataFormats.FileDrop);

            if (files is not null)
                _viewModel.SetLocationPathFromDragDrop(files[0]);
        }

        void TextBoxLocation_PreviewDragOver(object? sender, DragEventArgs e)
        {
            e.Effects = DragDropEffects.Copy;
            e.Handled = true;
        }
    }
}
