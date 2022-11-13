using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.ViewModels;
using PrintCostCalculator3d.ViewModels.Dialogs;
using System.Windows.Controls;

namespace PrintCostCalculator3d.Views.Dialogs
{
    /// <summary>
    /// Interaktionslogik für CalculationResultDialogView.xaml
    /// </summary>
    public partial class CalculationResultDialogView : UserControl
    {
        public CalculationResultDialogView()
        {
            InitializeComponent();
            //UpdateRefrences();
        }

        void UpdateRefrences()
        {
            try
            {
                ((CalculationResultsDialogViewModel)DataContext).chart = this.costbreakdownChart;
            }
            catch
            {
            
            }
        }
    }
}
