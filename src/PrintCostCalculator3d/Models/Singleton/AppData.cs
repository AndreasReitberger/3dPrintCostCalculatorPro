using AndreasReitberger.Print3d.SQLite.MaterialAdditions;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace PrintCostCalculator3d.Models.Singleton
{
    /// <summary>
    /// Holds the data from the database, so that the queries are reduced and data only gets loaded if needed.
    /// </summary>
    public static class AppData
    {
        #region Properties
        public static DateTime? LastRefresh { get; set; }
        public static bool DataChanged { get; set; } = false;
        public static bool PrintersChanged { get; set; } = false;
        public static bool MaterialsChanged { get; set; } = false;
        public static bool CustomersChanged { get; set; } = false;
        public static bool WorkstepsChanged { get; set; } = false;
        public static bool WorkstepCategoriesChanged { get; set; } = false;
        public static bool HourlyMachineRatesChanged { get; set; } = false;
        public static bool FilesChanged { get; set; } = false;

        #endregion

        #region Collections
        public static List<Calculation3dEnhanced> Calculations { get; set; } = [];
        public static List<Printer3d> Printers { get; set; } = [];
        public static List<Material3d> Materials { get; set; } = [];
        public static List<Material3dType> MaterialTypes { get; set; } = [];
        public static List<Customer3d> Customers { get; set; } = [];
        public static List<Workstep> Worksteps { get; set; } = [];
        public static List<WorkstepCategory> WorkstepCategories { get; set; } = [];
        public static List<HourlyMachineRate> HourlyMachineRates { get; set; } = [];
        public static List<File3d> Files { get; set; } = [];
        public static List<Manufacturer> Manufacturers { get; set; } = [];
        public static List<Calculation3dProfile> CalculationProfiles { get; set; } = [];
        public static List<Item3d> Items { get; set; } = [];

        // Presets
        public static ObservableCollection<Printer3d> DefaultPrinters { get; set; } = [];
        public static ObservableCollection<Material3d> DefaultMaterials { get; set; } = [];
        public static ObservableCollection<Material3dType> DefaultMaterialTypes { get; set; } = [];
        public static ObservableCollection<Manufacturer> DefaultManufacturers { get; set; } = [];
        #endregion
    }
}
