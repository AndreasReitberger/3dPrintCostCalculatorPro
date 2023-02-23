using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.ViewModels.Templates;
using System.Windows.Controls;

namespace PrintCostCalculator3d.Templates
{
    /// <summary>
    /// Interaktionslogik für PrinterViewInfoTemplate.xaml
    /// </summary>
    public partial class PrinterViewInfoListTemplate : UserControl
    {
        readonly PrinterTemplateViewModel _viewModel = new(DialogCoordinator.Instance);
        public PrinterViewInfoListTemplate()
        {
            InitializeComponent();
            //DataContext = _viewModel;
        }
    }
}
