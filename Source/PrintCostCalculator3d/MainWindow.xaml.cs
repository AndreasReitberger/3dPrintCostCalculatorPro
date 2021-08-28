using AndreasReitberger;
using AndreasReitberger.Utilities;
using HelixToolkit.Wpf.SharpDX.Utilities;
using log4net;
using PrintCostCalculator3d.Models;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Models.Documentation;
using PrintCostCalculator3d.Models.nUpdate;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Models.Update;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using PrintCostCalculator3d.ViewModels;
using PrintCostCalculator3d.Views;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Data;
using System.Windows.Input;

namespace PrintCostCalculator3d
{
    /// <summary>
    /// Interaktionslogik für MainWindow.xaml
    /// </summary>
    public partial class MainWindow : INotifyPropertyChanged
    {

        #region PropertyChangedEventHandler
        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
        #endregion

        #region Variables
        //Needed to log events
        readonly Logger Logger = Logger.Instance;
        static readonly ILog logger = LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);
        static readonly NVOptimusEnabler nvEnabler = new();
        //FirebaseHandler FirebaseHandler;
        SharedLicenseManager LicenseManager;
        #endregion

        #region Properties
        readonly bool _isLoading;
        //bool _isInTray;
        bool _closeApplication;

        bool _isLicenseValid = false;
        public bool IsLicenseValid
        {
            get => _isLicenseValid;
            set
            {
                if (_isLicenseValid == value) return;
                _isLicenseValid = value;
                OnPropertyChanged();
            }
        }

        // Indicates a restart message, when settings changed
        string _cultureCode;

        bool _overwriteCurrency = false;

        ObservableCollection<ApplicationViewInfo> _Applications;
        public ICollectionView Applications { get; set; }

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

                if (!_isLoading)
                    SettingsManager.Current.ExpandApplicationView = value;

                if (!value)
                    ClearSearchOnApplicationListMinimize();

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
                    ClearSearchOnApplicationListMinimize();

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
                    ClearSearchOnApplicationListMinimize();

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
                    ClearSearchOnApplicationListMinimize();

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
                    ChangeApplicationView(value.Name);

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

        ObservableCollection<OctoPrintServer> _octoPrintServers = new();
        public ObservableCollection<OctoPrintServer> OctoPrintServers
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

        ObservableCollection<RepetierServerPro> __repetierServerServers = new();
        public ObservableCollection<RepetierServerPro> RepetierServerServers
        {
            get => __repetierServerServers;
            set
            {
                if (__repetierServerServers == value) return;
                __repetierServerServers = value;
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

        #region Constructor, window load and close events
        public MainWindow()
        {
            try
            {
                _isLoading = true;

                InitializeComponent();

                DataContext = this;

                // Load appearance
                AppearanceManager.Load();

                // Transparency
                if (SettingsManager.Current.Appearance_EnableTransparency)
                {
                    AllowsTransparency = true;
                    Opacity = SettingsManager.Current.Appearance_Opacity;

                    ConfigurationManager.Current.IsTransparencyEnabled = true;
                }

                LoadApplicationList();

                // Load settings
                ExpandApplicationView = SettingsManager.Current.ExpandApplicationView;

                // Register some events
                EventSystem.RedirectToApplicationEvent += EventSystem_RedirectToApplicationEvent;
                EventSystem.RedirectToSettingsEvent += EventSystem_RedirectToSettingsEvent;
                SettingsManager.Current.PropertyChanged += SettingsManager_PropertyChanged;

                // Load settings
                ExpandApplicationView = SettingsManager.Current.ExpandApplicationView;
                UseNewUpdateManager = SettingsManager.Current.Update_UseNewUpdater;
                IncludeAlphaVersions = SettingsManager.Current.Update_IncludeAlphaVersions;
                IncludeBetaVersions = SettingsManager.Current.Update_IncludeBetaVersions;
                //ChangeApplicationView(ApplicationViewManager.Name.PrintJobs, true);
                //ChangeApplicationView(ApplicationViewManager.Name.MassSearchAndReplace, true);

                // Set windows title if admin
                if (ConfigurationManager.Current.IsAdmin)
                {
                    Title = $"[{"Administrator"}] {Title}";
                    logger.Debug(string.Format(Strings.EventUserIsAdministratorFormated, Environment.UserName));
                }
                _isLoading = false;

                logger.Info(Strings.EventApplicationStartup);
            }
            catch (Exception exc)
            {
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
            }
        }

        // Hide window after it shows up... not nice, but otherwise the hotkeys do not work
        protected override async void OnContentRendered(EventArgs e)
        {
            base.OnContentRendered(e);

            try
            {

                if (ConfigurationManager.Current.ShowSettingsResetNoteOnStartup)
                {
                    var settings = AppearanceManager.MetroDialog;
                    settings.AffirmativeButtonText = Strings.OK;

                    ConfigurationManager.Current.FixAirspace = true;

                    await this.ShowMessageAsync(Strings.SettingsReseted, Strings.SettingsFileNotFoundOrCorrupted, MessageDialogStyle.Affirmative, settings);

                    ConfigurationManager.Current.FixAirspace = false;
                }

                // EULA
                if (SettingsManager.Current.ShowEULAOnStartup)
                {
                    //AgreeEulaAction();
                }

                // Search for updates...
                if (SettingsManager.Current.Update_CheckForUpdatesAtStartup)
                {
                    List<Task> tasks = new()
                    {
                        CheckForUpdates(),
                        CheckForNewConfig(),
                    };
                    await Task.WhenAll(tasks);
                    //await CheckForUpdates();
                    //await CheckForNewConfig();
                }

                InitializePrintServers();

                await CheckLicense();
                ChangeApplicationView(SelectedApplication.Name, true);
                //CheckForUpdates();
            }
            catch (Exception exc)
            {
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
            }
        }

        void InitializePrintServers()
        {
            OctoPrintLastServerId = SettingsManager.Current.OctoPrint_LastUsedServerId;
            OctoPrintServers = SettingsManager.Current.OctoPrintServers;
            if(OctoPrintServers.Count > 0)
            {
                var octo = OctoPrintServers.FirstOrDefault(server => server.Id == OctoPrintLastServerId);
                OctoPrintServer.Instance = octo ?? OctoPrintServers[0];
            }
            RepetierServerLastServerId = SettingsManager.Current.RepetierServerPro_LastUsedServerId;
            RepetierServerServers = SettingsManager.Current.RepetierServerProServers;
            if (RepetierServerServers.Count > 0)
            {
                var repetier = RepetierServerServers.FirstOrDefault(server => server.Id == RepetierServerLastServerId);
                RepetierServerPro.Instance = repetier ?? RepetierServerServers[0];
            }
        }

        void BringWindowToFront()
        {
            if (WindowState == WindowState.Minimized)
                WindowState = WindowState.Normal;

            Activate();
        }
        async Task CheckLicense()
        {
            LicenseManager = SharedLicenseManager.Instance;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
            if (!LicenseManager.IsLoaded)
            {
                LicenseManager.Load(SecureStringHelper.ConvertToSecureString(":-CjWu6g8smE ^< h@"));
            }
            // If a license was found
            if (LicenseManager.Licenses.Count > 0)
            {
                IsCheckingLicenseInfo = true;
                // Get license
                LicenseInfo curLic = LicenseManager.Licenses[0];
                bool isEnvato = LicenseManager.FormatCheckEnvato.IsMatch(SecureStringHelper.ConvertToString(curLic.License));

                curLic.isValid = LicenseManager.IsLicenseValid(curLic);

                if (!curLic.isValid)
                {
                    if (!isEnvato)
                    {
                        // Ask to re-activate
                        var dialogRes = await this.ShowMessageAsync(Strings.DialogLicenseDeactivatedRemoteHeadline,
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
                            bool res = LicenseManager.ActivateLicenseWooSl(out string mes, curLic);
                            if (res)
                            {
                                curLic.isValid = true;
                                curLic.LastLicenseCheck = DateTime.Now;
                                LicenseManager.Save();
                            }
                            else if (curLic.LastLicenseCheck < DateTime.Now.AddDays(-2))
                            {
                                curLic.isValid = true;
                            }
                            else
                                curLic.isValid = false;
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
                else
                {
                    //curLic.isValid = false;
                    curLic.LastLicenseCheck = DateTime.Now;
                    LicenseManager.Save();
                }
                LicenseManager.LicensesIsValid = curLic.isValid;
                if (curLic.isValid)
                {
                    Title = StaticStrings.ProductNamePro;
                }
            }
            else
            {
                IsCheckingLicenseInfo = false;
                if (SettingsManager.Current.License_IsFirstStart)
                {
                    await EnterLicenseAction();
                    /*
                    if(EnterLicenseCommand.CanExecute(null))
                        EnterLicenseCommand.Execute(null);
                    */
                }
            }
            ChangeApplicationView(SelectedApplication.Name, true);
            IsCheckingLicenseInfo = false;
        }

        void LicenseManager_OnLicenseStateChanged(object sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null)
            {
                return;
            }
            IsLicenseValid = e.IsLicenseValid;
            Title = IsLicenseValid ? StaticStrings.ProductNamePro : StaticStrings.ProductName;
        }
        #endregion

        #region Update check

        async Task CheckForUpdates()
        {
            if (UseNewUpdateManager)
            {
                var nUpdater = NUpdateManager.Instance;
                nUpdater.IncludeAlphaVersions = IncludeAlphaVersions;
                nUpdater.IncludeBetaVersions = IncludeBetaVersions;

                nUpdater.UpdateAvailable += Updater_UpdateAvailable;
                nUpdater.Error += Updater_Error;
                await nUpdater.SearchForUpdatesAsync();
                //var nUpdater = new nUpdateManager();
                //nUpdater.ShowUpdateUi();
            }
            else
            {
                var updater = new Updater();
                updater.UpdateAvailable += Updater_UpdateAvailable;
                updater.Error += Updater_Error;
                updater.Check();
            }
        }

        static void Updater_Error(object sender, EventArgs e)
        {
            //logger.ErrorFormat(Strings.EventUpdateErrorFormated, e.ToString());
            //  Log
        }

        void Updater_UpdateAvailable(object sender, UpdateAvailableArgs e)
        {
            UpdateText = string.Format(Strings.VersionxxIsAvailable, e.Version);
            IsUpdateAvailable = true;
            if(UseNewUpdateManager && false)
            {
                var manager = NUpdateManager.Instance;
                manager.ShowUpdateUi();
            }
        }

        #endregion

        #region Config check
        async Task CheckForNewConfig()
        {
            await Task.Delay(1);
            return;
            //FirebaseHandler = FirebaseHandler.Instance ?? new FirebaseHandler(GlobalStaticConfiguration.Firebase_AuthKey);
            //await FirebaseHandler.CheckForNewConfig();
        }
        #endregion

        #region ICommands & Actions
        public ICommand ViewNewUpdateCommand => new RelayCommand(ViewNewUpdateAction);

        void ViewNewUpdateAction(object url)
        {
            try
            {
                if(UseNewUpdateManager)
                {
                    var nUpdater = NUpdateManager.Instance;
                    nUpdater.ShowUpdateUi();
                }
                else
                {
                    Process.Start((string)url);
                    logger.InfoFormat(Strings.EventOpenUri, (string)url);
                }
                
            }
            catch(Exception exc)
            {
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
            }
        }
        public ICommand OpenWebsiteCommand => new RelayCommand(OpenWebsiteAction);

        static void OpenWebsiteAction(object url)
        {
            try
            {
                Process.Start((string)url);
                logger.InfoFormat(Strings.EventOpenUri, (string)url);
            }
            catch(Exception exc)
            {
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
            }
        }
        public ICommand CloseApplicationCommand
        {
            get { return new RelayCommand(p => CloseApplicationAction()); }
        }

        void CloseApplicationAction()
        {
            _closeApplication = true;
            Close();
        }

        void RestartApplication(bool closeApplication = true)
        {
            try
            {
                new Process
                {
                    StartInfo =
                {
                    FileName = Models.Settings.ConfigurationManager.Current.ApplicationFullName,
                    Arguments = $"--restart-pid:{Process.GetCurrentProcess().Id}"
                }
                }.Start();

                if (!closeApplication)
                    return;

                _closeApplication = true;
                Close();
            }
            catch (Exception exc)
            {
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
            }
        }

        public ICommand ApplicationListMouseEnterCommand
        {
            get { return new RelayCommand(p => ApplicationListMouseEnterAction()); }
        }

        void ApplicationListMouseEnterAction()
        {
            IsMouseOverApplicationList = true;
        }

        public ICommand ApplicationListMouseLeaveCommand
        {
            get { return new RelayCommand(p => ApplicationListMouseLeaveAction()); }
        }

        void ApplicationListMouseLeaveAction()
        {
            // Don't minmize the list, if the user has accidently moved the mouse while searching
            if (!IsTextBoxSearchFocused)
                IsApplicationListOpen = false;

            IsMouseOverApplicationList = false;
        }
        public ICommand OpenDocsCommand
        {
            get => new RelayCommand(p => OpenDocsAction());
        }
        void OpenDocsAction()
        {
            try
            {
                Process.Start(GlobalStaticConfiguration.documentationUri);
                logger.Info(string.Format(Strings.EventOpenUri, GlobalStaticConfiguration.documentationUri));
            }
            catch(Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }
        public ICommand OpenDocumentationCommand
        {
            get { return new RelayCommand(p => OpenDocumentationAction()); }
        }

        void OpenDocumentationAction()
        {
            DocumentationManager.OpenDocumentation(ShowSettingsView ? DocumentationIdentifier.Default : DocumentationManager.GetIdentifierByAppliactionName(SelectedApplication.Name));
        }

        public ICommand EnterLicenseCommand
        {
            get => new RelayCommand(async(p) => await EnterLicenseAction());
        }

        async Task EnterLicenseAction()
        {
            
            var customDialog = new CustomDialog
            {
                Title = Strings.AddLicense
            };

            var licenseViewModel = new LicenseViewModel(instance =>
            {
                this.HideMetroDialogAsync(customDialog);

                var licenseInfo = new LicenseInfo
                {
                    ID = instance.Id,
                    License = instance.License,
                    isValid = false,
                };
                try
                {
                    bool isEnvato = LicenseManager.FormatCheckEnvato.IsMatch(SecureStringHelper.ConvertToString(licenseInfo.License));
                    if (!isEnvato)
                    {
                        licenseInfo.isValid = LicenseManager.ActivateLicenseWooSl(out string mes, licenseInfo);
                        logger.InfoFormat(Strings.EventLicenseCheckMessageFormated, mes);
                    }

                    // Check the license
                    licenseInfo.isValid = LicenseManager.IsLicenseValid(licenseInfo);
                    if (licenseInfo.isValid)
                    {
                        licenseInfo.LastLicenseCheck = DateTime.Now;
                        LicenseManager.AddLicense(licenseInfo);
                        //SettingsManager.Save();
                        LicenseManager.Save();
                        Title = StaticStrings.ProductNamePro;
                        this.ShowMessageAsync(Strings.DialogLicenseActivationSucceededHeadline, Strings.DialogLicenseActivationSucceededContent);
                    }
                    else
                    {
                        // Remove all existing license
                        for (int i = 0; i < LicenseManager.Licenses.Count; i++)
                            LicenseManager.RemoveLicense(LicenseManager.Licenses[i]);
                        if (LicenseManager.LicensesChanged)
                            LicenseManager.Save();
                        this.ShowMessageAsync(Strings.DialogLicenseActivationFailedHeadline, Strings.DialogLicenseActivationFailedContent);
                    }
                    ChangeApplicationView(SelectedApplication.Name, true);
                    SettingsManager.Current.License_IsFirstStart = false;
                    SettingsManager.Save();
                }
                catch(Exception exc)
                {
                    logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
                }
            }, instance =>
            {
                // Use Personal License
                SettingsManager.Current.License_IsFirstStart = false;
                // Remove all existing license
                for (int i = 0; i < LicenseManager.Licenses.Count; i++)
                    LicenseManager.RemoveLicense(LicenseManager.Licenses[i]);
                if (LicenseManager.LicensesChanged)
                    LicenseManager.Save();
                SettingsManager.Save();
                //OnPropertyChanged(nameof())
                this.HideMetroDialogAsync(customDialog);
                Title = StaticStrings.ProductName;
            });

            customDialog.Content = new LicenseDialog
            {
                DataContext = licenseViewModel
            };

            await this.ShowMetroDialogAsync(customDialog);
        }
        public ICommand AgreeEulaCommand
        {
            get => new RelayCommand(async(p) => await EnterLicenseAction());
        }

        async Task AgreeEulaAction()
        {

            CustomDialog customDialog = new()
            {
                Title = Strings.AddLicense
            };

            LicenseViewModel licenseViewModel = new(instance =>
            {
                _ = this.HideMetroDialogAsync(customDialog);

                LicenseInfo licenseInfo = new()
                {
                    ID = instance.Id,
                    License = instance.License
                };
                try
                {
                    if (true)
                    {
                        bool res = LicenseManager.ActivateLicenseWooSl(out string mes, licenseInfo);
                        if (res)
                        {
                            LicenseManager.AddLicense(licenseInfo);
                            LicenseManager.Save();
                            _ = this.ShowMessageAsync(Strings.DialogLicenseActivationSucceededHeadline, Strings.DialogLicenseActivationSucceededContent);
                        }
                        else
                        {
                            // Remove all existing license
                            for (int i = 0; i < LicenseManager.Licenses.Count; i++)
                            {
                                LicenseManager.RemoveLicense(LicenseManager.Licenses[i]);
                            }
                            if (LicenseManager.LicensesChanged)
                            {
                                LicenseManager.Save();
                            }
                            _ = this.ShowMessageAsync(Strings.DialogLicenseActivationFailedHeadline, Strings.DialogLicenseActivationFailedContent);
                        }

                        SettingsManager.Current.License_IsFirstStart = false;
                        SettingsManager.Save();
                    }
                }
                catch(Exception exc)
                {
                    logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                }
            }, instance =>
            {
                // Use Personal License
                SettingsManager.Current.License_IsFirstStart = false;
                // Remove all existing license
                for (int i = 0; i < LicenseManager.Licenses.Count; i++)
                {
                    LicenseManager.RemoveLicense(LicenseManager.Licenses[i]);
                }

                if (LicenseManager.LicensesChanged)
                {
                    LicenseManager.Save();
                }

                SettingsManager.Save();
                //OnPropertyChanged(nameof())
                _ = this.HideMetroDialogAsync(customDialog);
            });

            customDialog.Content = new LicenseDialog
            {
                DataContext = licenseViewModel
            };

            await this.ShowMetroDialogAsync(customDialog);
        }
        

        public ICommand OpenApplicationListCommand
        {
            get { return new RelayCommand(p => OpenApplicationListAction()); }
        }
        void OpenApplicationListAction()
        {
            IsApplicationListOpen = true;
            TextBoxSearch.Focus();
        }
        
        public ICommand OpenSettingsCommand
        {
            get { return new RelayCommand(p => OpenSettingsAction()); }
        }
        void OpenSettingsAction()
        {
            OpenSettings();
        }
       
        public ICommand CloseSettingsCommand
        {
            get { return new RelayCommand(p => CloseSettingsAction()); }
        }
        void CloseSettingsAction()
        {
            CloseSettings();
        }

        public ICommand TextBoxSearchGotKeyboardFocusCommand
        {
            get { return new RelayCommand(p => TextBoxSearchGotKeyboardFocusAction()); }
        }

        void TextBoxSearchGotKeyboardFocusAction()
        {
            IsTextBoxSearchFocused = true;
        }

        public ICommand TextBoxSearchLostKeyboardFocusCommand
        {
            get { return new RelayCommand(p => TextBoxSearchLostKeyboardFocusAction()); }
        }

        void TextBoxSearchLostKeyboardFocusAction()
        {
            if (!IsMouseOverApplicationList)
                IsApplicationListOpen = false;

            IsTextBoxSearchFocused = false;
        }

        public ICommand ClearSearchCommand
        {
            get { return new RelayCommand(p => ClearSearchAction()); }
        }
        void ClearSearchAction()
        {
            Search = string.Empty;
        }
       public ICommand ShowWindowCommand
        {
            get { return new RelayCommand(p => ShowWindowAction()); }
        }
        void ShowWindowAction()
        {
            if (!IsActive)
                BringWindowToFront();
        }
        #endregion

        #region Events
        void SettingsManager_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {

        }
        void LoadApplicationList()
        {
            // Need to add items here... if in SettingsInfo/Constructor --> same item will appear multiple times...
            
            if (_Applications == null || _Applications.Count == 0)
                _Applications = new ObservableCollection<ApplicationViewInfo>(ApplicationViewManager.GetList());
                
            if (SettingsManager.Current.General_ApplicationList.Count == 0)
                SettingsManager.Current.General_ApplicationList = new ObservableCollection<ApplicationViewInfo>(ApplicationViewManager.GetList());

            Applications = new CollectionViewSource { Source = _Applications }.View;

            Applications.SortDescriptions.Add(new SortDescription(nameof(ApplicationViewInfo.Name), ListSortDirection.Ascending)); // Always have the same order, even if it is translated...
            Applications.Filter = o =>
            {
                if (o is not ApplicationViewInfo info)
                    return false;

                if (string.IsNullOrEmpty(Search))
                    return info.IsVisible;

                var regex = new Regex(@" |-");

                var search = regex.Replace(Search, "");

                // Search by TranslatedName and Name
                return info.IsVisible && (regex.Replace(ApplicationViewManager.GetTranslatedNameByName(info.Name), "").IndexOf(search, StringComparison.OrdinalIgnoreCase) > -1 || regex.Replace(info.Name.ToString(), "").IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0);
            };

            _Applications.CollectionChanged += (sender, args) => Applications.Refresh();

            SettingsManager.Current.General_ApplicationList.CollectionChanged += (sender, args) => Applications.Refresh();

            // Get application from settings
            SelectedApplication = Applications.SourceCollection
                .Cast<ApplicationViewInfo>()
                .FirstOrDefault(x => x.Name == SettingsManager.Current.General_DefaultApplicationViewName);
                

            // Scroll into view
            if (SelectedApplication == null)
            {
                SelectedApplication = Applications.SourceCollection
                    .Cast<ApplicationViewInfo>()
                    .FirstOrDefault(x => x.Name == GlobalStaticConfiguration.General_DefaultApplicationViewName);
                SettingsManager.Current.General_DefaultApplicationViewName = SelectedApplication.Name;
            }
            ListViewApplication.ScrollIntoView(SelectedApplication);
        }
        async void MetroWindowMain_Closing(object sender, CancelEventArgs e)
        {
            // Force restart (if user has reset the settings or import them)
            if (SettingsManager.ForceRestart)
            {
                RestartApplication(false);

                _closeApplication = true;
            }

            // Hide the application to tray
            if (!_closeApplication && (SettingsManager.Current.Window_MinimizeInsteadOfTerminating && WindowState != WindowState.Minimized))
            {
                e.Cancel = true;

                WindowState = WindowState.Minimized;

                return;
            }

            // Confirm close
            if (!_closeApplication && SettingsManager.Current.Window_ConfirmClose)
            {
                e.Cancel = true;

                // If the window is minimized, bring it to front
                if (WindowState == WindowState.Minimized)
                    BringWindowToFront();

                var settings = AppearanceManager.MetroDialog;

                settings.AffirmativeButtonText = Strings.Close;
                settings.NegativeButtonText = Strings.Cancel;
                settings.DefaultButtonFocus = MessageDialogResult.Affirmative;

                // Fix airspace issues
                Models.Settings.ConfigurationManager.Current.FixAirspace = true;

                var result = await this.ShowMessageAsync(Strings.DialogConfirmCloseHeadline,
                    Strings.DialogConfirmCloseContent, 
                    MessageDialogStyle.AffirmativeAndNegative, settings);

                Models.Settings.ConfigurationManager.Current.FixAirspace = false;

                if (result != MessageDialogResult.Affirmative)
                    return;

                _closeApplication = true;
                Close();

                return;
            }

            // Dispose the notify icon to prevent errors
            //_notifyIcon?.Dispose();
        }

        void MetroWindowMain_StateChanged(object sender, EventArgs e)
        {
            if (WindowState != WindowState.Minimized)
                return;
            /*
            if (SettingsManager.Current.Window_MinimizeToTrayInsteadOfTaskbar)
                HideWindowToTray();
                */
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
            ListViewApplication.ScrollIntoView(SelectedApplication);
        }

        #endregion

        #region Settings View
        SettingsView _settingsView;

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

        #region Application Views
        DashboardHostView _dashboardView;
        Views._3dPrinting._3dPrintingMaterialView _materialView;
        Views._3dPrinting._3dPrintingPrinterView _printerView;
        Views._3dPrinting._3dPrintingWorkstepView _workstepView;
        CalculateMachineHourRateView _machineHourView;
        RepetierDashboardHostView _repetierDashboardView;
        OctoPrintDashboardMultiServerHostView _octoPrintDashboardView;
        LogWatcherView _logWatcherView;

        ApplicationName? _currentApplicationViewName;

        void ChangeApplicationView(ApplicationName name, bool refresh = false)
        {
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
                        _dashboardView = new DashboardHostView();
                    else
                        _dashboardView.OnViewVisible();

                    ContentControlApplication.Content = _dashboardView;
                    break;
                case ApplicationName._3dPrintingMaterial:
                    if (_materialView == null)
                        _materialView = new Views._3dPrinting._3dPrintingMaterialView();
                    else
                        _materialView.OnViewVisible();

                    ContentControlApplication.Content = _materialView;
                    break;
                case ApplicationName._3dPrintingPrinter:
                    if (_printerView == null)
                        _printerView = new Views._3dPrinting._3dPrintingPrinterView();
                    else
                        _printerView.OnViewVisible();

                    ContentControlApplication.Content = _printerView;
                    break;
                
                case ApplicationName._3dPrintingWorkstep:
                    if (_workstepView == null)
                        _workstepView = new Views._3dPrinting._3dPrintingWorkstepView();
                    else
                        _workstepView.OnViewVisible();

                    ContentControlApplication.Content = _workstepView;
                    break;
                case ApplicationName.MachineHourRateCalc:
                    if (_machineHourView == null)
                        _machineHourView = new CalculateMachineHourRateView();
                    else
                        _machineHourView.OnViewVisible();

                    ContentControlApplication.Content = _machineHourView;
                    break;
                case ApplicationName.RepetierServerProDashboard:
                    if (_repetierDashboardView == null)
                    {
                        _repetierDashboardView = new RepetierDashboardHostView();
                        Task.Run(async () => await _repetierDashboardView.OnViewVisible());
                    }
                    else
                        Task.Run(async () => await _repetierDashboardView.OnViewVisible());

                    ContentControlApplication.Content = _repetierDashboardView;
                    break;
                case ApplicationName.OctoPrintDashboard:
                    if (_octoPrintDashboardView == null)
                    {
                        _octoPrintDashboardView = new OctoPrintDashboardMultiServerHostView();
                        _octoPrintDashboardView.OnViewVisible();
                    }
                    else
                        _octoPrintDashboardView.OnViewVisible();

                    ContentControlApplication.Content = _octoPrintDashboardView;
                    break;
                case ApplicationName.EventLog:
                    if (_logWatcherView == null)
                    {
                        _logWatcherView = new LogWatcherView();
                        _logWatcherView.OnViewVisible();
                    }
                    else
                        _logWatcherView.OnViewVisible();

                    ContentControlApplication.Content = _logWatcherView;
                    break;
                case ApplicationName.None:
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(name), name, null);
            }

            _currentApplicationViewName = name;
        }


        #endregion

        #region Bugfixes
        void ScrollViewer_ManipulationBoundaryFeedback(object sender, ManipulationBoundaryFeedbackEventArgs e)
        {
            e.Handled = true;
        }
        #endregion

        #region Settings
        void OpenSettings()
        {
            // Save current language code
            if (string.IsNullOrEmpty(_cultureCode))
                _cultureCode = SettingsManager.Current.Localization_CultureCode;
            _overwriteCurrency = SettingsManager.Current.General_OverwriteCurrencySymbol;
            // Init settings view
            if (_settingsView == null)
            {
                _settingsView = new SettingsView(SelectedApplication.Name);
                ContentControlSettings.Content = _settingsView;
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
            if (string.IsNullOrEmpty(_cultureCode))
                _cultureCode = SettingsManager.Current.Localization_CultureCode;
            _overwriteCurrency = SettingsManager.Current.General_OverwriteCurrencySymbol;
            // Init settings view
            if (_settingsView == null)
            {
                _settingsView = new SettingsView(name);
                ContentControlSettings.Content = _settingsView;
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
                case ApplicationName._3dPrintingCalcualtion:
                    break;
                case ApplicationName._3dPrintingMaterial:
                    break;
                case ApplicationName._3dPrintingPrinter:
                    break;
                case ApplicationName._3dPrintingWorkstep:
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

        async void CloseSettings()
        {
            ShowSettingsView = false;

            // Enable/disable tray iconFC

            // Ask the user to restart (if he has changed the language)
            if (_cultureCode != SettingsManager.Current.Localization_CultureCode
                || _overwriteCurrency != SettingsManager.Current.General_OverwriteCurrencySymbol
                || AllowsTransparency != SettingsManager.Current.Appearance_EnableTransparency)
            {
                ShowWindowAction();

                var settings = AppearanceManager.MetroDialog;

                settings.AffirmativeButtonText = Strings.RestartNow;
                settings.NegativeButtonText = Strings.RestartLater;
                settings.DefaultButtonFocus = MessageDialogResult.Affirmative;

                ConfigurationManager.Current.FixAirspace = true;

                if (await this.ShowMessageAsync(Strings.DialogRestartRequiredHeadline, 
                    Strings.DialogRestartRequiredContent, MessageDialogStyle.AffirmativeAndNegative, settings) == MessageDialogResult.Affirmative)
                {
                    RestartApplication();
                    return;
                }

                ConfigurationManager.Current.FixAirspace = false;
            }

            // Change the transparency
            if (AllowsTransparency != SettingsManager.Current.Appearance_EnableTransparency || (Opacity != SettingsManager.Current.Appearance_Opacity))
            {
                if (!AllowsTransparency || !SettingsManager.Current.Appearance_EnableTransparency)
                    Opacity = 1;
                else
                    Opacity = SettingsManager.Current.Appearance_Opacity;
            }

            // Save the settings
            if (SettingsManager.Current.SettingsChanged)
                SettingsManager.Save();

            // Refresh the view
            ChangeApplicationView(SelectedApplication.Name, true);
        }
        #endregion

        #region Window helper
        // Move the window when the user hold the title...
        void HeaderBorder_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
                DragMove();
        }
        #endregion
    }
}
