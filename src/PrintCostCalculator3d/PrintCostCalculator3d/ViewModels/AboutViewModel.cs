using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Documentation;
using PrintCostCalculator3d.Models.Files;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Models.Update;
using PrintCostCalculator3d.Resources.Localization;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows.Data;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels
{
    public class AboutViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;

        public string Version => $"{Strings.Version} {AssemblyManager.Current.Version}";

        bool _useNewUpdateManager;
        public bool UseNewUpdateManager
        {
            get => _useNewUpdateManager;
            set
            {
                if (value == _useNewUpdateManager)
                    return;

                _useNewUpdateManager = value;
                OnPropertyChanged();
            }
        }

        bool _isUpdateCheckRunning;
        public bool IsUpdateCheckRunning
        {
            get => _isUpdateCheckRunning;
            set
            {
                if (value == _isUpdateCheckRunning)
                    return;

                _isUpdateCheckRunning = value;
                OnPropertyChanged();

            }
        }

        bool _updateAvailable;
        public bool UpdateAvailable
        {
            get => _updateAvailable;
            set
            {
                if (value == _updateAvailable)
                    return;

                _updateAvailable = value;
                OnPropertyChanged();
            }
        }

        string _updateText;
        public string UpdateText
        {
            get => _updateText;
            set
            {
                if (value == _updateText)
                    return;

                _updateText = value;
                OnPropertyChanged();
            }
        }

        bool _showUpdaterMessage;
        public bool ShowUpdaterMessage
        {
            get => _showUpdaterMessage;
            set
            {
                if (value == _showUpdaterMessage)
                    return;

                _showUpdaterMessage = value;
                OnPropertyChanged();
            }
        }

        string _updaterMessage;
        public string UpdaterMessage
        {
            get => _updaterMessage;
            set
            {
                if (value == _updaterMessage)
                    return;

                _updaterMessage = value;
                OnPropertyChanged();
            }
        }

        public ICollectionView LibrariesView { get; }

        LibraryInfo _selectedLibraryInfo;
        public LibraryInfo SelectedLibraryInfo
        {
            get => _selectedLibraryInfo;
            set
            {
                if (value == _selectedLibraryInfo)
                    return;

                _selectedLibraryInfo = value;
                OnPropertyChanged();
            }
        }

        public ICollectionView ResourcesView { get; }

        ResourceInfo _selectedResourceInfo;
        public ResourceInfo SelectedResourceInfo
        {
            get => _selectedResourceInfo;
            set
            {
                if (value == _selectedResourceInfo)
                    return;

                _selectedResourceInfo = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Constructor
        public AboutViewModel(IDialogCoordinator dialogCoordinator)
        {
            LibrariesView = CollectionViewSource.GetDefaultView(LibraryManager.List);
            LibrariesView.SortDescriptions.Add(new SortDescription(nameof(LibraryInfo.Library), ListSortDirection.Ascending));

            ResourcesView = CollectionViewSource.GetDefaultView(ResourceManager.List);
            ResourcesView.SortDescriptions.Add(new SortDescription(nameof(ResourceInfo.Resource), ListSortDirection.Ascending));

            _dialogCoordinator = dialogCoordinator;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            LogHelper.LogInfoThreadSave(logger, string.Format(string.Format(Strings.EventViewInitFormated, GetType().Name)));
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
                        ApplicationSettingsKey.Update_UseNewUpdater,

                    });
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;
                            UseNewUpdateManager = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Update_UseNewUpdater, true);
                            IsLoading = false;

                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(AboutViewModel));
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

        public ICommand CheckForUpdatesCommand => new RelayCommand(async (p) => await CheckForUpdatesAction());
        Task CheckForUpdatesAction() => CheckForUpdates();


        public ICommand OpenWebsiteCommand => new RelayCommand(OpenWebsiteAction);
        static void OpenWebsiteAction(object url)
        {
            try
            {
                string uri = (string)url;
                ConfirmExternalUriHelper.OpenExternalUri(uri);
                LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventOpenUri, uri));
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand OpenLicenseFolderCommand => new RelayCommand(p => OpenLicenseFolderAction());
        void OpenLicenseFolderAction() => OpenLicenseFolder();

        #endregion

        #region Methods
        async Task CheckForUpdates()
        {
            await DispatchManager.UpdateUIThreadSaveAsync(() =>
            {
                UpdateAvailable = false;
                ShowUpdaterMessage = false;
                IsUpdateCheckRunning = true;
            });
            if (UseNewUpdateManager)
            {
                throw new NotSupportedException("This is not supported yet!");
            }
            else
            {
                Updater updater = new();
                updater.UpdateAvailable += Updater_UpdateAvailable;
                updater.NoUpdateAvailable += Updater_NoUpdateAvailable;
                updater.ClientIncompatibleWithNewVersion += Updater_ClientIncompatibleWithNewVersion;
                updater.Error += Updater_Error;
                updater.Check();
            }
        }

        public void OpenLicenseFolder()
        {
            try
            {
                FileManager.OpenFileOrParentFolder(LibraryManager.GetLicenseLocation(), openFolder: true);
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
            DispatchManager.UpdateUIThreadSave(() => IsLicenseValid = e.IsLicenseValid );
        }
        void Updater_UpdateAvailable(object sender, UpdateAvailableArgs e)
        {
            DispatchManager.UpdateUIThreadSave(() =>
            {
                UpdateText = string.Format(Strings.VersionxxIsAvailable, e.Version);
                IsUpdateCheckRunning = false;
                UpdateAvailable = true;
            });
        }

        void Updater_NoUpdateAvailable(object sender, EventArgs e)
        {
            DispatchManager.UpdateUIThreadSave(() =>
            {
                UpdaterMessage = Strings.NoUpdateAvailable;
                IsUpdateCheckRunning = false;
                ShowUpdaterMessage = true;
            });
        }

        void Updater_ClientIncompatibleWithNewVersion(object sender, EventArgs e)
        {
            DispatchManager.UpdateUIThreadSave(() =>
            {
                UpdaterMessage = Strings.YourSystemOSIsIncompatibleWithTheLatestRelease;
                IsUpdateCheckRunning = false;
                ShowUpdaterMessage = true;
            });
        }

        void Updater_Error(object sender, EventArgs e)
        {
            DispatchManager.UpdateUIThreadSave(() =>
            {
                UpdaterMessage = Strings.ErrorCheckingApiGithubComVerifyYourNetworkConnection;
                IsUpdateCheckRunning = false;
                ShowUpdaterMessage = true;
            });
        }
        #endregion

        #region LifeCycle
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
