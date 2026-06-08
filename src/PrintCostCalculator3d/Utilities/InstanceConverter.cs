using AndreasReitberger.API.OctoPrint;
using AndreasReitberger.API.Repetier;
using AndreasReitberger.Print3d.SQLite.CustomerAdditions;
using AndreasReitberger.Print3d.SQLite.MaterialAdditions;
using AndreasReitberger.Print3d.SQLite.PrinterAdditions;
using log4net;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.ViewModels;
using PrintCostCalculator3d.ViewModels.Dialogs;
using System.Linq;
using Windows.Media.Protection.PlayReady;

namespace PrintCostCalculator3d.Utilities
{
    public static class InstanceConverter
    {
        #region Variables
        static readonly ILog logger = LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);
        #endregion

        #region Manufacturers
        public static Manufacturer GetManufacturerFromInstance(NewManufacturerViewModel instance)
        {
            Manufacturer temp = new();
            try
            {
                temp = new Manufacturer()
                {
                    Id = instance.Id,
                    Name = instance.Name,
                    DebitorNumber = instance.DebitorNumber,
                    IsActive = instance.IsActive,
                    Website = instance.ShopUri,
                    CountryCode = instance.CountryCode,
                };
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.DialogExceptionFormatedContent, exc.Message, exc.TargetSite));
                EventManager.Instance.LogError(exc);
            }
            return temp;
        }
        #endregion

        #region Supplier
        public static Supplier GetSupplierFromInstance(NewSupplierViewModel instance)
        {
            Supplier temp = new();
            try
            {
                temp = new Supplier()
                {
                    Id = instance.Id,
                    Name = instance.Name,
                    DebitorNumber = instance.DebitorNumber,
                    IsActive = instance.IsActive,
                    Website = instance.ShopUri,
                };
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.DialogExceptionFormatedContent, exc.Message, exc.TargetSite));
                EventManager.Instance.LogError(exc);
            }
            return temp;
        }
        #endregion

        #region Material
        public static Material3d GetMaterialFromInstance(NewMaterialDialogViewModel instance, Material3d material = null)
        {
            Material3d temp = material ?? new Material3d();
            try
            {
                temp.Id = instance.Id;
                temp.Name = instance.Name;
                temp.SKU = instance.SKU;
                temp.UnitPrice = instance.Price;
                temp.Unit = instance.Unit;
                temp.Uri = instance.LinkToReorder;
                temp.PackageSize = instance.PackageSize;
                //Supplier = instance.Supplier;
                temp.Manufacturer = instance.Manufacturer;
                temp.Density = instance.Density;
                temp.FactorLToKg = instance.FactorLiterToKg;
                temp.TypeOfMaterial = instance.TypeOfMaterial;
                temp.MaterialFamily = instance.MaterialFamily;
                temp.Attributes = [.. instance.Attributes];
                temp.SafetyDatasheet = instance.SafetyDatasheet;
                temp.TechnicalDatasheet = instance.TechnicalDatasheet;

                temp.ProcedureAttributes = [];
                if (temp.MaterialFamily == Material3dFamily.Powder)
                {
                    temp.ProcedureAttributes.Add(
                        new Material3dProcedureAttribute()
                        {
                            Family = instance.MaterialFamily,
                            //Procedure = Printer3dType.SLS,
                            Attribute = ProcedureAttribute.MaterialRefreshingRatio,
                            Value = instance.RefreshingRate,
                        });
                }

            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.DialogExceptionFormatedContent, exc.Message, exc.TargetSite));
                EventManager.Instance.LogError(exc);
            }
            return temp;
        }

        public static Material3dType GetMaterialTypeFromInstance(NewMaterialTypeDialogViewModel instance, Material3dType materialType = null)
        {
            Material3dType temp = materialType ?? new Material3dType();
            try
            {
                temp.Id = instance.Id;
                temp.Material = instance.Material;
                temp.Family = instance.MaterialFamily;
                temp.Polymer = instance.Polymer;
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.DialogExceptionFormatedContent, exc.Message, exc.TargetSite));
                EventManager.Instance.LogError(exc);
            }
            return temp;
        }
        #endregion

        #region Printer
        public static Printer3d GetPrinterFromInstance(NewPrinterDialogViewModel instance, Printer3d printer = null)
        {
            Printer3d temp = printer ?? new();
            try
            {
                temp.Id = instance.Id;
                temp.Price = instance.Price;
                temp.Type = instance.Type;
                //temp.Supplier = instance.Supplier;
                temp.Manufacturer = instance.Manufacturer;
                temp.MaterialType = instance.MaterialFamily;
                temp.Model = instance.Model;
                temp.UseFixedMachineHourRating = false;
                temp.HourlyMachineRate = temp.UseFixedMachineHourRating
                    ? new HourlyMachineRate()
                    {
                        PrinterId = instance.Id,
                        FixMachineHourRate = instance.MachineHourRate,
                    }
                    : instance.MachineHourRateCalculation;
                temp.Width = instance.Width;
                temp.Depth = instance.Depth;
                temp.Height = instance.Height;
                temp.PowerConsumption = instance.PowerConsumption;
                temp.Uri = instance.LinkToReorder;
                temp.Attributes = [.. instance.Attributes];
                // Not implemented yet
                temp.Maintenances = [];
                temp.SlicerConfig = instance.SlicerConfig ?? new Printer3dSlicerConfig()
                {
                    AMax_e = instance.AMax_e,
                    AMax_xy = instance.AMax_xy,
                    AMax_z = instance.AMax_z,
                    AMax_eExtrude = instance.AMax_eExtrude,
                    AMax_eRetract = instance.AMax_eRetract,
                    PrintDurationCorrection = instance.PrintDurationCorrection,
                };
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.DialogExceptionFormatedContent, exc.Message, exc.TargetSite));
                EventManager.Instance.LogError(exc);
            }
            return temp;
        }
        public static Maintenance3d GetPrinterMaintenanceFromInstance(MaintainPrinterDialogViewModel instance, Maintenance3d maintenance = null)
        {
            Maintenance3d temp = maintenance ?? new();
            try
            {
                temp.Id = instance.Id;
                temp.Date = instance.DateTime;
                temp.Duration = instance.Duration;
                temp.Description = instance.Description;
                temp.Category = instance.Category;
                temp.AdditionalCosts = instance.AdditionalCosts;
                temp.Spareparts = instance.Spareparts?.ToList();
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.DialogExceptionFormatedContent, exc.Message, exc.TargetSite));
                EventManager.Instance.LogError(exc);
            }
            return temp;
        }
        #endregion

        #region Customer
        public static Customer3d GetCustomerFromInstance(NewCustomerDialogViewModel instance, Customer3d Customer = null)
        {
            Customer3d temp = Customer ?? new();
            try
            {
                temp.Id = instance.Id;
                temp.CustomerId = instance.CustomerId;
                temp.IsCompany = instance.IsCompany;
                temp.Salutation = instance.Salutation;
                temp.Name = instance.Name;
                temp.LastName = instance.LastName;
                temp.VAT = instance.VAT;
                temp.ContactPerson = instance.ContactPerson;
                temp.Addresses = instance.Addresses;
                temp.EmailAddresses = instance.EmailAddresses;
                temp.PhoneNumbers = instance.PhoneNumbers;
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.DialogExceptionFormatedContent, exc.Message, exc.TargetSite));
                EventManager.Instance.LogError(exc);
            }
            return temp;
        }
        #endregion

        #region Address
        public static Address GetAddressFromInstance(NewAddressDialogViewModel instance, Address address = null)
        {
            Address temp = address ?? new();
            try
            {
                temp.Id = instance.Id;
                temp.Supplement = instance.Supplement;
                temp.Street = instance.Street;
                temp.City = instance.City;
                temp.Zip = instance.Zip;
                temp.CountryCode = instance.CountryCode;
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.DialogExceptionFormatedContent, exc.Message, exc.TargetSite));
                EventManager.Instance.LogError(exc);
            }
            return temp;
        }
        #endregion

        #region Workstep
        public static Workstep GetWorkstepFromInstance(NewWorkstepDialogViewModel instance, Workstep workstep = null)
        {
            Workstep temp = workstep ?? new Workstep();
            try
            {
                temp.Id = instance.Id;
                temp.Name = instance.Name;
                temp.Price = instance.Amount;
                temp.CalculationType = instance.CalculationType;
                temp.Type = instance.Type;
                temp.Category = instance.Category;
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.DialogExceptionFormatedContent, exc.Message, exc.TargetSite));
                EventManager.Instance.LogError(exc);
            }
            return temp;
        }
        #endregion

        #region HourlyMachineRate
        public static HourlyMachineRate GetMachineHourRateFromInstance(NewHourlyMachineRateViewModel instance)
        {
            HourlyMachineRate temp = new();
            try
            {
                temp = new HourlyMachineRate()
                {
                    Id = instance.Id,
                    Name = instance.Name,
                    PerYear = instance.IsPerYear,
                    MachineHours = instance.MachineHours,
                    ReplacementCosts = instance.ReplacementCosts,
                    UsefulLifeYears = instance.UsefulLifeYears,
                    InterestRate = instance.InterestRate,
                    MaintenanceCosts = instance.MaintenanceCosts,
                    LocationCosts = instance.LocationCosts,
                    EnergyCosts = instance.EnergyCosts,
                    AdditionalCosts = instance.AdditionalCosts,
                    MaintenanceCostsVariable = instance.MaintenanceCostsVariable,
                    EnergyCostsVariable = instance.EnergyCostsVariable,
                    AdditionalCostsVariable = instance.AdditionalCostsVariable,
                };
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.DialogExceptionFormatedContent, exc.Message, exc.TargetSite));
                EventManager.Instance.LogError(exc);
            }
            return temp;
        }
        #endregion

        #region CustomAddition
        public static CustomAddition GetCustomAdditionFromInstance(NewCustomAdditionDialogViewModel instance)
        {
            CustomAddition temp = new();
            try
            {
                temp = new CustomAddition()
                {
                    Name = instance.Name,
                    Order = instance.Order,
                    Percentage = instance.Percentage,
                    CalculationType = instance.CalculationType,
                };
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.DialogExceptionFormatedContent, exc.Message, exc.TargetSite));
                EventManager.Instance.LogError(exc);
            }
            return temp;
        }
        #endregion

        #region File
        public static File3d GetFileFromInstance(NewManualPrintJobInfoDialogViewModel instance)
        {
            File3d temp = new();
            try
            {
                double volume = -1;
                ModelWeight weight = null;
                if (instance.UseVolumeForCalculation)
                {
                    volume = instance.Volume;
                }
                else
                {
                    weight = new ModelWeight()
                    {
                        Weight = instance.Weight,
                        Unit = instance.Unit
                    };
                }

                temp = new File3d()
                {
                    Name = instance.Name,
                    FileName = instance.Name,
                    Volume = volume,
                    Weight = weight,
                    PrintTime = instance.Duration,
                    Quantity = instance.Quantity,

                    //MultiplyPrintTimeWithQuantity = instance.Mu,
                };
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.DialogExceptionFormatedContent, exc.Message, exc.TargetSite));
                EventManager.Instance.LogError(exc);
            }
            return temp;
        }
        #endregion

        #region PrintServers
        public static OctoPrintClient GetServerFromInstance(OctoPrintNewServerDialogViewModel instance, OctoPrintClient? server = null)
        {
            OctoPrintClient temp = server ?? new();
            try
            {
                string host = $"{(instance.SSL ? "https://" : "http://")}{instance.Address}:{instance.Port}";
                string ws = $"{(instance.SSL ? "wss://" : "ws://")}{instance.Address}:{instance.Port}/sockjs/websocket";
                temp = new OctoPrintClient.OctoPrintConnectionBuilder()
                    .WithServerAddress(host)                 
                    .WithApiKey(instance.API)
                    .WithWebSocket(ws)
                    .WithTimeout(100)
                    .Build();
                temp.Id = instance.Id;
                temp.ServerName = instance.ServerName;
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.DialogExceptionFormatedContent, exc.Message, exc.TargetSite));
                EventManager.Instance.LogError(exc);
            }
            return temp;
        }

        public static RepetierClient GetServerFromInstance(RepetierServerProNewServerDialogViewModel instance, RepetierClient? server = null)
        {
            RepetierClient temp = server ?? new RepetierClient();
            try
            {
                string host = $"{(instance.SSL ? "https://" : "http://")}{instance.Address}:{instance.Port}";
                string ws = $"{(instance.SSL ? "wss://" : "ws://")}{instance.Address}:{instance.Port}/socket";
                temp = new RepetierClient.RepetierConnectionBuilder()
                    .WithServerAddress(host)
                    .WithApiKey(instance.API)
                    .WithWebSocket(ws)
                    .WithTimeout(100)
                    .Build();
                temp.Id = instance.Id;
                temp.ServerName = instance.ServerName;
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.DialogExceptionFormatedContent, exc.Message, exc.TargetSite));
                EventManager.Instance.LogError(exc);
            }
            return temp;
        }

        #endregion
    }
}
