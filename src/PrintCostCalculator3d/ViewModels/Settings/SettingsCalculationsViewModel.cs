using CommunityToolkit.Mvvm.Input;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Resources.Localization;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;

namespace PrintCostCalculator3d.ViewModels
{
    public partial class SettingsCalculationsViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

        [ObservableProperty]
        public partial Printer3d? SelectedPrinter { get; set; }

        [ObservableProperty]
        public partial IList SelectedPrinters { get; set; } = new ArrayList();

        partial void OnSelectedPrintersChanged(IList value)
        {
            if (!IsLoading)
            {
                List<Printer3d> _printerSelection =
                    new(value.Cast<Printer3d>()?.ToList() ?? new());
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_DefaultPrintersLib, _printerSelection);
            }
        }

        [ObservableProperty]
        public partial Material3d? SelectedMaterial { get; set; }

        [ObservableProperty]
        public partial IList SelectedMaterials { get; set; } = new ArrayList();

        partial void OnSelectedMaterialsChanged(IList value)
        {
            if (!IsLoading)
            {
                List<Material3d> _materialsSelection =
                    new(value.Cast<Material3d>()?.ToList() ?? new());
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_DefaultMaterialsLib, _materialsSelection);
            }
        }

        [ObservableProperty]
        public partial Workstep? SelectedWorkstep { get; set; }

        [ObservableProperty]
        public partial IList SelectedWorksteps { get; set; } = new ArrayList();

        partial void OnSelectedWorkstepsChanged(IList value)
        {
            if (!IsLoading)
            {
                List<Workstep> _workstepsSelection =
                    new(value.Cast<Workstep>()?.ToList() ?? new());
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_DefaultWorkstepsLib, _workstepsSelection);
            }
        }

        [ObservableProperty]
        public partial bool OpenCalculationResultView { get; set; }

        partial void OnOpenCalculationResultViewChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.General_OpenCalculationResultView, value);
            }
        }

        [ObservableProperty]
        public partial bool UseVolumeForCalculation { get; set; } = true;

        partial void OnUseVolumeForCalculationChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_UseVolumeForCalculation, value);
            }
        }

        [ObservableProperty]
        public partial bool RestartRequired { get; set; }

        #endregion

        #region Constructor, LoadSettings
        public SettingsCalculationsViewModel(IDialogCoordinator instance)
        {
            _dialogCoordinator = instance;
#if OpenSource
            IsLicenseValid = true;
#else
            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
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
                List<Task> tasks =
                [
                    LoadPrintersView(),
                    LoadMaterialsView(),
                    LoadWorkstepsView(),
                ];
                await Task.WhenAll(tasks);

                await Task.Run(async () =>
                {
                    Dictionary<ApplicationSettingsKey, object> settings = await DatabaseHandler.Instance.GetSettingsDictionaryAsync(
                    [
                        ApplicationSettingsKey.Calculation_DefaultMaterialsLib,
                        ApplicationSettingsKey.Calculation_DefaultPrintersLib,
                        ApplicationSettingsKey.Calculation_DefaultWorkstepsLib,

                        ApplicationSettingsKey.General_OpenCalculationResultView,
                        ApplicationSettingsKey.Calculation_UseVolumeForCalculation,
                    ]);

                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            SelectedMaterials = DatabaseHandler.GetSettingsObject<List<Material3d>>(settings, ApplicationSettingsKey.Calculation_DefaultMaterialsLib, []);
                            SelectedPrinters = DatabaseHandler.GetSettingsObject<List<Printer3d>>(settings, ApplicationSettingsKey.Calculation_DefaultPrintersLib, []);
                            SelectedWorksteps = DatabaseHandler.GetSettingsObject<List<Workstep>>(settings, ApplicationSettingsKey.Calculation_DefaultWorkstepsLib, []);

                            OpenCalculationResultView = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.General_OpenCalculationResultView, true);
                            UseVolumeForCalculation = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_UseVolumeForCalculation, true);

                            IsLoading = false;
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(SettingsCalculationsViewModel));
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

        //new public ICommand LoadPrintersCommand => new RelayCommand(async (p) => await LoadPrintersView());
        [RelayCommand]
        async Task LoadPrintersView()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                if (IsLoadingPrinters)
                    return;
                await Task.Run(async () =>
                {
                    await DispatchManager.UpdateUIThreadSaveAsync(() => IsLoadingPrinters = true);
                    List<Printer3d> printers = await DatabaseHandler.Instance.GetPrintersWithChildrenAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Printers = new ObservableCollection<Printer3d>(printers) ?? [];
                        IsLoadingPrinters = false;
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

        //new public ICommand LoadMaterialsCommand => new RelayCommand(async (p) => await LoadMaterialsView());
        [RelayCommand]
        async Task LoadMaterialsView()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                if (IsLoadingMaterials)
                    return;
                await Task.Run(async () =>
                {
                    await DispatchManager.UpdateUIThreadSaveAsync(() => IsLoadingMaterials = true);
                    List<Material3d> materials = await DatabaseHandler.Instance.GetMaterialsWithChildrenAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Materials = new ObservableCollection<Material3d>(materials) ?? [];
                        IsLoadingMaterials = false;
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

        //new public ICommand LoadWorkstepsCommand => new RelayCommand(async (p) => await LoadWorkstepsView());
        [RelayCommand]
        async Task LoadWorkstepsView()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                if (IsLoadingWorksteps)
                    return;
                await Task.Run(async () =>
                {
                    await DispatchManager.UpdateUIThreadSaveAsync(() => IsLoadingWorksteps = true);
                    List<Workstep> worksteps = await DatabaseHandler.Instance.GetWorkstepsWithChildrenAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Worksteps = new ObservableCollection<Workstep>(worksteps) ?? [];
                        IsLoadingWorksteps = false;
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

        #endregion

        #region Lifecycle
        public async Task OnViewVisibleAsync()
        {
            await Task.Run(async () =>
            {
                await LoadDatabaseSettings();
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
