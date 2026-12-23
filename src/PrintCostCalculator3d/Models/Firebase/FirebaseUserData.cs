using CommunityToolkit.Mvvm.ComponentModel;
using Newtonsoft.Json;
using System.Collections.Generic;
using AndreasReitberger.Print3d.SQLite.MaterialAdditions;

namespace PrintCostCalculator3d.Models.Firebase
{
    public partial class FirebaseUserData : ObservableObject
    {
        #region Properties
        [ObservableProperty]
        public partial List<Calculation3dEnhanced> Calculations { get; set; } = [];

        [ObservableProperty]
        public partial List<Calculation3dProfile> CalculationProfiles { get; set; } = [];

        [ObservableProperty]
        public partial List<File3d> Files { get; set; } = [];

        [ObservableProperty]
        public partial List<HourlyMachineRate> Hourlymachinerates { get; set; } = [];

        [ObservableProperty]
        public partial List<Manufacturer> Manufacturers { get; set; } = [];

        [ObservableProperty]
        public partial List<Material3d> Materials { get; set; } = [];

        [ObservableProperty]
        public partial List<Material3dType> Materialtypes { get; set; } = [];

        [ObservableProperty]
        public partial List<Printer3d> Printers { get; set; } = [];

        [ObservableProperty]
        public partial List<Customer3d> Customers { get; set; } = [];
        #endregion

        #region Overrides
        public override string ToString()
        {
            return JsonConvertHelper.ToSettingsString(this);
        }
        #endregion
    }
}
