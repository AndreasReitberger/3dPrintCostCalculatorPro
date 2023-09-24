using AndreasReitberger.Print3d.SQLite.MaterialAdditions;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Database.Settings;
using PrintCostCalculator3d.Models.Dispatch;
using PrintCostCalculator3d.Models.Files;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    [Obsolete("Migration should be done for most clients, so remove this in later release")]
    public class DatabaseMigrationDialogViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties
        bool _migrationDone = false;
        public bool MigrationDone
        {
            get => _migrationDone;
            set
            {
                if (value == _migrationDone)
                    return;

                _migrationDone = value;
                OnPropertyChanged();
            }
        }
        bool _preperationDone = false;
        public bool PreperationDone
        {
            get => _preperationDone;
            set
            {
                if (value == _preperationDone)
                    return;

                _preperationDone = value;
                OnPropertyChanged();
            }
        }

        #region Migration

        List<DatabaseSettingsKeyValuePair> _settingsPairs = new();
        public List<DatabaseSettingsKeyValuePair> SettingsPairs
        {
            get => _settingsPairs;
            set
            {
                if (value == _settingsPairs)
                    return;

                _settingsPairs = value;
                OnPropertyChanged();
            }
        }

        int _settingKeysFound = 0;
        public int SettingKeysFound
        {
            get => _settingKeysFound;
            set
            {
                if (value == _settingKeysFound)
                    return;

                _settingKeysFound = value;
                OnPropertyChanged();
            }
        }

        Dictionary<ApplicationSettingsKey, object> _collections = new();
        public Dictionary<ApplicationSettingsKey, object> Collections
        {
            get => _collections;
            set
            {
                if (value == _collections)
                    return;

                _collections = value;
                OnPropertyChanged();
            }
        }

        Dictionary<string, object> _tables = new();
        public Dictionary<string, object> Tables
        {
            get => _tables;
            set
            {
                if (value == _tables)
                    return;

                _tables = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #endregion

        #region Constructor, LoadSettings
        public DatabaseMigrationDialogViewModel(
            Action<DatabaseMigrationDialogViewModel> saveCommand,
            Action<DatabaseMigrationDialogViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator
            )
        {
            SaveCommand = new RelayCommand(p => saveCommand(this), p => SaveCommand_CanExecute());
            CancelCommand = new RelayCommand(p => cancelHandler(this), p => CancelCommand_CanExecute());
            _dialogCoordinator = dialogCoordinator;

            IsLoading = true;
            LoadSettings();
            IsLoading = false;

            Task.Run(async () => await OnDialogVisibleAsync());
        }

        void LoadSettings()
        {

        }
        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
        }
        #endregion

        #region Commands & Actions
        public ICommand SaveCommand { get; set; }
        bool SaveCommand_CanExecute()
        {
            // Do nothing if no Pro license was found
            //var t = !string.IsNullOrEmpty(Name) && (IsCompany || !string.IsNullOrEmpty(LastName));
            return MigrationDone;
        }
        public ICommand CancelCommand { get; }
        bool CancelCommand_CanExecute()
        {
            // Do nothing if no Pro license was found
            //var t = !string.IsNullOrEmpty(Name) && (IsCompany || !string.IsNullOrEmpty(LastName));
            return !IsBusy && !MigrationDone;
        }

        #region Migration

#if SettingsManager
        public ICommand PreparteMigrationCommand => new RelayCommand(async (p) => await PrepareMigrationAction());
        [Obsolete("Migration should be done for most clients, so remove this in later release")]
        async Task PrepareMigrationAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++ );
                await Task.Run(async () =>
                {
                    List<DatabaseSettingsKeyValuePair> settingsPairs = DatabaseHandler.Instance.MigrateSettings(SettingsManager.Current);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            SettingsPairs = settingsPairs;
                            SettingKeysFound = settingsPairs?.Count ?? 0;

                            // Keep order for tables!
                            Tables.Add(Strings.Manufacturers, SettingsManager.Current.Manufacturers.ToList());
                            Tables.Add(Strings.Suppliers, SettingsManager.Current.Suppliers.ToList());

                            Tables.Add(Strings.HourlyMachineRates, SettingsManager.Current.HourlyMachineRates.ToList());
                            Tables.Add(Strings.Printers, SettingsManager.Current.Printers.ToList());
                            Tables.Add(Strings.MaterialTypes, SettingsManager.Current.MaterialTypes.ToList());
                            Tables.Add(Strings.Materials, SettingsManager.Current.PrinterMaterials.ToList());

                            Tables.Add(Strings.WorkstepCategories, SettingsManager.Current.WorkstepCategories.ToList());
                            Tables.Add(Strings.Worksteps, SettingsManager.Current.Worksteps.ToList());

                            Collections.Add(ApplicationSettingsKey.General_ApplicationList, ApplicationViewManager.GetList());

                            Collections.Add(ApplicationSettingsKey.Calculation_DefaultPrintersLib, SettingsManager.Current.Calculation_DefaultPrintersLib.ToList());
                            Collections.Add(ApplicationSettingsKey.Calculation_DefaultMaterialsLib, SettingsManager.Current.Calculation_DefaultMaterialsLib.ToList());
                            Collections.Add(ApplicationSettingsKey.Calculation_DefaultWorkstepsLib, SettingsManager.Current.Calculation_DefaultWorkstepsLib.ToList());
                            
                            Collections.Add(ApplicationSettingsKey.Material_DefaultAttributes, SettingsManager.Current.MaterialAttributes.ToList());
                            
                            Collections.Add(ApplicationSettingsKey.OctoPrint_Servers, SettingsManager.Current.OctoPrintServers.ToList());
                            Collections.Add(ApplicationSettingsKey.RepetierServerPro_Servers, SettingsManager.Current.RepetierServerProServers.ToList());
                            
                            Collections.Add(ApplicationSettingsKey.GcodeParser_PrinterConfigs, SettingsManager.Current.GcodeParser_PrinterConfigs.ToList());
                            Collections.Add(ApplicationSettingsKey.Slicer_Slicers, SettingsManager.Current.Slicer_Slicers.ToList());                           

                            PreperationDone = true;
                        }
                        catch (Exception exc)
                        {
                            LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                        }
                    });
                });
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                _ = await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogExceptionHeadline,
                    string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                    );
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter-- );
        }

        public ICommand MigrateDatabaseCommand => new RelayCommand(async (p) => await MigrateDatabaseAction(), p => MigrateDatabaseCommand_CanExecute());
        bool MigrateDatabaseCommand_CanExecute()
        {
            // Do nothing if no Pro license was found
            //var t = !string.IsNullOrEmpty(Name) && (IsCompany || !string.IsNullOrEmpty(LastName));
            return PreperationDone;
        }
        [Obsolete("Migration should be done for most clients, so remove this in later release")]
        async Task MigrateDatabaseAction()
        {
            try
            {
                // Backup current settings
                //bool cancel = false;
                string backupSettings = string.Empty;
                backupSettings = FileManager.BrowseFolder();
                if (string.IsNullOrEmpty(backupSettings))
                {
                    var confirmed = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogBackupFailedOrCancelledHeadline,
                        Strings.DialogBackupFailedOrCancelledContent,
                        MessageDialogStyle.AffirmativeAndNegative, new MetroDialogSettings()
                        {
                            AffirmativeButtonText = Strings.MigrateAnyway,
                            NegativeButtonText = Strings.Cancel,
                        });
                    if (confirmed != MessageDialogResult.Affirmative)
                    {
                        return;
                    }
                }

                if (!string.IsNullOrEmpty(backupSettings))
                    SettingsManager.Backup(backupSettings);

                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++ );
                await Task.Run(async () =>
                {
                    
#if DEBUG
                    //await DatabaseHandler.Instance.TryClearAllTableAsync();
#endif

                    // Migrate all settings
                    //List<DatabaseSettingsKeyValuePair> settingsPairs = await DatabaseHandler.Instance.MigrateSettingsAsync(SettingsManager.Current);
                    List<string> availableKeys = Enum.GetValues(typeof(ApplicationSettingsKey)).Cast<ApplicationSettingsKey>().Select(key => key.ToString()).ToList();
                    List<DatabaseSettingsKeyValuePair> settingsPairs = SettingsPairs.Where(pair => pair.Key != "SettingsChanged").ToList();
                    for(int i = 0; i < settingsPairs.Count; i++)
                    {
                        DatabaseSettingsKeyValuePair keyPair = settingsPairs[i];
                        if(!keyPair.Key.Contains("_"))
                        {
                            // Try to find the new key
                            List<string> matchedKeys = availableKeys.Where(key => key.IndexOf(keyPair.Key) > -1).ToList();
                            string matchedKey = string.Empty;
                            if (matchedKeys?.Count == 1)
                            {
                                matchedKey = matchedKeys[0];
                            }
                            else
                            {
                                // Else check which parts comes close to the settings key
                                for(int j = 0; j < matchedKeys.Count; j++)
                                {
                                    string[] keyParts = matchedKeys[j].Split('_');
                                    if(keyParts.Any(part => part == keyPair.Key))
                                    {
                                        matchedKey = matchedKeys[j];
                                        break;
                                    }    
                                }
                                
                            }
                            if(!string.IsNullOrEmpty(matchedKey) && Enum.TryParse(matchedKey, out ApplicationSettingsKey newKey))
                            {
                                keyPair.Key = newKey.ToString();
                            }
                            else
                            {

                            }
                        }

                        DatabaseSettingsKeyValuePair exists = await DatabaseHandler.Instance.GetSettingAsync(keyPair.Key);
                        if(exists == null)
                        {
                            await DatabaseHandler.Instance.SetSettingsAsync(keyPair);
                        }
                    }

                    // Migrate collections
                    await DatabaseHandler.Instance.SetMaterialTypesWithChildrenAsync(GlobalStaticConfiguration.DefaultMaterialTypes.ToList());
                    List<Material3dType> _materialTypes  = await DatabaseHandler.Instance.GetMaterialTypesWithChildrenAsync();

                    if (Tables?[Strings.Manufacturers] is List<Manufacturer> manufacturers && manufacturers?.Count > 0)
                    {
                        await DatabaseHandler.Instance.SetManufacturersWithChildrenAsync(manufacturers);
                    }
                    if(Tables?[Strings.Suppliers] is List<Supplier> suppliers && suppliers?.Count > 0)
                    {
                        await DatabaseHandler.Instance.SetSuppliersWithChildrenAsync(suppliers);
                    }
                    if(Tables?[Strings.HourlyMachineRates] is List<HourlyMachineRate> hourlyMachineRates && hourlyMachineRates?.Count > 0)
                    {
                        // Fix issue that HourlyMachineRates have not created an id automatically
                        for(int i = 0; i < hourlyMachineRates?.Count; i++)
                        {
                            if(hourlyMachineRates[i]?.Id == Guid.Empty)
                            {
                                hourlyMachineRates[i].Id = Guid.NewGuid();
                            }
                        }
                        await DatabaseHandler.Instance.SetHourlyMachineRatesWithChildrenAsync(hourlyMachineRates);
                    }

                    List<HourlyMachineRate> _hourlyMachineRates = await DatabaseHandler.Instance.GetHourlyMachineRatesWithChildrenAsync();
                    List<Manufacturer> _manufacturers = await DatabaseHandler.Instance.GetManufacturersWithChildrenAsync();
                    List<Supplier> _suppliers = await DatabaseHandler.Instance.GetSuppliersWithChildrenAsync();
                    
                    if(Tables?[Strings.Printers] is List<Printer3d> printers && printers?.Count > 0)
                    {
                        for (int i = 0; i < printers?.Count; i++)
                        {
                            // Assign the accurate manufacturer
                            Printer3d printer = printers[i];
                            if (printer?.ManufacturerId == Guid.Empty)
                            {
                                printer.ManufacturerId = _manufacturers.FirstOrDefault(manufacturer => manufacturer.Name == printer?.Manufacturer?.Name)?.Id ?? Guid.Empty;
                            }
                            if(printer?.HourlyMachineRate != null)
                            {
                                HourlyMachineRate rate = _hourlyMachineRates.FirstOrDefault(hmr => hmr.Name == printer.HourlyMachineRate.Name);
                                printer.HourlyMachineRate = rate;
                            }                          
                        }
                        await DatabaseHandler.Instance.SetPrintersWithChildrenAsync(printers);
                    }
                    
                    List<Printer3d> _printers = await DatabaseHandler.Instance.GetPrintersWithChildrenAsync();
                    //object defaultPrinterObject = Collections?[ApplicationSettingsKey.Calculation_DefaultPrintersLib];
                    if (Collections?[ApplicationSettingsKey.Calculation_DefaultPrintersLib] is List<Printer3d> defaultPrinters && _printers?.Count > 0)
                    {
                        List<Printer3d> selection = _printers.Where(x => defaultPrinters.Any(y => y.Id == x.Id)).ToList();
                        if(selection?.Count > 0)
                        {
                            await DatabaseHandler.Instance.SetSettingsAsync(new(ApplicationSettingsKey.Calculation_DefaultPrintersLib, selection));
                        }
                    }

                    if(Tables?[Strings.Materials] is List<Material3d> materials && materials?.Count > 0)
                    {
                        for (int i = 0; i < materials?.Count; i++)
                        {
                            // Assign the accurate manufacturer
                            Material3d material = materials[i];
                            if (material?.ManufacturerId == Guid.Empty)
                            {
                                material.ManufacturerId = _manufacturers.FirstOrDefault(manufacturer => manufacturer.Name == material?.Manufacturer?.Name)?.Id ?? Guid.Empty;
                            }
                            material.TypeOfMaterial = _materialTypes.FirstOrDefault(
                                type => type.Family == material.TypeOfMaterial.Family && type.Material == material.TypeOfMaterial.Material);
                        }
                        await DatabaseHandler.Instance.SetMaterialsWithChildrenAsync(materials);
                    }
                    List<Material3d> _materials = await DatabaseHandler.Instance.GetMaterialsWithChildrenAsync();
                    if (Collections?[ApplicationSettingsKey.Calculation_DefaultMaterialsLib] is List<Material3d> defaultMaterials
                        && defaultMaterials?.Count > 0)
                    {
                        List<Material3d> selection = _materials.Where(x => defaultMaterials.Any(y => y.Id == x.Id)).ToList();
                        if(selection?.Count > 0)
                        {
                            await DatabaseHandler.Instance.SetSettingsAsync(new(ApplicationSettingsKey.Calculation_DefaultMaterialsLib, selection));
                        }
                    }

                    if (Tables?[Strings.WorkstepCategories] is List<WorkstepCategory> workstepCategories && workstepCategories?.Count > 0)
                    {
                        await DatabaseHandler.Instance.SetWorkstepCategoriesWithChildrenAsync(workstepCategories);
                    }
                    if (Tables?[Strings.Worksteps] is List<Workstep> worksteps && worksteps?.Count > 0)
                    {
                        await DatabaseHandler.Instance.SetMWorkstepsWithChildrenAsync(worksteps);
                    }
                    List<Workstep> _worksteps = await DatabaseHandler.Instance.GetWorkstepsWithChildrenAsync();
                    if (Collections?[ApplicationSettingsKey.Calculation_DefaultWorkstepsLib] is List<Workstep> defaultWorksteps
                        && defaultWorksteps?.Count > 0)
                    {
                        List<Workstep> selection = _worksteps.Where(x => defaultWorksteps.Any(y => y.Id == x.Id)).ToList();
                        if (selection?.Count > 0)
                        {
                            await DatabaseHandler.Instance.SetSettingsAsync(new(ApplicationSettingsKey.Calculation_DefaultWorkstepsLib, selection));
                        }
                    }

                    //var addresses = await DatabaseHandler.Instance.GetAddressesAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            MigrationDone = true;

                        }
                        catch (Exception exc)
                        {
                            LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                        }
                    });
                });
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                _ = await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogExceptionHeadline,
                    string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                    );
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter-- );
        }
#endif
        #endregion

        #endregion

        #region LifeCycle
        async Task OnDialogVisibleAsync()
        {
#if SettingsManager
            await PrepareMigrationAction();
#else
            await Task.Delay(10);
#endif
        }
        #endregion
    }
}
