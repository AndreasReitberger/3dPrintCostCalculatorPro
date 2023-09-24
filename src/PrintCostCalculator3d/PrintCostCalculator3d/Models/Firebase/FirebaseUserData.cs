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
        List<Calculation3d> calculations = new();

        [ObservableProperty]
        List<Calculation3dProfile> calculationProfiles = new();

        [ObservableProperty]
        List<File3d> files = new();

        [ObservableProperty]
        List<HourlyMachineRate> hourlymachinerates = new();

        [ObservableProperty]
        List<Manufacturer> manufacturers = new();

        [ObservableProperty]
        List<Material3d> materials = new();

        [ObservableProperty]
        List<Material3dType> materialtypes = new();

        [ObservableProperty]
        List<Printer3d> printers = new();

        [ObservableProperty]
        List<Customer3d> customers = new();
        #endregion

        #region Overrides
        public override string ToString()
        {
            return JsonConvertHelper.ToSettingsString(this);
        }
        #endregion
    }
}
