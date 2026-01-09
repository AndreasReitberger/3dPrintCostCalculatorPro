using AndreasReitberger.Print3d.SQLite.SlicerAdditions;
using CommunityToolkit.Mvvm.Input;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Resources.Localization;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public partial class NewSlicerCommandDialogViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties
        [ObservableProperty]
        public partial bool IsEdit { get; set; }

        [ObservableProperty]
        public partial Slicer3d? Slicer { get; set; }

        partial void OnSlicerChanged(Slicer3d? value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Slicer_ActiveSlicer, value);
            }
        }

        [ObservableProperty]
        public partial string Name { get; set; } = string.Empty;

        [ObservableProperty]
        public partial bool AutoAddFilePath { get; set; } = true;

        [ObservableProperty]
        public partial string SlicerCommand { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string OutputFileFormat { get; set; } = "([filename])+([A-Za-z0-9-_.])+(.gcode|.gco|.gc)$";

        #endregion

        #region Slicers
        [ObservableProperty]
        public partial ObservableCollection<Slicer3d> Slicers { get; set; } = [];

        #endregion

        #region Constructor
        public NewSlicerCommandDialogViewModel(
            Action<NewSlicerCommandDialogViewModel> saveCommand,
            Action<NewSlicerCommandDialogViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator,
            Slicer3dCommand? cmd = null
            )
        {
            _dialogCoordinator = dialogCoordinator;

            SaveCommand = new RelayCommand(() => saveCommand(this));
            CancelCommand = new RelayCommand(() => cancelHandler(this));

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            try
            {
                IsEdit = cmd is not null;
                try
                {
                    Slicer3dCommand tempCMD = cmd ?? new Slicer3dCommand();
                    if (tempCMD is not null)
                    {
                        Name = tempCMD.Name;
                        Slicer = tempCMD.Slicer;
                        SlicerCommand = tempCMD.Command;
                        AutoAddFilePath = tempCMD.AutoAddFilePath;
                        OutputFileFormat = tempCMD.OutputFilePatternString ?? "([filename])+([A-Za-z0-9-_.])+(.gcode|.gco|.gc)$";
                    }
                    Task.Run(OnViewVisibleAsync);
                }
                catch (Exception exc)
                {
                    LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                    EventManager.Instance.LogError(exc);
                }
                LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventViewInitFormated, GetType().Name));
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object? sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
        }
        #endregion

        #region iCommands & Actions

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
                        ApplicationSettingsKey.Slicer_Slicers,
                        ApplicationSettingsKey.Slicer_ActiveSlicer,

                    ]);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            Slicers = DatabaseHandler.GetSettingsObject<ObservableCollection<Slicer3d>>(settings, ApplicationSettingsKey.Slicer_Slicers, []);
                            //Slicers.CollectionChanged += Slicers_CollectionChanged;

                            Slicer = DatabaseHandler.GetSettingsObject<Slicer3d>(settings, ApplicationSettingsKey.EventLogger_AmountSavedLogs);

                            IsLoading = false;
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(NewSlicerCommandDialogViewModel));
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

        #endregion

        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }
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
