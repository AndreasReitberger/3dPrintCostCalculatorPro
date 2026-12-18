using AndreasReitberger.Parser.Gcode;
using PrintCostCalculator3d.Models;
using PrintCostCalculator3d.Utilities;
using System.ComponentModel;
using System.Windows.Data;

namespace PrintCostCalculator3d.ViewModels
{
    public partial class DashboardHostViewModel
    {
        #region Search

        [ObservableProperty]
        public partial string SearchCalculation { get; set; } = string.Empty;

        partial void OnSearchCalculationChanged(string value)
        {
            ICollectionView view = CollectionViewSource.GetDefaultView(CalculationViews);
            view.Filter = TextSearchFilter.CreateTokenFilter<CalculationViewInfo>(
                value, calculation => calculation.Name, calculation => calculation.Calculation?.Name);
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
