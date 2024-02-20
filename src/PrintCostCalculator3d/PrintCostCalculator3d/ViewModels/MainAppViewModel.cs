using AndreasReitberger.API.OctoPrint;
using AndreasReitberger.API.Repetier;
using AndreasReitberger.Core.Utilities;
using AndreasReitberger.Print3d.SQLite.MaterialAdditions;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models;
using PrintCostCalculator3d.Models.Database;
using PrintCostCalculator3d.Models.Dispatch;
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
    public class MainAppViewModel : ViewModelBase
#endif
    {
        #region Variables
        IDialogCoordinator _dialogCoordinator;
        readonly Logger Logger = Logger.Instance;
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

        bool _closeApplication;
        public bool CloseApplication
        {
            get => _closeApplication;
            set
            {
                if (value == _closeApplication)
                    return;
                _closeApplication = value;
                OnPropertyChanged();
            }
        }

        // Indicates a restart message, when settings changed
        string _cultureCode; // = GlobalStaticConfiguration.DefaultLanguageCode;
        public string CultureCode
        {
            get => _cultureCode;
            set
            {
                if (value == _cultureCode)
                    return;
                _cultureCode = value;
                OnPropertyChanged();
            }
        }

        bool _overwriteCurrency = false;
        public bool OverwriteCurrency
        {
            get => _overwriteCurrency;
            set
            {
                if (value == _overwriteCurrency)
                    return;
                _overwriteCurrency = value;
                OnPropertyChanged();
            }
        }

        ApplicationName? _currentApplicationViewName;


        ObservableCollection<ApplicationViewInfo> _availableApplications;

        ICollectionView _applications;
        public ICollectionView Applications
        {
            get => _applications;
            set
            {
                if (value == _applications)
                    return;
                _applications = value;
                OnPropertyChanged();
            }
        }

        public bool IsCheckingLicenseInfo
        {
            get => _isCheckingLicenseInfo;
            set
            {
                if (value == _isCheckingLicenseInfo)
                    return;
                _isCheckingLicenseInfo = value;
                OnPropertyChanged();
            }
        }
        bool _isCheckingLicenseInfo = true;

        public bool ExpandApplicationView
        {
            get => _expandApplicationView;
            set
            {
                if (value == _expandApplicationView)
                    return;

                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Application_ExpandApplicationView, value);
                }
                if (!value)
                {
                    ClearSearchOnApplicationListMinimize();
                }
                _expandApplicationView = value;
                OnPropertyChanged();
            }
        }
        bool _expandApplicationView;

        bool _isApplicationListOpen;
        public bool IsApplicationListOpen
        {
            get => _isApplicationListOpen;
            set
            {
                if (value == _isApplicationListOpen)
                    return;

                if (!value)
                {
                    ClearSearchOnApplicationListMinimize();
                }

                _isApplicationListOpen = value;
                OnPropertyChanged();
            }
        }

        bool _isTextBoxSearchFocused;
        public bool IsTextBoxSearchFocused
        {
            get => _isTextBoxSearchFocused;
            set
            {
                if (value == _isTextBoxSearchFocused)
                    return;

                if (!value)
                {
                    ClearSearchOnApplicationListMinimize();
                }
                _isTextBoxSearchFocused = value;
                OnPropertyChanged();
            }
        }

        bool _isMouseOverApplicationList;
        public bool IsMouseOverApplicationList
        {
            get => _isMouseOverApplicationList;
            set
            {
                if (value == _isMouseOverApplicationList)
                    return;

                if (!value)
                {
                    ClearSearchOnApplicationListMinimize();
                }
                _isMouseOverApplicationList = value;
                OnPropertyChanged();
            }
        }

        ApplicationViewInfo _selectedApplication;
        public ApplicationViewInfo SelectedApplication
        {
            get => _selectedApplication;
            set
            {
                if (value == _selectedApplication)
                    return;

                if (value != null)
                {
                    ChangeApplicationView(value.Name);
                }
                _selectedApplication = value;
                OnPropertyChanged();
            }
        }

        ApplicationName _filterLastViewName;
        int? _filterLastCount;

        string _search = string.Empty;
        public string Search
        {
            get => _search;
            set
            {
                if (value == _search)
                    return;

                _search = value;

                if (SelectedApplication != null)
                    _filterLastViewName = SelectedApplication.Name;

                Applications.Refresh();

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

                OnPropertyChanged();
            }
        }

        bool _searchNothingFound;
        public bool SearchNothingFound
        {
            get => _searchNothingFound;
            set
            {
                if (value == _searchNothingFound)
                    return;

                _searchNothingFound = value;
                OnPropertyChanged();
            }
        }

        bool _isUpdateAvailable;
        public bool IsUpdateAvailable
        {
            get => _isUpdateAvailable;
            set
            {
                if (value == _isUpdateAvailable)
                    return;

                _isUpdateAvailable = value;
                OnPropertyChanged();
            }
        }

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

        bool _showSettingsView;
        public bool ShowSettingsView
        {
            get => _showSettingsView;
            set
            {
                if (value == _showSettingsView)
                    return;
                _showSettingsView = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region PrintServers

        #region OctoPrint
        Guid _octoPrintLastServerId = Guid.Empty;
        public Guid OctoPrintLastServerId
        {
            get => _octoPrintLastServerId;
            set
            {
                if (_octoPrintLastServerId == value) return;
                _octoPrintLastServerId = value;
                OnPropertyChanged();
            }
        }

        ObservableCollection<OctoPrintClient> _octoPrintServers = new();
        public ObservableCollection<OctoPrintClient> OctoPrintServers
        {
            get => _octoPrintServers;
            set
            {
                if (_octoPrintServers == value) return;
                _octoPrintServers = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region RepetierServer
        Guid _repetierServerLastServerId = Guid.Empty;
        public Guid RepetierServerLastServerId
        {
            get => _repetierServerLastServerId;
            set
            {
                if (_repetierServerLastServerId == value) return;
                _repetierServerLastServerId = value;
                OnPropertyChanged();
            }
        }

        ObservableCollection<RepetierClient> _repetierServerServers = new();
        public ObservableCollection<RepetierClient> RepetierServerServers
        {
            get => _repetierServerServers;
            set
            {
                if (_repetierServerServers == value) return;
                _repetierServerServers = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #endregion

        #region Updater
        bool _includeAlphaVersions = false;
        public bool IncludeAlphaVersions
        {
            get => _includeAlphaVersions;
            set
            {
                if (value == _includeAlphaVersions)
                    return;
                _includeAlphaVersions = value;
                OnPropertyChanged();
            }
        }

        bool _includeBetaVersions = true;
        public bool IncludeBetaVersions
        {
            get => _includeBetaVersions;
            set
            {
                if (value == _includeBetaVersions)
                    return;
                _includeBetaVersions = value;
                OnPropertyChanged();
            }
        }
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

        void LicenseManager_OnLicenseStateChanged(object sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null)
            {
                return;
            }
            IsLicenseValid = e.IsLicenseValid;
            // 1
            MainWindow.Title = GetMainViewTitle();
            //MainWindow.Title = IsLicenseValid ? StaticStrings.ProductNamePro : StaticStrings.ProductName;
        }

        void EventSystem_RedirectToApplicationEvent(object sender, EventArgs e)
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

        void EventSystem_RedirectToSettingsEvent(object sender, EventArgs e)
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

                LoadApplicationList();

                // Search for updates...
                if (DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.Update_CheckForUpdatesAtStartup, true))
                {
                    List<Task> tasks = new()
                    {
                        CheckForUpdatesAsync(),
                        CheckForNewConfigAsync(),
                    };
                    // Don't await this, it keeps the tool from rendering. Process should be done in background
                    // and awaiting here is not necessary
                    //await Task.WhenAll(tasks);
                    Task.WhenAll(tasks);
                }
                InitializePrintServers();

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
                        LicenseManager.LoadFromDatabase();
#if !DEBUG
                        File.Delete(licenseFilePath);
#endif
#endif
                    }
                    else
                    {
                        LicenseManager.LoadFromDatabase();
                    }
                }
                await CheckLicenseAsync();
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

        string GetMainViewTitle() => $"{(ConfigurationManager.Current.IsAdmin ? "[{Strings.Administrator}] " : "")}{(IsLicenseValid ? StaticStrings.ProductNamePro : StaticStrings.ProductName)}";

        void InitializePrintServers()
        {
#if PERFORMANCECHECK
            string name = System.Reflection.MethodBase.GetCurrentMethod()?.Name ?? string.Empty;
            Stopwatch watch = new();
            StopWatchHelper.Start(ref watch, name, logger);
#endif
            OctoPrintLastServerId = DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.OctoPrint_LastUsedServerId, Guid.Empty);
            OctoPrintServers = DatabaseHandler.Instance.GetSettingsObject<ObservableCollection<OctoPrintClient>>(ApplicationSettingsKey.OctoPrint_Servers, new());
            if (OctoPrintServers.Count > 0)
            {
                OctoPrintClient octo = OctoPrintServers.FirstOrDefault(server => server.Id == OctoPrintLastServerId);
                OctoPrintClient.Instance = octo ?? OctoPrintServers[0];
            }

            RepetierServerLastServerId = DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.RepetierServerPro_LastUsedServerId, Guid.Empty);
            RepetierServerServers = DatabaseHandler.Instance.GetSettingsObject<ObservableCollection<RepetierClient>>(ApplicationSettingsKey.RepetierServerPro_Servers, new());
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
                    Arguments = $"--restart-pid:{Process.GetCurrentProcess().Id}"
                }
                }.Start();

                if (!closeApplication)
                {
                    return;
                }

                _closeApplication = true;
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
#if PERFORMANCECHECK
            string name = nameof(OnWindowCloseAsync);
            Stopwatch watch = new();
            StopWatchHelper.Start(ref watch, name, logger);
#endif
            if (SettingsManager.ForceRestart)
            {
                RestartApplication(false);
                CloseApplication = true;
            }

            // Hide the application to tray
            if (!CloseApplication &&
                (DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.Window_MinimizeInsteadOfTerminating, false) &&
                MainWindow.WindowState != WindowState.Minimized)
                )
            {
                e.Cancel = true;
                MainWindow.WindowState = WindowState.Minimized;
                return;
            }

            // Confirm close
            if (!CloseApplication && DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.Window_ConfirmClose, false))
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

                CloseApplication = true;
                MainWindow.Close();
                return;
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
                bool isEnvato = false;
                LicenseInfo license = await GetLicenseInfoStateAsync();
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
                                        await DispatchManager.UpdateUIThreadSaveAsync(() => LicenseManager.SaveToDatabase());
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
                                    await EnterLicenseAction();
                                }
                            }
                            else
                            {
                                await EnterLicenseAction();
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
                        await DispatchManager.UpdateUIThreadSaveAsync(() => LicenseManager.SaveToDatabase());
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
                        await EnterLicenseAction();
                    }
                }
                await DispatchManager.UpdateUIThreadSaveAsync(() => ChangeApplicationView(SelectedApplication.Name, false));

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
                IsLicenseActive = false,
            };
            try
            {
#if PERFORMANCECHECK
                string name = nameof(GetLicenseInfoStateAsync);
                Stopwatch watch = new();
                StopWatchHelper.Start(ref watch, name, logger);
#endif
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
#if NET6_0_OR_GREATER && DEBUG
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
            if (UseNewUpdateManager)
            {
                throw new NotSupportedException("This is not supported yet!");
            }
            else
            {
                Updater updater = new();
                updater.UpdateAvailable += Updater_UpdateAvailable;
                updater.NoUpdateAvailable += Updater_NoUpdateAvailable;
                updater.Error += Updater_Error;
                await Task.Delay(10);
                updater.Check();
            }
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
                        await OnLoadDataFromFirebaseAsync();

                        List<Material3dType> materialTypes = await DatabaseHandler.Instance.GetMaterialTypesWithChildrenAsync();
                        if (materialTypes?.Count == 0)
                        {
                            ObservableCollection<Material3dType> presetMaterialTypes = AppData.DefaultMaterialTypes.Count > 0 ?
                                AppData.DefaultMaterialTypes :
                                await FirebaseHandler.Instance.GetDefaultMaterialTypesAsync();
                            if (presetMaterialTypes?.Count == 0)
                                await DatabaseHandler.Instance.SetMaterialTypesWithChildrenAsync(GlobalStaticConfiguration.DefaultMaterialTypes.ToList());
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
                        await DispatchManager.UpdateINewTaskAsync(() => RemoteConfig = config);
                    };
                    Func<Task> onFail = async () =>
                    {
                        if (AppData.MaterialTypes?.Count == 0)
                        {
                            AppData.MaterialTypes = GlobalStaticConfiguration.DefaultMaterialTypes;
                        }
                        await DispatchManager.UpdateINewTaskAsync(() => RemoteConfig = new());
                    };
                    string user = string.Empty, password = string.Empty;

                    // Get saved account data
                    Dictionary<ApplicationSettingsKey, object> settings = await DatabaseHandler.Instance.GetSettingsDictionaryAsync(new()
                    {
                        ApplicationSettingsKey.Firebase_Username,
                        ApplicationSettingsKey.Firebase_Password,

                    });
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            // General
                            user = DatabaseHandler.Instance.GetSettingsObject<string>(settings, ApplicationSettingsKey.Firebase_Username);
                            password = DatabaseHandler.Instance.GetSettingsObject<string>(settings, ApplicationSettingsKey.Firebase_Password);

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
            _availableApplications = DatabaseHandler.Instance.GetSettingsObject<ObservableCollection<ApplicationViewInfo>>(ApplicationSettingsKey.General_ApplicationList, new());
            if (_availableApplications == null || _availableApplications.Count == 0)
            {
                _availableApplications = new ObservableCollection<ApplicationViewInfo>(ApplicationViewManager.GetList());
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.General_ApplicationList, _availableApplications);
            }
            else
            {
                foreach (ApplicationViewInfo info in ApplicationViewManager.GetList())
                {
                    bool isInList = false;
                    foreach (ApplicationViewInfo app in _availableApplications)
                    {
                        if (info.Name == app.Name)
                        {
                            isInList = true;
                            break;
                        }
                    }
                    if (!isInList)
                    {
                        _availableApplications.Add(info);
                        listUpdated = true;
                    }
                }
            }
            if (listUpdated)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.General_ApplicationList, _availableApplications);
            }

            Applications = new CollectionViewSource { Source = _availableApplications }.View;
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

            _availableApplications.CollectionChanged += (sender, args) => Applications.Refresh();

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

        void ChangeApplicationView(ApplicationName name, bool refresh = false)
        {
#if PERFORMANCECHECK
            string methodName = System.Reflection.MethodBase.GetCurrentMethod()?.Name ?? string.Empty;
            Stopwatch watch = new();
            StopWatchHelper.Start(ref watch, methodName, logger);
#endif
            if (!refresh && _currentApplicationViewName == name)
                return;

            switch (_currentApplicationViewName)
            {
                case ApplicationName.RepetierServerProDashboard:
                    _repetierDashboardView?.OnViewHide();
                    break;
            }

            // Create new view / start some functions
            switch (name)
            {
                case ApplicationName.Dashboard:
                    if (_dashboardView == null)
                    {
                        _dashboardView = new();
                    }

                    Task.Run(_dashboardView.OnViewVisibleAsync);
                    MainWindow.ContentControlApplication.Content = _dashboardView;
                    break;
                case ApplicationName.Materials:
                    if (_materialView == null)
                    {
                        _materialView = new();
                    }

                    Task.Run(_materialView.OnViewVisibleAsync);
                    MainWindow.ContentControlApplication.Content = _materialView;
                    break;
                case ApplicationName.Customers:
                    if (_customerView == null)
                    {
                        _customerView = new();
                    }

                    Task.Run(_customerView.OnViewVisibleAsync);
                    MainWindow.ContentControlApplication.Content = _customerView;
                    break;
                case ApplicationName.Calcualtions:
                    if (_calculationView == null)
                    {
                        _calculationView = new();
                    }

                    Task.Run(_calculationView.OnViewVisibleAsync);
                    MainWindow.ContentControlApplication.Content = _calculationView;
                    break;

                case ApplicationName.Printers:
                    if (_printerView == null)
                    {
                        _printerView = new();
                    }

                    Task.Run(_printerView.OnViewVisibleAsync);
                    MainWindow.ContentControlApplication.Content = _printerView;
                    break;
                case ApplicationName.Worksteps:
                    if (_workstepView == null)
                    {
                        _workstepView = new();
                    }

                    Task.Run(_workstepView.OnViewVisibleAsync);
                    MainWindow.ContentControlApplication.Content = _workstepView;
                    break;
                case ApplicationName.Files:
                    if (_filesView == null)
                    {
                        _filesView = new();
                    }

                    Task.Run(_filesView.OnViewVisibleAsync);
                    MainWindow.ContentControlApplication.Content = _filesView;
                    break;
                case ApplicationName.MachineHourRateCalc:
                    if (_machineHourView == null)
                    {
                        _machineHourView = new();
                    }

                    Task.Run(_machineHourView.OnViewVisibleAsync);
                    MainWindow.ContentControlApplication.Content = _machineHourView;
                    break;
                case ApplicationName.RepetierServerProDashboard:
                    if (_repetierDashboardView == null)
                    {
                        _repetierDashboardView = new();
                    }

                    Task.Run(_repetierDashboardView.OnViewVisibleAsync);
                    MainWindow.ContentControlApplication.Content = _repetierDashboardView;
                    break;
                case ApplicationName.OctoPrintDashboard:
                    if (_octoPrintDashboardView == null)
                    {
                        _octoPrintDashboardView = new();
                    }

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
            _currentApplicationViewName = name;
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
        void OpenSettings()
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
                _settingsView = new SettingsView(SelectedApplication.Name);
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
            ShowWindowAction();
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
            ShowWindowAction();
        }

        async Task CloseSettings()
        {
            ShowSettingsView = false;
            // Ask the user to restart (if he has changed the language)
            string newCultureCode = DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.Localization_CultureCode, GlobalStaticConfiguration.DefaultLanguageCode);
            if (CultureCode != DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.Localization_CultureCode, GlobalStaticConfiguration.DefaultLanguageCode)
                || OverwriteCurrency != DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.General_OverwriteCurrencySymbol, false)
                || MainWindow.AllowsTransparency != DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.Appearance_EnableTransparency, false)
                )
            {
                ShowWindowAction();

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

        public ICommand ViewNewUpdateCommand => new RelayCommand(ViewNewUpdateAction);
        void ViewNewUpdateAction(object url)
        {
            try
            {
                if (UseNewUpdateManager)
                {
                    throw new NotSupportedException("This is not supported yet!");
                }
                else
                {
                    string uri = (string)url;
                    ConfirmExternalUriHelper.OpenExternalUri(uri);
                    LogHelper.LogInfoFormatThreadSave(logger, Strings.EventOpenUri, uri);
                }

            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand OpenWebsiteCommand => new RelayCommand(OpenWebsiteAction);
        void OpenWebsiteAction(object url)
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

        public ICommand CloseApplicationCommand => new RelayCommand(p => CloseApplicationAction());
        void CloseApplicationAction()
        {
            _closeApplication = true;
            MainWindow.Close();
        }

        public ICommand ApplicationListMouseEnterCommand => new RelayCommand(p => ApplicationListMouseEnterAction());
        void ApplicationListMouseEnterAction()
        {
            IsMouseOverApplicationList = true;
        }

        public ICommand ApplicationListMouseLeaveCommand => new RelayCommand(p => ApplicationListMouseLeaveAction());

        void ApplicationListMouseLeaveAction()
        {
            // Don't minmize the list, if the user has accidently moved the mouse while searching
            if (!IsTextBoxSearchFocused)
            {
                IsApplicationListOpen = false;
            }
            IsMouseOverApplicationList = false;
        }
        public ICommand OpenDocsCommand => new RelayCommand(p => OpenDocsAction());
        void OpenDocsAction()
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

        public ICommand OpenDocumentationCommand => new RelayCommand(p => OpenDocumentationAction());
        void OpenDocumentationAction()
        {
            DocumentationManager.OpenDocumentation(ShowSettingsView ? DocumentationIdentifier.Default : DocumentationManager.GetIdentifierByAppliactionName(SelectedApplication.Name));
        }

        public ICommand EnterLicenseCommand => new RelayCommand(async (p) => await EnterLicenseAction());
        async Task EnterLicenseAction()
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

        public ICommand OpenApplicationListCommand => new RelayCommand(p => OpenApplicationListAction());
        void OpenApplicationListAction()
        {
            IsApplicationListOpen = true;
            MainWindow.TextBoxSearch.Focus();
        }

        public ICommand OpenSettingsCommand => new RelayCommand(p => OpenSettingsAction());
        void OpenSettingsAction()
        {
            OpenSettings();
        }

        public ICommand CloseSettingsCommand => new RelayCommand(async (p) => await CloseSettingsAction());
        async Task CloseSettingsAction()
        {
            await CloseSettings();
        }

        public ICommand TextBoxSearchGotKeyboardFocusCommand => new RelayCommand(p => TextBoxSearchGotKeyboardFocusAction());
        void TextBoxSearchGotKeyboardFocusAction()
        {
            IsTextBoxSearchFocused = true;
        }

        public ICommand TextBoxSearchLostKeyboardFocusCommand => new RelayCommand(p => TextBoxSearchLostKeyboardFocusAction());
        void TextBoxSearchLostKeyboardFocusAction()
        {
            if (!IsMouseOverApplicationList)
            {
                IsApplicationListOpen = false;
            }
            IsTextBoxSearchFocused = false;
        }

        public ICommand ClearSearchCommand => new RelayCommand(p => ClearSearchAction());
        void ClearSearchAction()
        {
            Search = string.Empty;
        }
        public ICommand ShowWindowCommand => new RelayCommand(p => ShowWindowAction());
        void ShowWindowAction()
        {
            if (!MainWindow.IsActive)
            {
                BringWindowToFront();
            }
        }

        #endregion
    }
}
