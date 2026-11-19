using CommunityToolkit.Mvvm.Input;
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

namespace PrintCostCalculator3d.ViewModels
{
    public partial class AboutViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties
        public static string Version => $"{Strings.Version} {AssemblyManager.Current.Version}";

        [ObservableProperty]
        public partial bool UseNewUpdateManager { get; set; }

        [ObservableProperty]
        public partial bool IsUpdateCheckRunning { get; set; }

        [ObservableProperty]
        public partial bool UpdateAvailable { get; set; }

        [ObservableProperty]
        public partial string UpdateText { get; set; } = string.Empty;

        [ObservableProperty]
        public partial bool ShowUpdaterMessage { get; set; }

        [ObservableProperty]
        public partial string UpdaterMessage { get; set; } = string.Empty;

        [ObservableProperty]
        public partial ICollectionView? LibrariesView { get; set; }

        [ObservableProperty]
        public partial LibraryInfo? SelectedLibraryInfo { get; set; }

        [ObservableProperty]
        public partial ICollectionView? ResourcesView { get; set; }

        [ObservableProperty]
        public partial ResourceInfo? SelectedResourceInfo { get; set; }

        #endregion

        #region Constructor
        public AboutViewModel(IDialogCoordinator dialogCoordinator)
        {
            LibrariesView = CollectionViewSource.GetDefaultView(LibraryManager.List);
            LibrariesView.SortDescriptions.Add(new SortDescription(nameof(LibraryInfo.Library), ListSortDirection.Ascending));

            ResourcesView = CollectionViewSource.GetDefaultView(ResourceManager.List);
            ResourcesView.SortDescriptions.Add(new SortDescription(nameof(ResourceInfo.Resource), ListSortDirection.Ascending));

            _dialogCoordinator = dialogCoordinator;
#if OpenSource
            IsLicenseValid = true;
#else
            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
#endif
            LogHelper.LogInfoThreadSave(logger, string.Format(string.Format(Strings.EventViewInitFormated, GetType().Name)));
        }
        #endregion

        #region Commands & Actions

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
                        ApplicationSettingsKey.Update_UseNewUpdater,

                    ]);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;
                            UseNewUpdateManager = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Update_UseNewUpdater, true);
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

        //public ICommand CheckForUpdatesCommand => new RelayCommand(async (p) => await CheckForUpdates());
        [RelayCommand]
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
                Updater? updater = new();
                updater.UpdateAvailable += Updater_UpdateAvailable;
                updater.NoUpdateAvailable += Updater_NoUpdateAvailable;
                updater.ClientIncompatibleWithNewVersion += Updater_ClientIncompatibleWithNewVersion;
                updater.Error += Updater_Error;
                updater.Check();
            }
        }

        //public ICommand OpenWebsiteCommand => new RelayCommand(OpenWebsiteAction);
        [RelayCommand]
        static void OpenWebsite(object url)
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

        //public ICommand OpenLicenseFolderCommand => new RelayCommand(p => OpenLicenseFolderAction());
        [RelayCommand]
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

        #region Methods

        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object? sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            DispatchManager.UpdateUIThreadSave(() => IsLicenseValid = e.IsLicenseValid);
        }
        void Updater_UpdateAvailable(object? sender, UpdateAvailableArgs e)
        {
            DispatchManager.UpdateUIThreadSave(() =>
            {
                UpdateText = string.Format(Strings.VersionxxIsAvailable, e.Version);
                IsUpdateCheckRunning = false;
                UpdateAvailable = true;
            });
        }

        void Updater_NoUpdateAvailable(object? sender, EventArgs e)
        {
            DispatchManager.UpdateUIThreadSave(() =>
            {
                UpdaterMessage = Strings.NoUpdateAvailable;
                IsUpdateCheckRunning = false;
                ShowUpdaterMessage = true;
            });
        }

        void Updater_ClientIncompatibleWithNewVersion(object? sender, EventArgs e)
        {
            DispatchManager.UpdateUIThreadSave(() =>
            {
                UpdaterMessage = Strings.YourSystemOSIsIncompatibleWithTheLatestRelease;
                IsUpdateCheckRunning = false;
                ShowUpdaterMessage = true;
            });
        }

        void Updater_Error(object? sender, EventArgs e)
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
