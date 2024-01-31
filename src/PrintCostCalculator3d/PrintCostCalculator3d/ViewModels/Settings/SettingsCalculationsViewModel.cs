using AndreasReitberger.Print3d.SQLite;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Database;
using PrintCostCalculator3d.Models.Dispatch;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels
{
    class SettingsCalculationsViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties
        ObservableCollection<Printer3d> _printers = new();
        public ObservableCollection<Printer3d> Printers
        {
            get => _printers;
            set
            {
                if (value == _printers)
                    return;
                _printers = value;
                OnPropertyChanged();
            }
        }

        Printer3d _SelectedPrinter;
        public Printer3d SelectedPrinter
        {
            get => _SelectedPrinter;
            set
            {
                if (value == _SelectedPrinter)
                    return;
                _SelectedPrinter = value;
                OnPropertyChanged();
            }
        }

        IList _SelectedPrinters = new ArrayList();
        public IList SelectedPrinters
        {
            get => _SelectedPrinters;
            set
            {
                if (!IsLoading)
                {
                    List<Printer3d> _printerSelection =
                        new(value.Cast<Printer3d>()?.ToList() ?? new());
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_DefaultPrintersLib, _printerSelection);
                }
                _SelectedPrinters = value;
                OnPropertyChanged();
            }
        }

        ObservableCollection<Material3d> _materials = new();
        public ObservableCollection<Material3d> Materials
        {
            get => _materials;
            set
            {
                if (value == _materials)
                    return;

                _materials = value;
                OnPropertyChanged();
            }
        }

        Material3d _SelectedMaterial;
        public Material3d SelectedMaterial
        {
            get => _SelectedMaterial;
            set
            {
                if (value == _SelectedMaterial)
                    return;
                _SelectedMaterial = value;
                OnPropertyChanged();
            }
        }

        IList _SelectedMaterials = new ArrayList();
        public IList SelectedMaterials
        {
            get => _SelectedMaterials;
            set
            {
                if (!IsLoading)
                {
                    List<Material3d> _materialsSelection =
                        new(value.Cast<Material3d>()?.ToList() ?? new());
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_DefaultMaterialsLib, _materialsSelection);
                }
                _SelectedMaterials = value;
                OnPropertyChanged();
            }
        }

        ObservableCollection<Workstep> _worksteps = new();
        public ObservableCollection<Workstep> Worksteps
        {
            get => _worksteps;
            set
            {
                if (value == _worksteps)
                    return;

                _worksteps = value;
                OnPropertyChanged();
            }
        }

        Workstep _SelectedWorkstep;
        public Workstep SelectedWorkstep
        {
            get => _SelectedWorkstep;
            set
            {
                if (value == _SelectedWorkstep)
                    return;
                _SelectedWorkstep = value;
                OnPropertyChanged();
            }
        }

        IList _SelectedWorksteps = new ArrayList();
        public IList SelectedWorksteps
        {
            get => _SelectedWorksteps;
            set
            {
                if (!IsLoading)
                {
                    List<Workstep> _workstepsSelection =
                        new(value.Cast<Workstep>()?.ToList() ?? new());
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_DefaultWorkstepsLib, _workstepsSelection);
                }
                _SelectedWorksteps = value;
                OnPropertyChanged();
            }
        }

        bool _openCalculationResultView;
        public bool OpenCalculationResultView
        {
            get => _openCalculationResultView;
            set
            {
                if (value == _openCalculationResultView)
                    return;

                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.General_OpenCalculationResultView, value);
                }
                _openCalculationResultView = value;
                OnPropertyChanged();
            }
        }

        bool _useVolumeForCalculation = true;
        public bool UseVolumeForCalculation
        {
            get => _useVolumeForCalculation;
            set
            {
                if (value == _useVolumeForCalculation)
                    return;

                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_UseVolumeForCalculation, value);
                }
                _useVolumeForCalculation = value;
                OnPropertyChanged();
            }
        }

        bool _restartRequired;
        public bool RestartRequired
        {
            get => _restartRequired;
            set
            {
                if (value == _restartRequired)
                    return;

                _restartRequired = value;
                OnPropertyChanged();
            }
        }
        #endregion   

        #region Constructor, LoadSettings
        public SettingsCalculationsViewModel(IDialogCoordinator instance)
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
                List<Task> tasks = new()
                {
                    LoadPrintersAction(),
                    LoadMaterialsAction(),
                    LoadWorkstepsAction(),
                };
                await Task.WhenAll(tasks);

                await Task.Run(async () =>
                {
                    Dictionary<ApplicationSettingsKey, object> settings = await DatabaseHandler.Instance.GetSettingsDictionaryAsync(new()
                    {
                        ApplicationSettingsKey.Calculation_DefaultMaterialsLib,
                        ApplicationSettingsKey.Calculation_DefaultPrintersLib,
                        ApplicationSettingsKey.Calculation_DefaultWorkstepsLib,

                        ApplicationSettingsKey.General_OpenCalculationResultView,
                        ApplicationSettingsKey.Calculation_UseVolumeForCalculation,
                    });

                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            SelectedMaterials = DatabaseHandler.Instance.GetSettingsObject<List<Material3d>>(settings, ApplicationSettingsKey.Calculation_DefaultMaterialsLib, new());
                            SelectedPrinters = DatabaseHandler.Instance.GetSettingsObject<List<Printer3d>>(settings, ApplicationSettingsKey.Calculation_DefaultPrintersLib, new());
                            SelectedWorksteps = DatabaseHandler.Instance.GetSettingsObject<List<Workstep>>(settings, ApplicationSettingsKey.Calculation_DefaultWorkstepsLib, new());

                            OpenCalculationResultView = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.General_OpenCalculationResultView, true);
                            UseVolumeForCalculation = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_UseVolumeForCalculation, true);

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

        public ICommand LoadPrintersCommand => new RelayCommand(async (p) => await LoadPrintersAction());
        async Task LoadPrintersAction()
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
                        Printers = new ObservableCollection<Printer3d>(printers) ?? new();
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

        public ICommand LoadMaterialsCommand => new RelayCommand(async (p) => await LoadMaterialsAction());
        async Task LoadMaterialsAction()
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
                        Materials = new ObservableCollection<Material3d>(materials) ?? new();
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

        public ICommand LoadWorkstepsCommand => new RelayCommand(async (p) => await LoadWorkstepsAction());
        async Task LoadWorkstepsAction()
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
                        Worksteps = new ObservableCollection<Workstep>(worksteps) ?? new();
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
                await LoadDatabaseSettingsAction();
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
