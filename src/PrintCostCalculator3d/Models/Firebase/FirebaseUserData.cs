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
        List<Calculation3d> calculations = [];

        [ObservableProperty]
        List<Calculation3dProfile> calculationProfiles = [];

        [ObservableProperty]
        List<File3d> files = [];

        [ObservableProperty]
        List<HourlyMachineRate> hourlymachinerates = [];

        [ObservableProperty]
        List<Manufacturer> manufacturers = [];

        [ObservableProperty]
        List<Material3d> materials = [];

        [ObservableProperty]
        List<Material3dType> materialtypes = [];

        [ObservableProperty]
        List<Printer3d> printers = [];

        [ObservableProperty]
        List<Customer3d> customers = [];
        #endregion

        #region Overrides
        public override string ToString()
        {
            return JsonConvertHelper.ToSettingsString(this);
        }
        #endregion
    }
}
