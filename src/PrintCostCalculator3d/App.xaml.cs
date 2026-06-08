using AndreasReitberger.API.OctoPrint;
using AndreasReitberger.API.Repetier;
using log4net;
#if AppCenter
using Microsoft.AppCenter.Analytics;
using Microsoft.AppCenter.Crashes;
using Microsoft.AppCenter;
using PrintCostCalculator3d.Models.AppCenter;
#endif
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Database;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Models.Syncfusion;
using PrintCostCalculator3d.Properties;
using PrintCostCalculator3d.Resources.Localization;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Threading;
using EventManager = PrintCostCalculator3d.Models.EventLogger.EventManager;

namespace PrintCostCalculator3d
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App
    {
        #region Variables
        const string GUID = "6A3F34B2-161F-4F70-A8BC-A19C40F79CFD";

        Mutex? _mutex;
        DispatcherTimer? _dispatcherTimer;

        static readonly ILog logger = LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);
        readonly SharedLicenseManager LicenseManager = SharedLicenseManager.Instance;

        bool _singleInstanceClose;
        #endregion

        #region Properties
        bool _isLicenseValid = false;
        public bool IsLicenseValid
        {
            get => _isLicenseValid;
            set
            {
                if (_isLicenseValid == value) return;
                _isLicenseValid = value;
            }
        }
        #endregion

        #region Constructor
        public App()
        {
            ShutdownMode = ShutdownMode.OnLastWindowClose;
        }
        #endregion

        #region Methods

        //async void Application_Startup(object? sender, StartupEventArgs e)
        void Application_Startup(object? sender, StartupEventArgs e)
        {
            try
            {
#if DEBUG
                _ = new BindingErrorListener(msg =>
                {
                    //Debugger.Break();
                });
#endif
                // Register Syncfusion license
                Syncfusion.Licensing.SyncfusionLicenseProvider.RegisterLicense(SyncfusionLicenseManager.LicenseKey());
                ConfigurationManager.Detect();
                AssemblyManager.Load();

                // Load application settings (profiles/Profiles/clients are loaded when needed)
                try
                {
                    // Update integrated settings %LocalAppData%\{AssemblyName} (custom settings path)
                    if (Settings.Default.UpgradeRequired)
                    {
                        Settings.Default.Upgrade();
                        Settings.Default.UpgradeRequired = false;
                    }

                    SettingsManager.Load();
                    if (AssemblyManager.Current.Version > new Version(SettingsManager.Current.SettingsVersion))
                    {
                        SettingsManager.Update(
                            AssemblyManager.Current.Version,
                            new Version(SettingsManager.Current.SettingsVersion)
                            );
                    }
                }
                catch (InvalidOperationException exc)
                {
                    SettingsManager.InitDefault();
                    ConfigurationManager.Current.ShowSettingsResetNoteOnStartup = true;
                    Models.EventLogger.EventManager.Instance.LogError(exc);
                    LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                }

                string dataPath = SettingsManager.Current.Database_PathData;
                string database = string.Empty;
                try
                {
                    database = DatabaseHandler.GetDatabaseFilePath(DatabaseKind.Data);
                    if (!File.Exists(database))
                    {
                        FileInfo fileInfo = new(database);
                        if (!Directory.Exists(fileInfo.DirectoryName))
                        {
                            string oldPath = Path.Combine(
                                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                                "3dPrintCostCalculator2",
                                GlobalStaticConfiguration.Database_FolderName,
                                $"{GlobalStaticConfiguration.Database_DataStorageFile}.{GlobalStaticConfiguration.Database_FileExtension}");
                            if (File.Exists(oldPath))
                            {
                                string target = SettingsManager.GetDefaultSettingsRootLocation();

                                FileHelper.CopyFilesRecursively(Path.Combine(
                                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                                "3dPrintCostCalculator2"), target);
                            }
                            else
                            {
                                Directory.CreateDirectory(fileInfo?.DirectoryName);
                            }
                        }
                    }
                    DatabaseHandler.Instance = new DatabaseHandler(database);
                    if (DatabaseHandler.Instance.IsInitialized)
                    {
                        try
                        {
                            // Try to update the tables if needed
                            //DatabaseHandler.Instance.UpdateTable(typeof(Calculation3d));
                            /*
                            Task.Run(async () =>
                            {
                                try
                                {
                                    // New client is not compatible with the old json structure...
                                    await DatabaseHandler.Instance.SetSettingsAsync(ApplicationSettingsKey.RepetierServerPro_Servers, new List<RepetierClient>());
                                    await DatabaseHandler.Instance.SetSettingsAsync(ApplicationSettingsKey.OctoPrint_Servers, new List<OctoPrintClient>());
                                }
                                catch (Exception) { }
                            });
                            */
                        }
                        catch (Exception exc)
                        {
                            EventManager.Instance.LogError(exc);
                        }
                        LogHelper.LogInfoThreadSave(logger, $"Database successfully initialized: {database}");
                        //EventManager.Instance.LogInfo(new AppInfoEvent() { Message = $"Database successfully initialized: {database}" });
                    }
                    // Presets
                    database = DatabaseHandler.GetDatabaseFilePath(DatabaseKind.Presets);
                    DatabasePresetsHandler.Instance = new DatabasePresetsHandler(database);
                    if (DatabasePresetsHandler.Instance.IsInitialized)
                    {
                        LogHelper.LogInfoThreadSave(logger, $"Presets database successfully initialized: {database}");
                        //EventManager.Instance.LogInfo(new AppInfoEvent() { Message = $"Presets database successfully initialized: {database}" });
                        //await DatabasePresetsHandler.Instance.SyncWithFirebaseAsync();
                    }
                }
                catch (Exception exc)
                {
                    //var tables = DatabaseHandler.Instance.GetTableMappings(database);
                    //var attributes = tables.FirstOrDefault(mapping => mapping.TableName == "calculationattributes");
                    //await DatabaseHandler.Instance.ClearTableAsync(attributes);
                    //await DatabaseHandler.Instance.TryDropTableAsync(attributes);
                    LogHelper.LogErrorThreadSave(logger, $"Database failed to initialize: {dataPath}\nException: {exc.Message}");
                    Models.EventLogger.EventManager.Instance.LogError(exc);
                }
                // Load localization (requires settings to be loaded first)               
                string cultureCode = DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.Localization_CultureCode, GlobalStaticConfiguration.DefaultLanguageCode);
                bool overwriteCurrencySymbol = DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.General_OverwriteCurrencySymbol, false);

                CultureInfo culture = LocalizationManager.GetInstance(cultureCode).Culture;
                if (overwriteCurrencySymbol)
                {
                    culture = new CultureInfo(culture.Name, true);
                    culture.NumberFormat.CurrencySymbol = DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.General_CurrencySymbol, GlobalStaticConfiguration.DefaultCurrencySymbol);

                    string overwriteCultureCode = DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.General_OverwriteCultureCode, GlobalStaticConfiguration.DefaultLanguageCode);
                    CultureInfo? temp = CultureInfo
                                .GetCultures(CultureTypes.AllCultures)
                                .Where(c => !c.IsNeutralCulture && c.Name == overwriteCultureCode).FirstOrDefault();

                    bool overwriteNumberFormats = DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.General_OverwriteNumberFormats, false);
                    if (overwriteNumberFormats)
                    {
                        culture.NumberFormat = temp.NumberFormat;
                    }
                    if (temp is not null && !string.IsNullOrEmpty(overwriteCultureCode))
                    {
                        FrameworkElement.LanguageProperty.OverrideMetadata(
                        typeof(FrameworkElement),
                        new FrameworkPropertyMetadata(
                            XmlLanguage.GetLanguage(
                            temp.IetfLanguageTag)));
                    }
                    else
                    {
                        FrameworkElement.LanguageProperty.OverrideMetadata(
                        typeof(FrameworkElement),
                        new FrameworkPropertyMetadata(
                            XmlLanguage.GetLanguage(
                            culture.IetfLanguageTag)));
                    }
                }
                else
                {
                    FrameworkElement.LanguageProperty.OverrideMetadata(
                        typeof(FrameworkElement),
                        new FrameworkPropertyMetadata(
                            XmlLanguage.GetLanguage(
                            culture.IetfLanguageTag)));
                }

                Strings.Culture = culture;
                Thread.CurrentThread.CurrentCulture = culture;
                Thread.CurrentThread.CurrentUICulture = culture;

                // Create mutex
                _mutex = new Mutex(true, "{" + GUID + "}");
                bool mutexIsAcquired = _mutex.WaitOne(TimeSpan.Zero, true);
                if (mutexIsAcquired)
                {
                    _mutex.ReleaseMutex();
                }

                bool multipleInstances = DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.Window_MultipleInstances, false);
                if (multipleInstances || mutexIsAcquired)
                {
                    int backgroundJobInterval = DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.General_BackgroundJobInterval, 0);
                    if (backgroundJobInterval != 0)
                    {
                        _dispatcherTimer = new DispatcherTimer
                        {
                            Interval = TimeSpan.FromMinutes(backgroundJobInterval)
                        };

                        _dispatcherTimer.Tick += DispatcherTimer_Tick;
                        _dispatcherTimer.Start();
                    }
                    StartupUri = new Uri($"{nameof(MainWindow)}.xaml", UriKind.Relative);
                }
                else
                {
                    // Bring the already running application into the foreground
                    SingleInstance.PostMessage((IntPtr)SingleInstance.HWND_BROADCAST, SingleInstance.WM_SHOWME, IntPtr.Zero, IntPtr.Zero);
                    _singleInstanceClose = true;
                    Shutdown();
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        void DispatcherTimer_Tick(object? sender, EventArgs e)
        {
            Save();
        }
        void Application_Exit(object? sender, ExitEventArgs e)
        {
            // Save settings, when the application is normally closed
            if (_singleInstanceClose)
                return;
            _dispatcherTimer?.Stop();
            // Ref: https://github.com/helix-toolkit/helix-toolkit/issues/2265
            GlobalStaticConfiguration.DefaulftEffectManager?.Dispose();
            GlobalStaticConfiguration.DefaulftEffectManager = null;
            Save();
        }

        void Save()
        {
            // Save local settings (custom settings path in AppData/Local)
            Settings.Default.Save();
            if (CredentialManager.CredentialsChanged)
                CredentialManager.Save();
#if !OpenSource
            if (LicenseManager.LicensesChanged)
                LicenseManager.SaveToDatabase();
#endif
        }
        #endregion

        #region Overrides
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
#if AppCenter && WINDOWS10_0_17763_0_OR_GREATER
            AppCenter.Start(
                $"{AppCenterKeyManager.WindowsKey()}"
                , typeof(Analytics), typeof(Crashes));
#endif
        }

        protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
        {
            base.OnSessionEnding(e);
            e.Cancel = true;
            Shutdown();
        }
        #endregion
    }
}
