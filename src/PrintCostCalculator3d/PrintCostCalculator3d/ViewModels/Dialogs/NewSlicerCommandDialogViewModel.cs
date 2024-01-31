using AndreasReitberger.Print3d.SQLite;
using AndreasReitberger.Print3d.SQLite.SlicerAdditions;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Database;
using PrintCostCalculator3d.Models.Dispatch;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    class NewSlicerCommandDialogViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties
        bool _isEdit;
        public bool IsEdit
        {
            get => _isEdit;
            set
            {
                if (value == _isEdit)
                    return;

                _isEdit = value;
                OnPropertyChanged();
            }
        }

        Slicer3d _slicer;
        public Slicer3d Slicer
        {
            get => _slicer;
            set
            {
                if (_slicer == value) return;

                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Slicer_ActiveSlicer, value);
                }
                _slicer = value;
                OnPropertyChanged();
            }
        }

        string _name = string.Empty;
        public string Name
        {
            get => _name;
            set
            {
                if (_name != value)
                {
                    _name = value;
                    OnPropertyChanged();
                }
            }
        }

        bool _autoAddFilePath = true;
        public bool AutoAddFilePath
        {
            get => _autoAddFilePath;
            set
            {
                if (_autoAddFilePath == value) return;
                _autoAddFilePath = value;
                OnPropertyChanged();
            }
        }

        string _slicerCommand = string.Empty;
        public string SlicerCommand
        {
            get => _slicerCommand;
            set
            {
                if (_slicerCommand != value)
                {
                    _slicerCommand = value;
                    OnPropertyChanged();
                }
            }
        }

        string _outputFileFormat = "([filename])+([A-Za-z0-9-_.])+(.gcode|.gco|.gc)$";
        public string OutputFileFormat
        {
            get => _outputFileFormat;
            set
            {
                if (_outputFileFormat == value) return;

                _outputFileFormat = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Slicers
        ObservableCollection<Slicer3d> _slicers = new();
        public ObservableCollection<Slicer3d> Slicers
        {
            get => _slicers;
            set
            {
                if (_slicers == value) return;
                _slicers = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Constructor
        public NewSlicerCommandDialogViewModel(
            Action<NewSlicerCommandDialogViewModel> saveCommand,
            Action<NewSlicerCommandDialogViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator,
            Slicer3dCommand cmd = null
            )
        {
            _dialogCoordinator = dialogCoordinator;

            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            try
            {
                IsEdit = cmd != null;
                try
                {
                    Slicer3dCommand tempCMD = cmd ?? new Slicer3dCommand();
                    if (tempCMD != null)
                    {
                        Name = tempCMD.Name;
                        Slicer = tempCMD.Slicer;
                        SlicerCommand = tempCMD.Command;
                        AutoAddFilePath = tempCMD.AutoAddFilePath;
                        OutputFileFormat = tempCMD.OutputFilePatternString ?? "([filename])+([A-Za-z0-9-_.])+(.gcode|.gco|.gc)$";
                    }
                    Task.Run(async () => await OnViewVisibleAsync());
                }
                catch (Exception exc)
                {
                    LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                    EventManager.Instance.LogError(exc);
                }

                LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventViewInitFormated, this.GetType().Name));
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
        }
        #endregion

        #region iCommands & Actions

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
                        ApplicationSettingsKey.Slicer_Slicers,
                        ApplicationSettingsKey.Slicer_ActiveSlicer,

                    });
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            Slicers = DatabaseHandler.Instance.GetSettingsObject<ObservableCollection<Slicer3d>>(settings, ApplicationSettingsKey.Slicer_Slicers, new());
                            //Slicers.CollectionChanged += Slicers_CollectionChanged;

                            Slicer = DatabaseHandler.Instance.GetSettingsObject<Slicer3d>(settings, ApplicationSettingsKey.EventLogger_AmountSavedLogs);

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
