using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Files;
using PrintCostCalculator3d.Resources.Localization;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public partial class NewSlicerDialogViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties
        [ObservableProperty]
        bool isEdit;

        [ObservableProperty]
        Guid id = Guid.NewGuid();

        [ObservableProperty]
        Slicer slicerName = Slicer.Unkown;

        [ObservableProperty]
        SlicerExecutionType slicerGroup = SlicerExecutionType.GUI;

        [ObservableProperty]
        string slicerPath = string.Empty;

        [ObservableProperty]
        string downloadUri = string.Empty;

        #endregion

        #region EnumCollections
        [ObservableProperty]
        ObservableCollection<SlicerExecutionType> slicerGroups = new(
            Enum.GetValues(typeof(SlicerExecutionType)).Cast<SlicerExecutionType>().ToList()
            );

        [ObservableProperty]
        ObservableCollection<Slicer> slicerNames = new(
            Enum.GetValues(typeof(Slicer)).Cast<Slicer>().ToList()
            );
        #endregion

        #region Settings
        ObservableCollection<Slicer3d> _slicers = new();
        public ObservableCollection<Slicer3d> Slicers
        {
            get => _slicers;
            set
            {
                if (_slicers == value) return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Slicer_Slicers, value);
                }
                _slicers = value;
                OnPropertyChanged();
            }

        }
        #endregion

        #region Constructor

        public NewSlicerDialogViewModel(
            Action<NewSlicerDialogViewModel> saveCommand,
            Action<NewSlicerDialogViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator,
            Slicer3d? slicer = null)
        {
            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));
            _dialogCoordinator = dialogCoordinator;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            IsEdit = slicer is not null;
            try
            {
                Slicer3d slicerInfo = slicer ?? new();
                if (slicer is not null)
                    Id = slicerInfo.Id;
                //Price = printerInfo.Price;
                SlicerName = slicerInfo.SlicerName;
                SlicerGroup = slicerInfo.ExecutionType;
                SlicerPath = slicerInfo.InstallationPath;
                DownloadUri = slicerInfo.DownloadUri;

                Task.Run(async () => await OnViewVisibleAsync());

                LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventViewInitFormated, this.GetType().Name));
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public NewSlicerDialogViewModel(
            Action<NewSlicerDialogViewModel> saveCommand,
            Action<NewSlicerDialogViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator,
            string path
            )
        {
            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));
            _dialogCoordinator = dialogCoordinator;

            IsEdit = false;
            try
            {
                SlicerPath = path;

                Task.Run(async () => await OnViewVisibleAsync());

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
        void LicenseManager_OnLicenseStateChanged(object? sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
        }
        void Slicers_CollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            //SettingsManager.Save();
            DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Slicer_Slicers, Slicers);
            OnPropertyChanged(nameof(Slicers));
        }
        #endregion

        #region Commands & Actions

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

                    });
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            Slicers = DatabaseHandler.Instance.GetSettingsObject<ObservableCollection<Slicer3d>>(settings, ApplicationSettingsKey.Slicer_Slicers, new());
                            Slicers.CollectionChanged += Slicers_CollectionChanged;

                            IsLoading = false;
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(NewSlicerDialogViewModel));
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

        public ICommand BrowseSlicerAppCommand => new RelayCommand(async (p) => await BrowseSlicerAppAction());
        async Task BrowseSlicerAppAction()
        {
            try
            {
                string root = "";
                string file = "";
                if (!string.IsNullOrEmpty(SlicerPath) && File.Exists(SlicerPath))
                {
                    root = Path.GetDirectoryName(SlicerPath);
                    file = Path.GetFileName(SlicerPath);
                }
                string path = FileManager.BrowseFile(Strings.FilterApplicationFile, root, file);
                if (!string.IsNullOrEmpty(path))
                {
                    string ext = Path.GetExtension(path);
                    if (ext == ".exe")
                    {
                        //SlicerPath = Path.GetFileName(path);
                        await DispatchManager.UpdateUIThreadSaveAsync(() => SlicerPath = Path.GetFullPath(path));
                    }
                    else
                    {
                        await _dialogCoordinator.ShowMessageAsync(this,
                            Strings.DialogInvalidFileTypeSelectedHeadline,
                            string.Format(Strings.DialogInvalidFileTypeSelectedFormatContent, ext, ".exe"));
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }

        }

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
