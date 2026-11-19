using AndreasReitberger.Print3d.SQLite.PrinterAdditions;
using CommunityToolkit.Mvvm.Input;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Resources.Localization;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels
{
    public partial class SettingsGcodeParserViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties
        [ObservableProperty]
        public partial bool IsEdit { get; set; } = false;

        [ObservableProperty]
        public partial bool PreferValuesInCommentsFromKnownSlicers { get; set; }

        partial void OnPreferValuesInCommentsFromKnownSlicersChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.GcodeParser_PreferValuesInCommentsFromKnownSlicers, value);
            }
        }

        [ObservableProperty]
        public partial int BackgroundJobInterval { get; set; }
        partial void OnBackgroundJobIntervalChanged(int value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.General_BackgroundJobInterval, value);
            }
        }

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(ReplaceCommand))]
        public partial Printer3dSlicerConfig? PrinterConfig { get; set; }
        partial void OnPrinterConfigChanged(Printer3dSlicerConfig? value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.GcodeParser_PrinterConfig, value);
            }
            IsEdit = value is not null;
        }

        [ObservableProperty]
        public partial ObservableCollection<Printer3dSlicerConfig> PrinterConfigs { get; set; } = [];

        partial void OnPrinterConfigsChanged(ObservableCollection<Printer3dSlicerConfig> value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.GcodeParser_PrinterConfigs, value);
            }
        }

        [ObservableProperty]
        //[NotifyCanExecuteChangedFor(nameof(AddCommand))]
        public partial string Name { get; set; } = "";

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(AddCommand))]
        [NotifyCanExecuteChangedFor(nameof(ReplaceCommand))]
        public partial double AMax_xy { get; set; } = 1000;

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(AddCommand))]
        [NotifyCanExecuteChangedFor(nameof(ReplaceCommand))]
        public partial double AMax_z { get; set; } = 1000;

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(AddCommand))]
        [NotifyCanExecuteChangedFor(nameof(ReplaceCommand))]
        public partial double AMax_e { get; set; } = 5000;

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(AddCommand))]
        [NotifyCanExecuteChangedFor(nameof(ReplaceCommand))]
        public partial double AMax_eExtrude { get; set; } = 1250;

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(AddCommand))]
        [NotifyCanExecuteChangedFor(nameof(ReplaceCommand))]
        public partial double AMax_eRetract { get; set; } = 1250;

        [ObservableProperty]
        public partial double PrintDurationCorrection { get; set; } = 1;

        [ObservableProperty]
        public partial ObservableCollection<Slicer3d> KnownSlicers { get; set; } =
        [
            new Slicer3d() { SlicerName = Slicer.Slic3r, RepoUri = "https://github.com/slic3r/Slic3r" },
            new Slicer3d() { SlicerName = Slicer.PrusaSlicer, RepoUri = "https://github.com/prusa3d/PrusaSlicer" },
            new Slicer3d() { SlicerName = Slicer.Simplify3D },
            new Slicer3d() { SlicerName = Slicer.Voxelizer2 },
            new Slicer3d() { SlicerName = Slicer.CraftWare },
            new Slicer3d() { SlicerName = Slicer.IdeaMaker, RepoUri = "https://github.com/Raise3D/ideaMaker" },
            new Slicer3d() { SlicerName = Slicer.Cura, RepoUri = "https://github.com/Ultimaker/Cura" },
            new Slicer3d() { SlicerName = Slicer.OrcaSlicer, RepoUri = "https://github.com/SoftFever/OrcaSlicer" },
            new Slicer3d() { SlicerName = Slicer.BambuStudio, RepoUri = "https://github.com/bambulab/BambuStudio" },
        ];
        #endregion

        #region Constructor, LoadSettings
        public SettingsGcodeParserViewModel(IDialogCoordinator instance)
        {
            _dialogCoordinator = instance;
#if OpenSource
            IsLicenseValid = true;
#else
            IsLicenseValid = LicenseManager.LicensesIsValid;
            //LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
#endif
        }
        #endregion

        #region ICommands & Actions

        #region Database
        //public ICommand LoadDatabaseSettingsCommand => new RelayCommand(async (p) => await LoadDatabaseSettings());
        [RelayCommand]
        async Task LoadDatabaseSettings()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                await Task.Run(async () =>
                {
                    Dictionary<ApplicationSettingsKey, object> settings = await DatabaseHandler.Instance.GetSettingsDictionaryAsync(
                    [
                        ApplicationSettingsKey.GcodeParser_PreferValuesInCommentsFromKnownSlicers,
                        //ApplicationSettingsKey.GcodeParser_PrinterConfigs,
                        ApplicationSettingsKey.GcodeParser_PrinterConfig,

                    ]);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            PreferValuesInCommentsFromKnownSlicers = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.GcodeParser_PreferValuesInCommentsFromKnownSlicers, true);
                            //PrinterConfigs = DatabaseHandler.GetSettingsObject<ObservableCollection<SlicerPrinterConfiguration>>(settings, ApplicationSettingsKey.GcodeParser_PrinterConfigs, new());
                            PrinterConfig = DatabaseHandler.GetSettingsObject<Printer3dSlicerConfig>(settings, ApplicationSettingsKey.GcodeParser_PrinterConfig);

                            IsLoading = false;
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(SettingsGcodeParserViewModel));
                        }
                        catch (Exception exc)
                        {
                            LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                            EventManager.Instance.LogError(exc);
                        }
                    });
                });
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
                _ = await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogExceptionHeadline,
                    string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                    );
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter--);
        }

        //public ICommand LoadSlicerConfigsCommand => new RelayCommand(async (p) => await LoadSlicerConfigs());
        [RelayCommand]
        async Task LoadSlicerConfigs()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                await Task.Run(async () =>
                {
                    List<Printer3dSlicerConfig> configs = await DatabaseHandler.Instance.GetSlicerConfigsWithChildrenAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        PrinterConfigs = new ObservableCollection<Printer3dSlicerConfig>(configs) ?? [];
                        PrinterConfig ??= PrinterConfigs.FirstOrDefault();
                    });
                });
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
                _ = await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogExceptionHeadline,
                    string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                    );
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter--);
        }
        #endregion

        //public ICommand SelectedPrinterConfigChangedCommand => new RelayCommand((p) => SelectedPrinterConfigChangedAction(p));
        [RelayCommand]
        void SelectedPrinterConfigChanged(object parameter)
        {
            try
            {
                if (parameter is Printer3dSlicerConfig config)
                {
                    Name = config.PrinterName;
                    PrintDurationCorrection = config.PrintDurationCorrection;
                    AMax_z = config.AMax_z;
                    AMax_xy = config.AMax_xy;
                    AMax_e = config.AMax_e;
                    AMax_eExtrude = config.AMax_eExtrude;
                    AMax_eRetract = config.AMax_eRetract;
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand DeleteCommand => new RelayCommand(async (p) => await DeleteAction(p));
        [RelayCommand]
        async Task Delete(object parameter)
        {
            try
            {
                if (parameter is Printer3dSlicerConfig config)
                {
                    MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogDeleteHeadline, Strings.DialogDeleteContent,
                        MessageDialogStyle.AffirmativeAndNegative
                        );
                    if (res == MessageDialogResult.Affirmative)
                    {
                        await DatabaseHandler.Instance.DeleteSlicerConfigAsync(config);
                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, config.PrinterName));
                        await Task.Run(LoadSlicerConfigs);
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand AddCommand => new RelayCommand(async (p) => await AddAction(), p => AddCommand_CanExecute());
        bool AddCommand_CanExecute()
        {
            bool execute =
                AMax_z > 0 &&
                AMax_xy > 0 &&
                AMax_e > 0 &&
                AMax_eExtrude > 0 &&
                AMax_eRetract > 0;
            return execute;
        }
        [RelayCommand(CanExecute = nameof(AddCommand_CanExecute))]
        async Task Add()
        {
            try
            {
                Printer3dSlicerConfig printerConfig = new()
                {
                    PrinterName = Name,
                    PrintDurationCorrection = PrintDurationCorrection,
                    AMax_z = AMax_z,
                    AMax_xy = AMax_xy,
                    AMax_e = AMax_e,
                    AMax_eExtrude = AMax_eExtrude,
                    AMax_eRetract = AMax_eRetract,
                };
                await DatabaseHandler.Instance.SetSlicerConfigWithChildrenAsync(printerConfig);
                LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, printerConfig?.PrinterName));

                // Refresh list
                await Task.Run(LoadSlicerConfigs);
                await Task.Delay(50);
                await DispatchManager.UpdateUIThreadSaveAsync(() => PrinterConfig = PrinterConfigs?.FirstOrDefault(config => config?.Id == printerConfig?.Id));
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand ReplaceCommand => new RelayCommand(async (p) => await ReplaceAction(p), p => ReplaceCommand_CanExecute());
        bool ReplaceCommand_CanExecute()
        {
            bool execute =
                PrinterConfig is not null &&
                AMax_z > 0 &&
                AMax_xy > 0 &&
                AMax_e > 0 &&
                AMax_eExtrude > 0 &&
                AMax_eRetract > 0;
            return execute;
        }
        [RelayCommand(CanExecute = nameof(ReplaceCommand_CanExecute))]
        async Task Replace(object parameter)
        {
            try
            {
                if (parameter is Printer3dSlicerConfig selectedConfig)
                {
                    selectedConfig.PrinterName = Name;
                    selectedConfig.PrintDurationCorrection = PrintDurationCorrection;
                    selectedConfig.AMax_z = AMax_z;
                    selectedConfig.AMax_xy = AMax_xy;
                    selectedConfig.AMax_e = AMax_e;
                    selectedConfig.AMax_eExtrude = AMax_eExtrude;
                    selectedConfig.AMax_eRetract = AMax_eRetract;

                    await DatabaseHandler.Instance.SetSlicerConfigWithChildrenAsync(selectedConfig);

                    // Refresh list
                    await Task.Run(LoadSlicerConfigs);
                    await Task.Delay(50);
                    await DispatchManager.UpdateUIThreadSaveAsync(() => PrinterConfig = PrinterConfigs?.FirstOrDefault(config => config?.Id == PrinterConfig?.Id));
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        #endregion

        #region Lifecycle
        public async Task OnViewVisibleAsync()
        {
            await Task.Run(async () =>
            {
                await LoadDatabaseSettings();
                await LoadSlicerConfigs();
                await DispatchManager.UpdateUIThreadSaveAsync(() =>
                {
                    OnPropertyChanged(nameof(IsLicenseValid));
                });
            });
        }

        public void OnViewHide()
        {

        }
        #endregion
    }

}
