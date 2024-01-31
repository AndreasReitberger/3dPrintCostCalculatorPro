using AndreasReitberger.Print3d.SQLite;
using AndreasReitberger.Print3d.SQLite.PrinterAdditions;
using CommunityToolkit.Mvvm.ComponentModel;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Dispatch;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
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
        bool isEdit = false;

        [ObservableProperty]
        bool preferValuesInCommentsFromKnownSlicers;
        partial void OnPreferValuesInCommentsFromKnownSlicersChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.GcodeParser_PreferValuesInCommentsFromKnownSlicers, value);
            }
        }

        [ObservableProperty]
        int backgroundJobInterval;
        partial void OnBackgroundJobIntervalChanged(int value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.General_BackgroundJobInterval, value);
            }
        }

        [ObservableProperty]
        Printer3dSlicerConfig printerConfig;
        partial void OnPrinterConfigChanged(Printer3dSlicerConfig value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.GcodeParser_PrinterConfig, value);
            }
            IsEdit = value != null;
        }

        [ObservableProperty]
        ObservableCollection<Printer3dSlicerConfig> printerConfigs = new();
        /*
        public ObservableCollection<Printer3dSlicerConfig> PrinterConfigs
        {
            get => printerConfigs;
            set
            {
                if (value == printerConfigs)
                {
                    return;
                }
                
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.GcodeParser_PrinterConfigs, value);
                
                printerConfigs = value;
                OnPropertyChanged();
            }
        }
        */

        [ObservableProperty]
        string name = "";

        [ObservableProperty]
        double aMax_xy = 1000;

        [ObservableProperty]
        double aMax_z = 1000;

        [ObservableProperty]
        double aMax_e = 5000;

        [ObservableProperty]
        double aMax_eExtrude = 1250;

        [ObservableProperty]
        double aMax_eRetract = 1250;

        [ObservableProperty]
        double printDurationCorrection = 1;

        [ObservableProperty]
        ObservableCollection<Slicer3d> knownSlicers = new()
        {
            new Slicer3d() { SlicerName = Slicer.Slic3r, RepoUri = "https://github.com/slic3r/Slic3r" },
            new Slicer3d() { SlicerName = Slicer.PrusaSlicer, RepoUri = "https://github.com/prusa3d/PrusaSlicer" },
            new Slicer3d() { SlicerName = Slicer.Simplify3D },
            new Slicer3d() { SlicerName = Slicer.Voxelizer2 },
            new Slicer3d() { SlicerName = Slicer.CraftWare },
            new Slicer3d() { SlicerName = Slicer.IdeaMaker, RepoUri = "https://github.com/Raise3D/ideaMaker" },
            new Slicer3d() { SlicerName = Slicer.Cura, RepoUri = "https://github.com/Ultimaker/Cura" },
            new Slicer3d() { SlicerName = Slicer.OrcaSlicer, RepoUri = "https://github.com/SoftFever/OrcaSlicer" },
            new Slicer3d() { SlicerName = Slicer.BambuStudio, RepoUri = "https://github.com/bambulab/BambuStudio" },
        };
        #endregion   

        #region Constructor, LoadSettings
        public SettingsGcodeParserViewModel(IDialogCoordinator instance)
        {
            _dialogCoordinator = instance;
            //Task.Run(async () => await OnViewVisibleAsync());
        }
        #endregion

        #region ICommands & Actions

        #region Database
        public ICommand LoadDatabaseSettingsCommand => new RelayCommand(async (p) => await LoadDatabaseSettingsAction());
        async Task LoadDatabaseSettingsAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                await Task.Run(async () =>
                {
                    Dictionary<ApplicationSettingsKey, object> settings = await DatabaseHandler.Instance.GetSettingsDictionaryAsync(new()
                    {
                        ApplicationSettingsKey.GcodeParser_PreferValuesInCommentsFromKnownSlicers,
                        //ApplicationSettingsKey.GcodeParser_PrinterConfigs,
                        ApplicationSettingsKey.GcodeParser_PrinterConfig,

                    });
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            PreferValuesInCommentsFromKnownSlicers = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.GcodeParser_PreferValuesInCommentsFromKnownSlicers, true);
                            //PrinterConfigs = DatabaseHandler.Instance.GetSettingsObject<ObservableCollection<SlicerPrinterConfiguration>>(settings, ApplicationSettingsKey.GcodeParser_PrinterConfigs, new());
                            PrinterConfig = DatabaseHandler.Instance.GetSettingsObject<Printer3dSlicerConfig>(settings, ApplicationSettingsKey.GcodeParser_PrinterConfig);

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

        public ICommand LoadSlicerConfigsCommand => new RelayCommand(async (p) => await LoadSlicerConfigsAction());
        async Task LoadSlicerConfigsAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                await Task.Run(async () =>
                {
                    List<Printer3dSlicerConfig> configs = await DatabaseHandler.Instance.GetSlicerConfigsWithChildrenAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        PrinterConfigs = new ObservableCollection<Printer3dSlicerConfig>(configs) ?? new();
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

        public ICommand SelectedPrinterConfigChangedCommand => new RelayCommand((p) => SelectedPrinterConfigChangedAction(p));
        void SelectedPrinterConfigChangedAction(object parameter)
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
        public ICommand DeleteCommand => new RelayCommand(async (p) => await DeleteAction(p));
        async Task DeleteAction(object parameter)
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
                        await Task.Run(LoadSlicerConfigsAction);
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand AddCommand => new RelayCommand(async (p) => await AddAction(), p => AddCommand_CanExecute());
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
        async Task AddAction()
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
                await Task.Run(LoadSlicerConfigsAction);
                await Task.Delay(50);
                await DispatchManager.UpdateUIThreadSaveAsync(() => PrinterConfig = PrinterConfigs?.FirstOrDefault(config => config?.Id == printerConfig?.Id));
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand ReplaceCommand => new RelayCommand(async (p) => await ReplaceAction(p), p => ReplaceCommand_CanExecute());
        bool ReplaceCommand_CanExecute()
        {
            bool execute =
                PrinterConfig != null &&
                AMax_z > 0 &&
                AMax_xy > 0 &&
                AMax_e > 0 &&
                AMax_eExtrude > 0 &&
                AMax_eRetract > 0;
            return execute;
        }
        async Task ReplaceAction(object parameter)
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
                    await Task.Run(LoadSlicerConfigsAction);
                    await Task.Delay(50);
                    await DispatchManager.UpdateUIThreadSaveAsync(() => PrinterConfig = PrinterConfigs?.FirstOrDefault(config => config?.Id == printerConfig?.Id));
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
                await LoadDatabaseSettingsAction();
                await LoadSlicerConfigsAction();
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
