using AndreasReitberger.Parser.Gcode;
using PrintCostCalculator3d.Models;
using PrintCostCalculator3d.Utilities;
using System.ComponentModel;
using System.Windows.Data;

namespace PrintCostCalculator3d.ViewModels.Dashboard
{
    public partial class DashboardCalculatorViewModel
    {
        #region Search
        [ObservableProperty]
        public partial string SearchPrinter { get; set; } = string.Empty;
        partial void OnSearchPrinterChanged(string value)
        {
            ICollectionView view = CollectionViewSource.GetDefaultView(PrinterViews);
            view.Filter = TextSearchFilter.CreateTokenFilter<PrinterViewInfo>(
                value, printer => printer.Name, printer => printer.Printer?.Manufacturer?.Name);
        }

        [ObservableProperty]
        public partial string SearchOffer { get; set; } = string.Empty;
        partial void OnSearchOfferChanged(string value)
        {
            ICollectionView view = CollectionViewSource.GetDefaultView(CalculationViews);
            view.Filter = TextSearchFilter.CreateTokenFilter<CalculationViewInfo>(
                value, calculation => calculation.Name, calculation => calculation.Calculation?.Name);
        }

        [ObservableProperty]
        public partial string SearchMaterial { get; set; } = string.Empty;
        partial void OnSearchMaterialChanged(string value)
        {
            ICollectionView view = CollectionViewSource.GetDefaultView(MaterialViews);
            view.Filter = TextSearchFilter.CreateTokenFilter<MaterialViewInfo>(
                value, material => material.Name, material => material.Material?.SKU, includeSecondaryForSingleTerm: true);
        }

        [ObservableProperty]
        public partial string SearchWorksteps { get; set; } = string.Empty;
        partial void OnSearchWorkstepsChanged(string value)
        {
            ICollectionView view = CollectionViewSource.GetDefaultView(WorkstepViews);
            view.Filter = TextSearchFilter.CreateTokenFilter<WorkstepViewInfo>(
                value, workstep => workstep.Name, workstep => workstep.Workstep?.Category?.Name);
        }

        [ObservableProperty]
        public partial string SearchStlFiles { get; set; } = string.Empty;
        partial void OnSearchStlFilesChanged(string value)
        {
            ICollectionView view = CollectionViewSource.GetDefaultView(StlFiles);
            view.Filter = TextSearchFilter.CreateFileFilter<Stl>(
                value, file => file.FileName, file => file.StlFilePath);
        }

        [ObservableProperty]
        public partial string SearchGCodeFiles { get; set; } = string.Empty;
        partial void OnSearchGCodeFilesChanged(string value)
        {
            ICollectionView view = CollectionViewSource.GetDefaultView(Gcodes);
            view.Filter = TextSearchFilter.CreateFileFilter<Gcode>(
                value, file => file.FileName, file => file.FilePath);
        }

        #endregion
    }
}
