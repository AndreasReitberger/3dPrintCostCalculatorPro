using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.ViewModels.Templates;
using System.Windows.Controls;

namespace PrintCostCalculator3d.Templates
{
    /// <summary>
    /// Interaktionslogik für SupplierViewCardTemplate.xaml
    /// </summary>
    public partial class UpgradeProViewTemplate : UserControl
    {
        readonly UpgradeProTemplateViewModel _viewModel = new(DialogCoordinator.Instance);
        public UpgradeProViewTemplate()
        {
            InitializeComponent();
            DataContext = _viewModel;
        }
    }
}
