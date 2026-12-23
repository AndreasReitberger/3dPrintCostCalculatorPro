using AndreasReitberger.API.OctoPrint;
using AndreasReitberger.API.Repetier;
using AndreasReitberger.Core.Utilities;
using AndreasReitberger.Print3d.SQLite.MaterialAdditions;
using CommunityToolkit.Mvvm.Input;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models;
using PrintCostCalculator3d.Models.Database;
using PrintCostCalculator3d.Models.Documentation;
using PrintCostCalculator3d.Models.Firebase;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Models.Singleton;
using PrintCostCalculator3d.Models.Update;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.ViewModels.Dashboard;
using PrintCostCalculator3d.ViewModels.Dialogs;
using PrintCostCalculator3d.Views;
using PrintCostCalculator3d.Views.Dialogs;
using PrintCostCalculator3d.Views.Printing3d;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Data;
using System.Windows.Input;
using EventManager = PrintCostCalculator3d.Models.EventLogger.EventManager;

namespace PrintCostCalculator3d.ViewModels
{
#if MEF
    [Export]
    public class MainAppViewModel : ViewModel<IMainAppView>, INotifyPropertyChanged
#else
    public partial class MainAppViewModel : ViewModelBase
#endif
    {
        #region Variables
        IDialogCoordinator _dialogCoordinator;
        readonly Logger Logger = Logger.Instance;
        ApplicationName? _filterLastViewName;
        int? _filterLastCount;
        #endregion

        #region Fields
        public MainWindow MainWindow { get; private set; }
        #endregion

        #region Views

        #region Applications
        DashboardHostView _dashboardView;
        CustomerView _customerView;
        CalculationView _calculationView;
        MaterialView _materialView;
        PrinterView _printerView;
        WorkstepView _workstepView;
        FilesView _filesView;
        CalculateMachineHourRateView _machineHourView;
        RepetierDashboardMultiServerHostView _repetierDashboardView;
        OctoPrintDashboardMultiServerHostView _octoPrintDashboardView;
        LogWatcherView _logWatcherView;
        #endregion

        #region Settings
        SettingsView _settingsView;

        #endregion

        #endregion

        #region Properties

        [ObservableProperty]
        public partial bool CloseApplicationFlag { get; set; }

        [ObservableProperty]
        public partial string CultureCode { get; set; } = string.Empty;

        [ObservableProperty]
        public partial bool OverwriteCurrency { get; set; } = false;

        [ObservableProperty]
        public partial ApplicationName? CurrentApplicationViewName { get; set; }

        [ObservableProperty]
        public partial ObservableCollection<ApplicationViewInfo> AvailableApplications { get; set; } = [];

        [ObservableProperty]
        public partial ICollectionView Applications { get; set; }

        [ObservableProperty]
        public partial bool IsCheckingLicenseInfo { get; set; }
#if OpenSource
            = false;
#else
            = true;
#endif
        [ObservableProperty]
        public partial bool ExpandApplicationView { get; set; }
        partial void OnExpandApplicationViewChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Application_ExpandApplicationView, value);
            }
            if (!value)
            {
                ClearSearchOnApplicationListMinimize();
            }
        }

        [ObservableProperty]
        public partial bool IsApplicationListOpen { get; set; }
        partial void OnIsApplicationListOpenChanged(bool value)
        {
            if (!value)
            {
                ClearSearchOnApplicationListMinimize();
            }
        }

        [ObservableProperty]
        public partial bool IsTextBoxSearchFocused { get; set; }
        partial void OnIsTextBoxSearchFocusedChanged(bool value)
        {
            if (!value)
            {
                ClearSearchOnApplicationListMinimize();
            }
        }

        [ObservableProperty]
        public partial bool IsMouseOverApplicationList { get; set; }
        partial void OnIsMouseOverApplicationListChanged(bool value)
        {
            if (!value)
            {
                ClearSearchOnApplicationListMinimize();
            }
        }

        [ObservableProperty]
        public partial ApplicationViewInfo? SelectedApplication { get; set; }
        partial void OnSelectedApplicationChanged(ApplicationViewInfo? value)
        {
            if (value is not null)
            {
                ChangeApplicationView(value.Name);
            }
        }

        [ObservableProperty]
        public partial string Search { get; set; } = string.Empty;
        partial void OnSearchChanged(string value)
        {
            if (SelectedApplication is not null)
                _filterLastViewName = SelectedApplication.Name;

            Applications?.Refresh();

            var sourceCollection = Applications.SourceCollection.Cast<ApplicationViewInfo>();
            var filteredCollection = Applications.Cast<ApplicationViewInfo>();

            var sourceInfos = sourceCollection as ApplicationViewInfo[] ?? sourceCollection.ToArray();
            var filteredInfos = filteredCollection as ApplicationViewInfo[] ?? filteredCollection.ToArray();

            if (_filterLastCount == null)
                _filterLastCount = sourceInfos.Length;

            SelectedApplication = _filterLastCount > filteredInfos.Length ? filteredInfos.FirstOrDefault() : sourceInfos.FirstOrDefault(x => x.Name == _filterLastViewName);

            _filterLastCount = filteredInfos.Length;

            // Show note when there was nothing found
            SearchNothingFound = filteredInfos.Length == 0;
        }

        [ObservableProperty]
        public partial bool SearchNothingFound { get; set; }

        [ObservableProperty]
        public partial bool IsUpdateAvailable { get; set; }

        [ObservableProperty]
        public partial bool UseNewUpdateManager { get; set; }

        [ObservableProperty]
        public partial string UpdateText { get; set; } = string.Empty;

        [ObservableProperty]
        public partial bool ShowSettingsView { get; set; }

#endregion

        #region PrintServers

        #region OctoPrint

        [ObservableProperty]
        public partial Guid OctoPrintLastServerId { get; set; } = Guid.Empty;

        [ObservableProperty]
        public partial ObservableCollection<OctoPrintClient> OctoPrintServers { get; set; } = [];

        #endregion

        #region RepetierServer

        [ObservableProperty]
        public partial Guid RepetierServerLastServerId { get; set; } = Guid.Empty;

        [ObservableProperty]
        public partial ObservableCollection<RepetierClient> RepetierServerServers { get; set; } = [];

        #endregion

        #endregion

        #region Updater

        [ObservableProperty]
        public partial bool IncludeAlphaVersions { get; set; } = false;

        [ObservableProperty]
        public partial bool IncludeBetaVersions { get; set; } = true;

        #endregion

#if MEF
        #region MEF
        public IReadOnlyList<PluginInfo> Plugins { get; set; }

        PluginInfo selectedPlugin;
        public PluginInfo SelectedPlugin
        {
            get { return selectedPlugin; }
            set { SetProperty(ref selectedPlugin, value); }
        }

        public IReadOnlyList<object> PluginViews { get; set; }

        object selectedPluginView;
        public object SelectedPluginView
        {
            get { return selectedPluginView; }
            set { SetProperty(ref selectedPluginView, value); }
        }
        #endregion
#endif

        #region Constructor

#if MEF
        [ImportingConstructor]
        public MainAppViewModel(IMainAppView view) : base(view)
        {
            InitializeView(Application.Current.MainWindow as MainWindow, DialogCoordinator.Instance);
        }
#else
        public MainAppViewModel(IDialogCoordinator dialogCoordinator)
        {
            _dialogCoordinator = dialogCoordinator;
        }
#endif
#endregion

        #region Events

        void LicenseManager_OnLicenseStateChanged(object? sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null)
            {
                return;
            }
            IsLicenseValid = e.IsLicenseValid;
            MainWindow.Title = GetMainViewTitle();
        }

        void EventSystem_RedirectToApplicationEvent(object? sender, EventArgs e)
        {
            if (e is not EventSystemRedirectApplicationArgs data)
                return;

            // Change view
            SelectedApplication = Applications.SourceCollection.Cast<ApplicationViewInfo>().FirstOrDefault(x => x.Name == data.Application);

            // Crate a new tab / perform action
            switch (data.Application)
            {
                case ApplicationName.EventLog:
                    break;
                case ApplicationName.Dashboard:
                    break;
                case ApplicationName.MachineHourRateCalc:
                    break;
                case ApplicationName.RepetierServerProDashboard:
                    break;
                case ApplicationName.Calcualtions:
                    break;
                case ApplicationName.Materials:
                    break;
                case ApplicationName.Printers:
                    break;
                case ApplicationName.Worksteps:
                    break;
                case ApplicationName.None:
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        void EventSystem_RedirectToSettingsEvent(object? sender, EventArgs e)
        {
            if (e is not EventSystemRedirectSettingsArgs data)
                OpenSettings();
            else
                OpenSettings(data.Setting);
        }
        #endregion

        #region Methods

        public void InitMainView(MainWindow mainWindow, IDialogCoordinator dialogCoordinator)
        {
            try
            {
#if PERFORMANCECHECK
                Stopwatch watch = new();
                StopWatchHelper.Start(ref watch, nameof(InitMainView), logger);
#endif
                _dialogCoordinator = dialogCoordinator;
                MainWindow = mainWindow;
#if OpenSource
                MainWindow.Title = GetMainViewTitle();
#endif
                // Load appearance
                AppearanceManager.Load();

                LoadSettings();
                // Register some events
                EventSystem.RedirectToApplicationEvent += EventSystem_RedirectToApplicationEvent;
                EventSystem.RedirectToSettingsEvent += EventSystem_RedirectToSettingsEvent;

                // Set windows title if admin
                if (ConfigurationManager.Current.IsAdmin)
                {
                    LogHelper.LogInfoFormatThreadSave(logger, Strings.EventUserIsAdministratorFormated, Environment.UserName);
                }
                LogHelper.LogInfoThreadSave(logger, Strings.EventApplicationStartup);

#if PERFORMANCECHECK
                StopWatchHelper.Stop(ref watch, nameof(InitMainView), logger);
                watch = null;
#endif
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        void LoadSettings()
        {
            try
            {
#if PERFORMANCECHECK
                string name = System.Reflection.MethodBase.GetCurrentMethod()?.Name ?? string.Empty;
                Stopwatch watch = new();
                StopWatchHelper.Start(ref watch, name, logger);
#endif
                // Transparency
                if (DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.Appearance_EnableTransparency, false))
                {
                    MainWindow.AllowsTransparency = true;
                    MainWindow.Opacity = DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.Appearance_Opacity, 1.0);
                    ConfigurationManager.Current.IsTransparencyEnabled = true;
                }
                //LoadApplicationList();
                ExpandApplicationView = DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.Application_ExpandApplicationView, false);

                // Updater
                UseNewUpdateManager = DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.Update_UseNewUpdater, false);
                IncludeAlphaVersions = DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.Update_IncludeAlphaVersions, false);
                IncludeBetaVersions = DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.Update_IncludeBetaVersions, false);
#if PERFORMANCECHECK
                StopWatchHelper.Stop(ref watch, name, logger);
                watch = null;
#endif
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        static async Task ObserveBackgroundTasksAsync(IEnumerable<Task> tasks)
        {
            Task allTasks = Task.WhenAll(tasks);
            try
            {
                await allTasks;
            }
            catch (Exception exception)
            {
                EventManager.Instance.LogError(allTasks.Exception ?? exception);
            }
        }

#if OpenSource
        private Task? _openSourceNotice;

        private async Task ShowOpenSourceNoticeAsync()
        {
            const ApplicationSettingsKey key = ApplicationSettingsKey.Update_OpenSourceNotice160Shown;
            if (typeof(App).Assembly.GetName().Version is not { Major: 1, Minor: 6, Build: 0 }
                || await DatabaseHandler.Instance.GetSettingsObjectAsync(key, false))
                return;

            var content = new OpenSourceNotice();
            var dialog = new CustomDialog
            {
                Title = Strings.DialogSoftwareIsOpenSourceNowHeadline,
                Content = content
            };
            await _dialogCoordinator.ShowMetroDialogAsync(this, dialog);
            await content.Acknowledged;
            await _dialogCoordinator.HideMetroDialogAsync(this, dialog);
            await DatabaseHandler.Instance.SetSettingsAsync(key, true);
        }
#endif

        public async Task RenderMainWindowContentAsync()
        {
            try
            {
#if PERFORMANCECHECK
                string name = nameof(RenderMainWindowContentAsync);
                Stopwatch watch = new();
                StopWatchHelper.Start(ref watch, name, logger);
#endif
                if (ConfigurationManager.Current.ShowSettingsResetNoteOnStartup)
                {
                    MetroDialogSettings settings = AppearanceManager.MetroDialog;
                    settings.AffirmativeButtonText = Strings.OK;

                    ConfigurationManager.Current.FixAirspace = true;
                    _ = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.SettingsReseted,
                        Strings.SettingsFileNotFoundOrCorrupted,
                        MessageDialogStyle.Affirmative,
                        settings
                        );
                    ConfigurationManager.Current.FixAirspace = false;
                }

#if OpenSource
                try
                {
                    await (_openSourceNotice ??= ShowOpenSourceNoticeAsync());
                }
                catch (Exception exc)
                {
                    EventManager.Instance.LogError(exc);
                }
#endif
                LoadApplicationList();

                // Search for updates...
                if (DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.Update_CheckForUpdatesAtStartup, true))
                {
                    List<Task> tasks =
                    [
                        CheckForUpdatesAsync(),
                        CheckForNewConfigAsync(),
                    ];
                    // Run update checks without delaying server initialization.
                    _ = ObserveBackgroundTasksAsync(tasks);
                }
                InitializePrintServers();
#if !OpenSource
                // Init LicenseManager
                await DispatchManager.UpdateUIThreadSaveAsync(() =>
                {
                    LicenseManager = SharedLicenseManager.Instance;
                    LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
                });
                if (!LicenseManager.IsLoaded)
                {
                    string licenseFilePath = LicenseManager.GetLicensesFilePath();
                    if (File.Exists(licenseFilePath))
                    {
#if !NET6_0_OR_GREATER
                        LicenseManager.Load(SecureStringHelper.ConvertToSecureString(":-CjWu6g8smE ^< h@"));
                        if (LicenseManager.Licenses.Count > 0)
                        {
                            //DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Licenses, LicenseManager.Licenses);
                            LicenseManager.SaveToDatabase();
#if !DEBUG
                            File.Delete(licenseFilePath);
#else
                            // Try to load to see if encryption / decryption works
                            LicenseManager.LoadFromDatabase();
#endif
                        }
                        else
                        {
                            LicenseManager.LoadFromDatabase();
                        }
#else

#if !OpenSource
                        LicenseManager.LoadFromDatabase();
#endif
#if !DEBUG
                        File.Delete(licenseFilePath);
#endif
#endif
                    }
                    else
                    {
#if !OpenSource
                        LicenseManager.LoadFromDatabase();
#endif
                    }
                }
                await CheckLicenseAsync();
#endif
#if PERFORMANCECHECK
                StopWatchHelper.Stop(ref watch, name, logger);
                watch = null;
#endif
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        string GetMainViewTitle() => $"{(ConfigurationManager.Current?.IsAdmin is true ? "[{Strings.Administrator}] " : "")}" +
#if OpenSource
            $"{StaticStrings.ProductName} ({Strings.OpenSource})"
#else
            $"{(IsLicenseValid ? StaticStrings.ProductNamePro : StaticStrings.ProductName)}"
#endif
            ;

        void InitializePrintServers()
        {
#if PERFORMANCECHECK
            string name = System.Reflection.MethodBase.GetCurrentMethod()?.Name ?? string.Empty;
            Stopwatch watch = new();
            StopWatchHelper.Start(ref watch, name, logger);
#endif
            OctoPrintLastServerId = DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.OctoPrint_LastUsedServerId, Guid.Empty);
            OctoPrintServers = DatabaseHandler.Instance.GetSettingsObject<ObservableCollection<OctoPrintClient>>(ApplicationSettingsKey.OctoPrint_Servers, []);
            if (OctoPrintServers.Count > 0)
            {
                OctoPrintClient octo = OctoPrintServers.FirstOrDefault(server => server.Id == OctoPrintLastServerId);
                OctoPrintClient.Instance = octo ?? OctoPrintServers[0];
            }

            RepetierServerLastServerId = DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.RepetierServerPro_LastUsedServerId, Guid.Empty);
            RepetierServerServers = DatabaseHandler.Instance.GetSettingsObject<ObservableCollection<RepetierClient>>(ApplicationSettingsKey.RepetierServerPro_Servers, []);
            if (RepetierServerServers?.Count > 0)
            {
                RepetierClient? repetier = RepetierServerServers.FirstOrDefault(server => server.Id == RepetierServerLastServerId);
                RepetierClient.Instance = repetier ?? RepetierServerServers.FirstOrDefault();
            }
#if PERFORMANCECHECK
            StopWatchHelper.Stop(ref watch, name, logger);
            watch = null;
#endif
        }

        void BringWindowToFront()
        {
            if (MainWindow.WindowState == WindowState.Minimized)
            {
                MainWindow.WindowState = WindowState.Normal;
            }
            MainWindow.Activate();
        }

        void RestartApplication(bool closeApplication = true)
        {
            try
            {
                _ = new Process
                {
                    StartInfo =
                {
                    FileName = ConfigurationManager.Current.ApplicationFullName,
                    Arguments = $"--restart-pid:{Environment.ProcessId}"
                }
                }.Start();

                if (!closeApplication)
                {
                    return;
                }

                CloseApplicationFlag = true;
                MainWindow.Close();
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public async Task OnWindowCloseAsync(CancelEventArgs e)
        {
            try
            {
#if PERFORMANCECHECK
            string name = nameof(OnWindowCloseAsync);
            Stopwatch watch = new();
            StopWatchHelper.Start(ref watch, name, logger);
#endif
                if (SettingsManager.ForceRestart)
                {
                    RestartApplication(false);
                    CloseApplicationFlag = true;
                }

                // Hide the application to tray
                if (!CloseApplicationFlag &&
                    (DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.Window_MinimizeInsteadOfTerminating, false) &&
                    MainWindow.WindowState != WindowState.Minimized)
                    )
                {
                    e.Cancel = true;
                    MainWindow.WindowState = WindowState.Minimized;
                    return;
                }

                // Confirm close
                if (!CloseApplicationFlag && DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.Window_ConfirmClose, false))
                {
                    e.Cancel = true;

                    // If the window is minimized, bring it to front
                    if (MainWindow.WindowState == WindowState.Minimized)
                    {
                        BringWindowToFront();
                    }

                    MetroDialogSettings settings = AppearanceManager.MetroDialog;
                    settings.AffirmativeButtonText = Strings.Close;
                    settings.NegativeButtonText = Strings.Cancel;
                    settings.DefaultButtonFocus = MessageDialogResult.Affirmative;

                    // Fix airspace issues
                    ConfigurationManager.Current.FixAirspace = true;

                    MessageDialogResult result = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogConfirmCloseHeadline,
                        Strings.DialogConfirmCloseContent,
                        MessageDialogStyle.AffirmativeAndNegative, settings);

                    ConfigurationManager.Current.FixAirspace = false;

                    if (result != MessageDialogResult.Affirmative)
                        return;

                    CloseApplicationFlag = true;
                    MainWindow.Close();
                    return;
                }
            }
            catch (Exception)
            {

            }
#if PERFORMANCECHECK
            StopWatchHelper.Stop(ref watch, name, logger);
            watch = null;
#endif
        }

#if MEF
        #region Interface
        public void Show()
        {
            ViewCore.Show();
        }
        #endregion
#endif

        #region Checkups
        async Task CheckLicenseAsync()
        {
            try
            {
#if PERFORMANCECHECK
                string name = nameof(CheckLicenseAsync);
                Stopwatch watch = new();
                StopWatchHelper.Start(ref watch, name, logger);
#endif
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsCheckingLicenseInfo = true);
                LicenseInfo license = await GetLicenseInfoStateAsync();
#if !OpenSource
                bool isEnvato = false;
                isEnvato = LicenseManager.FormatCheckEnvato.IsMatch(SecureStringHelper.ConvertToString(license.License));
                if (license.IsLicenseKeyValid)
                {
                    if (!license.IsLicenseActive)
                    {
                        try
                        {
                            if (!isEnvato)
                            {
                                // Ask to re-activate
                                MessageDialogResult dialogRes = await _dialogCoordinator.ShowMessageAsync(
                                this,
                                Strings.DialogLicenseDeactivatedRemoteHeadline,
                                Strings.DialogLicenseDeactivatedRemoteContent,
                                MessageDialogStyle.AffirmativeAndNegative,
                                new MetroDialogSettings()
                                {
                                    AffirmativeButtonText = Strings.DialogLicenseDeactivatedRemoteConfirm,
                                    NegativeButtonText = Strings.DialogLicenseDeactivatedRemoteDecline,
                                }
                                );
                                if (dialogRes == MessageDialogResult.Affirmative)
                                {
                                    Tuple<bool, string> result = await LicenseManager.ActivateLicenseWooSlAsync(license);
                                    if (result.Item1)
                                    {
                                        license.IsLicenseActive = true;
                                        license.LastLicenseCheck = DateTime.Now;
                                        await DispatchManager.UpdateUIThreadSaveAsync(LicenseManager.SaveToDatabase);
                                    }
                                    else if (license.LastLicenseCheck < DateTime.Now.AddDays(-2))
                                    {
                                        license.IsLicenseActive = true;
                                    }
                                    else
                                    {
                                        license.IsLicenseActive = false;
                                    }
                                }
                                else
                                {
                                    await EnterLicense();
                                }
                            }
                            else
                            {
                                await EnterLicense();
                            }
                        }
                        catch (Exception exc)
                        {
                            LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                            EventManager.Instance.LogError(exc);
                        }
                    }
                    else
                    {
                        license.LastLicenseCheck = DateTime.Now;
                        await DispatchManager.UpdateUIThreadSaveAsync(LicenseManager.SaveToDatabase);
                    }
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        LicenseManager.LicensesIsValid = license.IsLicenseActive;
                        LicenseManager.SaveToDatabase();
                    });
                }
                // Input new license
                else
                {
                    await DispatchManager.UpdateUIThreadSaveAsync(() => IsCheckingLicenseInfo = false);
                    if (DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.License_IsFirstStart, true))
                    {
                        await EnterLicense();
                    }
                }
                await DispatchManager.UpdateUIThreadSaveAsync(() => ChangeApplicationView(SelectedApplication.Name, false));
#endif
#if PERFORMANCECHECK
                StopWatchHelper.Stop(ref watch, name, logger);
                watch = null;
#endif
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsCheckingLicenseInfo = false);
        }
        async Task<LicenseInfo> GetLicenseInfoStateAsync()
        {
            LicenseInfo info = new()
            {
                LastLicenseCheck = DateTime.Now,
                IsLicenseActive =

#if !OpenSource
                false,
#else
                true,
#endif
            };
            try
            {
#if PERFORMANCECHECK
                string name = nameof(GetLicenseInfoStateAsync);
                Stopwatch watch = new();
                StopWatchHelper.Start(ref watch, name, logger);
#endif
#if !OpenSource
                // If a license was found
                if (LicenseManager.Licenses.Count > 0)
                {
                    await DispatchManager.UpdateUIThreadSaveAsync(() => IsCheckingLicenseInfo = true);
                    // Get license
                    info = LicenseManager.Licenses.FirstOrDefault();
                    info.IsLicenseActive = await LicenseManager.IsLicenseValidAsync(info);
                    info.LastLicenseCheck = DateTime.Now;
                    return info;
                }
#if DEBUG
                else
                {
                    info = new()
                    {
                        LastLicenseCheck = DateTime.Now,
                        License = SecureStringHelper.ConvertToSecureString("DEMO"),
                        IsLicenseActive = true,
                    };
                }
#endif
#endif
#if PERFORMANCECHECK
                StopWatchHelper.Stop(ref watch, name, logger);
                watch = null;
#endif

            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsCheckingLicenseInfo = false);
            return info;
        }

#endregion

        #region Update check

        async Task CheckForUpdatesAsync()
        {
#if PERFORMANCECHECK
            string name = nameof(CheckForUpdatesAsync);
            Stopwatch watch = new();
            StopWatchHelper.Start(ref watch, name, logger);
#endif
            LogHelper.LogInfoThreadSave(logger, Strings.EventCheckForUpdates);
            Updater updater = new();
            updater.UpdateAvailable += Updater_UpdateAvailable;
            updater.NoUpdateAvailable += Updater_NoUpdateAvailable;
            updater.Error += Updater_Error;
            await Task.Delay(10);
            updater.Check();
#if PERFORMANCECHECK
            StopWatchHelper.Stop(ref watch, name, logger);
            watch = null;
#endif
        }

        void Updater_NoUpdateAvailable(object? sender, EventArgs e)
        {
#if DEBUG || EnhancedDebugging
            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventNoUpdateAvailable, e?.ToString() ?? "");
#endif
        }

        void Updater_Error(object? sender, EventArgs e)
        {
            LogHelper.LogErrorFormatThreadSave(logger, Strings.EventUpdateErrorFormated, e?.ToString() ?? "");
            //  Log
        }

        void Updater_UpdateAvailable(object? sender, UpdateAvailableArgs e)
        {
            DispatchManager.UpdateUIThreadSave(() =>
            {
                UpdateText = string.Format(Strings.VersionxxIsAvailable, e.Version);
                IsUpdateAvailable = true;
            });
            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventUpdateAvailableToVersionFormated, e.Version);
        }

        #endregion

        #region Config check
        async Task CheckForNewConfigAsync()
        {
            try
            {
#if PERFORMANCECHECK
                string name = nameof(CheckForNewConfigAsync);
                Stopwatch watch = new();
                StopWatchHelper.Start(ref watch, name, logger);
#endif
                if (DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.Firebase_SyncOnStartup, true))
                {
                    Func<Task> onSuccess = async () =>
                    {
                        //var settings = await FirebaseHandler.Instance.GetAppSettingsDictionaryAsync();
                        //await SettingsApp.LoadSettingsAsync(dictionary: settings);
                        // Fire an empty event to update the theme changes
                        Instance_UserDataChanged(null, new UserDataChangedEventArgs());
                        await LoadDataFromFirebase();

                        List<Material3dType> materialTypes = await DatabaseHandler.Instance.GetMaterialTypesWithChildrenAsync();
                        if (materialTypes?.Count == 0)
                        {
                            ObservableCollection<Material3dType> presetMaterialTypes = AppData.DefaultMaterialTypes.Count > 0 ?
                                AppData.DefaultMaterialTypes :
                                await FirebaseHandler.Instance.GetDefaultMaterialTypesAsync();
                            if (presetMaterialTypes?.Count == 0)
                                await DatabaseHandler.Instance.SetMaterialTypesWithChildrenAsync([.. GlobalStaticConfiguration.DefaultMaterialTypes]);
                            else
                                await DatabaseHandler.Instance.SetMaterialTypesWithChildrenAsync(presetMaterialTypes?.ToList());

                            AppData.MaterialTypes = await DatabaseHandler.Instance.GetMaterialTypesWithChildrenAsync();
                        }

                        List<Manufacturer> manufacturers = await DatabaseHandler.Instance.GetManufacturersWithChildrenAsync();
                        if (manufacturers?.Count == 0)
                        {
                            ObservableCollection<Manufacturer> presetManufacturers = AppData.DefaultManufacturers.Count > 0 ?
                                AppData.DefaultManufacturers :
                                await FirebaseHandler.Instance.GetDefaultManufacturersAsync();
                            await DatabaseHandler.Instance.SetManufacturersWithChildrenAsync(presetManufacturers?.ToList());
                            AppData.Manufacturers = await DatabaseHandler.Instance.GetManufacturersWithChildrenAsync();
                        }

                        // Get the remote config
                        FirebaseRemoteConfig config = await FirebaseHandler.Instance.GetRemoteConfigAsync();
                        await DispatchManager.UpdateUIThreadSaveAsync(() => RemoteConfig = config);
                    };
                    Func<Task> onFail = async () =>
                    {
                        if (AppData.MaterialTypes?.Count == 0)
                        {
                            AppData.MaterialTypes = GlobalStaticConfiguration.DefaultMaterialTypes;
                        }
                        await DispatchManager.UpdateUIThreadSaveAsync(() => RemoteConfig = new());
                    };
                    string user = string.Empty, password = string.Empty;

                    // Get saved account data
                    Dictionary<ApplicationSettingsKey, object> settings = await DatabaseHandler.Instance.GetSettingsDictionaryAsync(
                    [
                        ApplicationSettingsKey.Firebase_Username,
                        ApplicationSettingsKey.Firebase_Password,

                    ]);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            // General
                            user = DatabaseHandler.GetSettingsObject<string>(settings, ApplicationSettingsKey.Firebase_Username);
                            password = DatabaseHandler.GetSettingsObject<string>(settings, ApplicationSettingsKey.Firebase_Password);

                            IsLoading = false;
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(DashboardCalculatorViewModel));
                        }
                        catch (Exception exc)
                        {
                            LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                            EventManager.Instance.LogError(exc);
                        }
                    });

                    if (!string.IsNullOrEmpty(user) && !string.IsNullOrEmpty(password))
                    {
                        await LoginFirebaseWithCredentialsAsync(user, password,
                            onSuccess: onSuccess,
                            // If the login fails, try anonymous login
                            onFail: async () => await LoginFirebaseAnonymouslyAsync(onSuccess: onSuccess, onFail: onFail));
                    }
                    else
                    {
                        await LoginFirebaseAnonymouslyAsync(onSuccess: onSuccess, onFail: onFail);
                        //await LoadDataFromFirebase();
                        // If no account infos are available, login as anonymous
                        //await LoginFirebaseAnonymouslyAsync(onSuccess: onSuccess);
                    }
                    await DatabasePresetsHandler.Instance.SyncWithFirebaseAsync();
                }
#if PERFORMANCECHECK
                StopWatchHelper.Stop(ref watch, name, logger);
                watch = null;
#endif
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        #endregion

        #region Applications
        void LoadApplicationList()
        {
#if PERFORMANCECHECK
            string name = System.Reflection.MethodBase.GetCurrentMethod()?.Name ?? string.Empty;
            Stopwatch watch = new();
            StopWatchHelper.Start(ref watch, name, logger);
#endif
            // Need to add items here... if in SettingsInfo/Constructor --> same item will appear multiple times...
            bool listUpdated = false;
            AvailableApplications = DatabaseHandler.Instance.GetSettingsObject<ObservableCollection<ApplicationViewInfo>>(ApplicationSettingsKey.General_ApplicationList, []);
            if (AvailableApplications == null || AvailableApplications.Count == 0)
            {
                AvailableApplications = new ObservableCollection<ApplicationViewInfo>(ApplicationViewManager.GetList());
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.General_ApplicationList, AvailableApplications);
            }
            else
            {
                foreach (ApplicationViewInfo info in ApplicationViewManager.GetList())
                {
                    bool isInList = false;
                    foreach (ApplicationViewInfo app in AvailableApplications)
                    {
                        if (info.Name == app.Name)
                        {
                            isInList = true;
                            break;
                        }
                    }
                    if (!isInList)
                    {
                        AvailableApplications.Add(info);
                        listUpdated = true;
                    }
                }
            }
            if (listUpdated)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.General_ApplicationList, AvailableApplications);
            }

            Applications = new CollectionViewSource { Source = AvailableApplications }.View;
            Applications.SortDescriptions.Add(new SortDescription(nameof(ApplicationViewInfo.Name), ListSortDirection.Ascending)); // Always have the same order, even if it is translated...
            Applications.Filter = o =>
            {
                if (o is not ApplicationViewInfo info)
                    return false;

                if (string.IsNullOrEmpty(Search))
                    return info.IsVisible;

                Regex regex = new(@" |-");
                string search = regex.Replace(Search, "");

                // Search by TranslatedName and Name
                return info.IsVisible &&
                (regex.Replace(ApplicationViewManager.GetTranslatedNameByName(info.Name), "").IndexOf(search, StringComparison.OrdinalIgnoreCase) > -1 ||
                regex.Replace(info.Name.ToString(), "").IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0);
            };

            AvailableApplications.CollectionChanged += (sender, args) => Applications.Refresh();

            Applications.CollectionChanged += (sender, args) => Applications.Refresh();

            // Get application from settings
            SelectedApplication = Applications.SourceCollection
                .Cast<ApplicationViewInfo>()
                .FirstOrDefault(x => x.Name == DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.General_DefaultApplicationViewName, ApplicationName.Dashboard)
                );

            // Scroll into view
            if (SelectedApplication == null)
            {
                SelectedApplication = Applications.SourceCollection
                    .Cast<ApplicationViewInfo>()
                    .FirstOrDefault(x => x.Name == GlobalStaticConfiguration.General_DefaultApplicationViewName);
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.General_DefaultApplicationViewName, SelectedApplication.Name);
            }
            MainWindow.ListViewApplication.ScrollIntoView(SelectedApplication);
#if PERFORMANCECHECK
            StopWatchHelper.Stop(ref watch, name, logger);
            watch = null;
#endif
        }

        void ChangeApplicationView(ApplicationName? name, bool refresh = false)
        {
#if PERFORMANCECHECK
            string methodName = System.Reflection.MethodBase.GetCurrentMethod()?.Name ?? string.Empty;
            Stopwatch watch = new();
            StopWatchHelper.Start(ref watch, methodName, logger);
#endif
            if (!refresh && CurrentApplicationViewName == name)
                return;

            switch (CurrentApplicationViewName)
            {
                case ApplicationName.RepetierServerProDashboard:
                    _repetierDashboardView?.OnViewHide();
                    break;
            }

            // Create new view / start some functions
            switch (name)
            {
                case ApplicationName.Dashboard:
                    _dashboardView ??= new();

                    Task.Run(_dashboardView.OnViewVisibleAsync);
                    MainWindow.ContentControlApplication.Content = _dashboardView;
                    break;
                case ApplicationName.Materials:
                    _materialView ??= new();

                    Task.Run(_materialView.OnViewVisibleAsync);
                    MainWindow.ContentControlApplication.Content = _materialView;
                    break;
                case ApplicationName.Customers:
                    _customerView ??= new();

                    Task.Run(_customerView.OnViewVisibleAsync);
                    MainWindow.ContentControlApplication.Content = _customerView;
                    break;
                case ApplicationName.Calcualtions:
                    _calculationView ??= new();

                    Task.Run(_calculationView.OnViewVisibleAsync);
                    MainWindow.ContentControlApplication.Content = _calculationView;
                    break;

                case ApplicationName.Printers:
                    _printerView ??= new();

                    Task.Run(_printerView.OnViewVisibleAsync);
                    MainWindow.ContentControlApplication.Content = _printerView;
                    break;
                case ApplicationName.Worksteps:
                    _workstepView ??= new();

                    Task.Run(_workstepView.OnViewVisibleAsync);
                    MainWindow.ContentControlApplication.Content = _workstepView;
                    break;
                case ApplicationName.Files:
                    _filesView ??= new();

                    Task.Run(_filesView.OnViewVisibleAsync);
                    MainWindow.ContentControlApplication.Content = _filesView;
                    break;
                case ApplicationName.MachineHourRateCalc:
                    _machineHourView ??= new();

                    Task.Run(_machineHourView.OnViewVisibleAsync);
                    MainWindow.ContentControlApplication.Content = _machineHourView;
                    break;
                case ApplicationName.RepetierServerProDashboard:
                    _repetierDashboardView ??= new();

                    Task.Run(_repetierDashboardView.OnViewVisibleAsync);
                    MainWindow.ContentControlApplication.Content = _repetierDashboardView;
                    break;
                case ApplicationName.OctoPrintDashboard:
                    _octoPrintDashboardView ??= new();

                    Task.Run(_octoPrintDashboardView.OnViewVisibleAsync);
                    MainWindow.ContentControlApplication.Content = _octoPrintDashboardView;
                    break;
                case ApplicationName.EventLog:
                    if (_logWatcherView == null)
                    {
                        _logWatcherView = new();
                    }
                    else
                        _logWatcherView.OnViewVisible();
                    MainWindow.ContentControlApplication.Content = _logWatcherView;
                    break;
                case ApplicationName.None:
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(name), name, null);
            }
            CurrentApplicationViewName = name;
#if PERFORMANCECHECK
            StopWatchHelper.Stop(ref watch, methodName, logger);
            watch = null;
#endif
        }

        void ClearSearchOnApplicationListMinimize()
        {
            if (ExpandApplicationView)
                return;

            if (IsApplicationListOpen && IsTextBoxSearchFocused)
                return;

            if (IsApplicationListOpen && IsMouseOverApplicationList)
                return;

            Search = string.Empty;

            // Scroll into view
            MainWindow.ListViewApplication.ScrollIntoView(SelectedApplication);
        }
        #endregion

        #region Settings
        new void OpenSettings()
        {
            // Save current language code
            if (string.IsNullOrEmpty(CultureCode))
            {
                CultureCode = DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.Localization_CultureCode, GlobalStaticConfiguration.DefaultLanguageCode);
            }
            OverwriteCurrency = DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.General_OverwriteCurrencySymbol, false);

            // Init settings view
            if (_settingsView == null)
            {
                _settingsView = new SettingsView(SelectedApplication?.Name);
                MainWindow.ContentControlSettings.Content = _settingsView;
            }
            else // Change view
            {
                _settingsView.ChangeSettingsView(SelectedApplication.Name);
                _settingsView.Refresh();
            }

            // Show the view (this will hide other content)
            ShowSettingsView = true;

            // Bring window to front
            ShowWindow();
        }
        void OpenSettings(SettingsViewName name)
        {
            // Save current language code
            if (string.IsNullOrEmpty(CultureCode))
            {
                CultureCode = DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.Localization_CultureCode, GlobalStaticConfiguration.DefaultLanguageCode);
            }
            OverwriteCurrency = DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.General_OverwriteCurrencySymbol, false);

            // Init settings view
            if (_settingsView == null)
            {
                _settingsView = new SettingsView(name);
                MainWindow.ContentControlSettings.Content = _settingsView;
            }
            else // Change view
            {
                _settingsView.ChangeSettingsView(name);
                _settingsView.Refresh();
            }

            // Show the view (this will hide other content)
            ShowSettingsView = true;

            // Bring window to front
            ShowWindow();
        }

        async Task CloseSettingsAsync()
        {
            ShowSettingsView = false;
            // Ask the user to restart (if he has changed the language)
            string newCultureCode = DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.Localization_CultureCode, GlobalStaticConfiguration.DefaultLanguageCode);
            if (CultureCode != DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.Localization_CultureCode, GlobalStaticConfiguration.DefaultLanguageCode)
                || OverwriteCurrency != DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.General_OverwriteCurrencySymbol, false)
                || MainWindow.AllowsTransparency != DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.Appearance_EnableTransparency, false)
                )
            {
                ShowWindow();

                MetroDialogSettings settings = AppearanceManager.MetroDialog;
                settings.AffirmativeButtonText = Strings.RestartNow;
                settings.NegativeButtonText = Strings.RestartLater;
                settings.DefaultButtonFocus = MessageDialogResult.Affirmative;

                ConfigurationManager.Current.FixAirspace = true;

                if (await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogRestartRequiredHeadline,
                    Strings.DialogRestartRequiredContent,
                    MessageDialogStyle.AffirmativeAndNegative, settings) == MessageDialogResult.Affirmative)
                {
                    RestartApplication();
                    return;
                }
                ConfigurationManager.Current.FixAirspace = false;
            }

            // Change the transparency
            if (MainWindow.AllowsTransparency != DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.Appearance_EnableTransparency, false)
                || MainWindow.Opacity != DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.Appearance_Opacity, 1.0)
                )
            {
                MainWindow.Opacity = !MainWindow.AllowsTransparency ||
                    !DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.Appearance_EnableTransparency, false) ?
                    1 :
                    DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.Appearance_Opacity, 1.0)
                    ;
            }
            LoadApplicationList();
            ChangeApplicationView(SelectedApplication.Name, true);
        }
        #endregion

#endregion

        #region Commands

#if MEF
        #region MEF
        public ICommand LoadPluginCommand { get; set; }

        public ICommand UnloadPluginCommand { get; set; }

        #endregion
#endif

        //public ICommand ViewNewUpdateCommand => new RelayCommand(ViewNewUpdateAction);
        [RelayCommand]
        void ViewNewUpdate(object url)
        {
            try
            {
                string uri = (string)url;
                ConfirmExternalUriHelper.OpenExternalUri(uri);
                LogHelper.LogInfoFormatThreadSave(logger, Strings.EventOpenUri, uri);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand OpenWebsiteCommand => new RelayCommand(OpenWebsiteAction);
        [RelayCommand]
        void OpenWebsite(object url)
        {
            try
            {
                string uri = (string)url;
                ConfirmExternalUriHelper.OpenExternalUri(uri);
                LogHelper.LogInfoFormatThreadSave(logger, Strings.EventOpenUri, uri);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand CloseApplicationCommand => new RelayCommand(p => CloseApplication());
        [RelayCommand]
        void CloseApplication()
        {
            CloseApplicationFlag = true;
            MainWindow.Close();
        }

        //public ICommand ApplicationListMouseEnterCommand => new RelayCommand(p => ApplicationListMouseEnter());
        [RelayCommand]
        void ApplicationListMouseEnter()
        {
            IsMouseOverApplicationList = true;
        }

        //public ICommand ApplicationListMouseLeaveCommand => new RelayCommand(p => ApplicationListMouseLeave());
        [RelayCommand]
        void ApplicationListMouseLeave()
        {
            // Don't minmize the list, if the user has accidently moved the mouse while searching
            if (!IsTextBoxSearchFocused)
            {
                IsApplicationListOpen = false;
            }
            IsMouseOverApplicationList = false;
        }

        //public ICommand OpenDocsCommand => new RelayCommand(p => OpenDocsAction());
        [RelayCommand]
        void OpenDocs()
        {
            try
            {
                string uri = GlobalStaticConfiguration.DocumentationUri;
                ConfirmExternalUriHelper.OpenExternalUri(uri);
                LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventOpenUri, uri));
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand OpenDocumentationCommand => new RelayCommand(p => OpenDocumentation());
        [RelayCommand]
        void OpenDocumentation()
        {
            DocumentationManager.OpenDocumentation(ShowSettingsView ? DocumentationIdentifier.Default : DocumentationManager.GetIdentifierByAppliactionName(SelectedApplication.Name));
        }
#if !OpenSource
        [RelayCommand]
        async Task EnterLicense()
        {
            CustomDialog customDialog = new()
            {
                Title = Strings.AddLicense
            };

            NewLicenseDialogViewModel licenseViewModel = new(async instance =>
            {
                await _dialogCoordinator.HideMetroDialogAsync(this, customDialog);
                LicenseInfo licenseInfo = new()
                {
                    ID = instance.Id,
                    License = instance.License,
                    IsLicenseActive = false,
                };
                try
                {
                    bool isEnvato = LicenseManager.FormatCheckEnvato.IsMatch(SecureStringHelper.ConvertToString(licenseInfo.License));
                    if (!isEnvato)
                    {
                        Tuple<bool, string> result = await LicenseManager.ActivateLicenseWooSlAsync(licenseInfo);
                        licenseInfo.IsLicenseActive = result.Item1;
                        LogHelper.LogInfoFormatThreadSave(logger, Strings.EventLicenseCheckMessageFormated, result.Item2);
                    }

                    // Check the license
                    licenseInfo.IsLicenseActive = await LicenseManager.IsLicenseValidAsync(licenseInfo);
                    if (licenseInfo.IsLicenseActive)
                    {
                        licenseInfo.LastLicenseCheck = DateTime.Now;
                        await DispatchManager.UpdateUIThreadSaveAsync(() =>
                        {
                            LicenseManager.AddLicense(licenseInfo);
                            LicenseManager.SaveToDatabase();
                        });
                        _ = await _dialogCoordinator.ShowMessageAsync(this,
                            Strings.DialogLicenseActivationSucceededHeadline,
                            Strings.DialogLicenseActivationSucceededContent
                            );
                        DispatchManager.UpdateUIThreadSave(() => MainWindow.Title = GetMainViewTitle());
                    }
                    else
                    {
                        // Remove all existing license
                        await DispatchManager.UpdateUIThreadSaveAsync(() =>
                        {
                            for (int i = 0; i < LicenseManager.Licenses.Count; i++)
                            {
                                LicenseManager.RemoveLicense(LicenseManager.Licenses[i]);
                            }

                            if (LicenseManager.LicensesChanged)
                            {
                                LicenseManager.SaveToDatabase();
                            }
                        });
                        _ = await _dialogCoordinator.ShowMessageAsync(this,
                            Strings.DialogLicenseActivationFailedHeadline,
                            Strings.DialogLicenseActivationFailedContent
                            );
                    }
                    ChangeApplicationView(SelectedApplication.Name, true);
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.License_IsFirstStart, false);
                }
                catch (Exception exc)
                {
                    LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                    EventManager.Instance.LogError(exc);
                }
            }, async instance =>
            {
                // Use Personal License
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.License_IsFirstStart, false);
                // Remove all existing license
                await DispatchManager.UpdateUIThreadSaveAsync(() =>
                {
                    for (int i = 0; i < LicenseManager.Licenses.Count; i++)
                    {
                        LicenseManager.RemoveLicense(LicenseManager.Licenses[i]);
                    }
                    if (LicenseManager.LicensesChanged)
                    {
                        LicenseManager.SaveToDatabase();
                    }
                });
                await _dialogCoordinator.HideMetroDialogAsync(this, customDialog);
                DispatchManager.UpdateUIThreadSave(() => MainWindow.Title = GetMainViewTitle());
            });

            customDialog.Content = new NewLicenseDialog
            {
                DataContext = licenseViewModel
            };
            await _dialogCoordinator.ShowMetroDialogAsync(this, customDialog);
            await customDialog.WaitUntilUnloadedAsync();
        }
#endif
        [RelayCommand]
        void OpenApplicationList()
        {
            IsApplicationListOpen = true;
            MainWindow.TextBoxSearch.Focus();
        }

        //public ICommand OpenSettingsCommand => new RelayCommand(p => OpenSettingsAction());
        [RelayCommand]
        void OpenSettingsAction() => OpenSettings();

        //public ICommand CloseSettingsCommand => new RelayCommand(async (p) => await CloseSettingsAction());
        [RelayCommand]
        Task CloseSettings() => CloseSettingsAsync();

        //public ICommand TextBoxSearchGotKeyboardFocusCommand => new RelayCommand(p => TextBoxSearchGotKeyboardFocusAction());
        [RelayCommand]
        void TextBoxSearchGotKeyboardFocus()
        {
            IsTextBoxSearchFocused = true;
        }

        //public ICommand TextBoxSearchLostKeyboardFocusCommand => new RelayCommand(p => TextBoxSearchLostKeyboardFocus());
        [RelayCommand]
        void TextBoxSearchLostKeyboardFocus()
        {
            if (!IsMouseOverApplicationList)
            {
                IsApplicationListOpen = false;
            }
            IsTextBoxSearchFocused = false;
        }

        //public ICommand ClearSearchCommand => new RelayCommand(p => ClearSearchAction());
        [RelayCommand]
        void ClearSearch()
        {
            Search = string.Empty;
        }
        //public ICommand ShowWindowCommand => new RelayCommand(p => ShowWindow());
        [RelayCommand]
        void ShowWindow()
        {
            if (!MainWindow.IsActive)
            {
                BringWindowToFront();
            }
        }

#endregion
    }
}
