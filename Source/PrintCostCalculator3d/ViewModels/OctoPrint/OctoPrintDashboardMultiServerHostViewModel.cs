using AndreasReitberger;
using Dragablz;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Controls;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using PrintCostCalculator3d.Views;
using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;

namespace PrintCostCalculator3d.ViewModels
{
    class OctoPrintDashboardMultiServerHostViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        readonly DispatcherTimer _dispatcherTimer = new DispatcherTimer();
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
        
        bool _isStartup = true;
        public bool IsStartup
        {
            get => _isStartup;
            set
            {
                if (value == _isStartup)
                    return;

                _isStartup = value;
                OnPropertyChanged();
            }
        }
        
        bool _hasServers = false;
        public bool HasServers
        {
            get => _hasServers;
            set
            {
                if (value == _hasServers)
                    return;

                _hasServers = value;
                OnPropertyChanged();
            }
        }
        
        int _pingCounter = 0;
        public int pingCounter
        {
            get => _pingCounter;
            set
            {
                if (_pingCounter == value) return;
                _pingCounter = value;
                OnPropertyChanged();
            }
        }

        #region ModulState
        bool _isLocked = false;
        public bool IsLocked
        {
            get => _isLocked;
            set
            {
                if (_isLocked == value)
                    return;
                _isLocked = value;
                OnPropertyChanged();
            }
        }

        bool _isBeta = true;
        public bool IsBeta
        {
            get => _isBeta;
            set
            {
                if (_isBeta == value)
                    return;
                _isBeta = value;
                OnPropertyChanged();
            }
        }

        bool _isFirstStart = true;
        public bool IsFirstStart
        {
            get => _isFirstStart;
            set
            {
                if (_isFirstStart == value)
                    return;
                if (!IsLoading)
                    SettingsManager.Current.OctoPrint_FirstStart = value;
                _isFirstStart = value;
                OnPropertyChanged();
            }
        }

        bool _isInitialView = true;
        public bool IsInitialView
        {
            get => _isInitialView;
            set
            {
                if (_isInitialView == value)
                    return;
                _isInitialView = value;
                OnPropertyChanged();
            }
        }

        bool _ShowNote = true;
        public bool ShowNote
        {
            get => _ShowNote;
            set
            {
                if (_ShowNote == value)
                    return;
                if (!IsLoading)
                    SettingsManager.Current.OctoPrint_ShowNote = value;
                _ShowNote = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Servers
        ObservableCollection<OctoPrintServer> _octoPrintServers = new ObservableCollection<OctoPrintServer>();
        public ObservableCollection<OctoPrintServer> OctoPrintServers
        {
            get => _octoPrintServers;
            set
            {
                if (_octoPrintServers == value) return;
                if (!IsLoading)
                    SettingsManager.Current.OctoPrintServers = value;
                _octoPrintServers = value;
                OnPropertyChanged();
                
            }
        }
        #endregion

        #region Tabs
        public IInterTabClient InterTabClient { get; }
        public ObservableCollection<DragablzTabItem> TabItems { get; }

        int _tabId;

        int _selectedTabIndex;
        public int SelectedTabIndex
        {
            get => _selectedTabIndex;
            set
            {
                if (value == _selectedTabIndex)
                    return;

                _selectedTabIndex = value;
                //Gcode = Gcodes[SelectedTabIndex];
                OnPropertyChanged();
            }
        }
        #endregion

        #region Expander
        bool _expandProfileView;
        public bool ExpandProfileView
        {
            get => _expandProfileView;
            set
            {
                if (value == _expandProfileView)
                    return;

                if (!IsLoading)
                    SettingsManager.Current.OctoPrint_ExpandView = value;

                _expandProfileView = value;


                if (_canProfileWidthChange)
                    ResizeProfile(false);

                OnPropertyChanged();
            }
        }

        bool _canProfileWidthChange = true;
        double _tempProfileWidth;

        GridLength _profileWidth;
        public GridLength ProfileWidth
        {
            get => _profileWidth;
            set
            {
                if (value == _profileWidth)
                    return;

                if (!IsLoading && Math.Abs(value.Value - GlobalStaticConfiguration.OctoPrint_WidthCollapsed) > GlobalStaticConfiguration.FloatPointFix) // Do not save the size when collapsed
                    SettingsManager.Current.OctoPrint_ProfileWidth = value.Value;

                _profileWidth = value;

                if (_canProfileWidthChange)
                    ResizeProfile(true);

                OnPropertyChanged();
            }
        }

        #endregion

        #endregion

        #region Constructor, LoadSettings
        public OctoPrintDashboardMultiServerHostViewModel(IDialogCoordinator dialogCoordinator)
        {
            try
            {
                IsLoading = true;
                LoadSettings();
                IsLoading = false;

                IsLicenseValid = LicenseManager.LicensesIsValid;
                LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

                OctoPrintServers.CollectionChanged += OctoPrintServers_CollectionChanged;

                this._dialogCoordinator = dialogCoordinator;
                InterTabClient = new DragablzInterTabClient("OctoPrintMultiServerDashboard");

                TabItems = new ObservableCollection<DragablzTabItem>
                {
                    //new DragablzTabItem(Strings.NewTab, new RepetierServerProControlPanelView(_tabId), _tabId)
                    //new DragablzTabItem(Strings.NewTab, new RepetierServerProControlPanelView(), _tabId)
                };
                if (TabItems.Count > 0)
                {
                    OctoPrintDashboardHostView initView = TabItems[TabItems.Count - 1].View as OctoPrintDashboardHostView;
                    if (initView != null)
                        Task.Run(async() => await initView.OnViewVisibleAsync());
                }
                else
                {
                    //If only one server is added
                    if (OctoPrintServers.Count == 1)
                    {
                        TabItems.Add(new DragablzTabItem(OctoPrintServers[0].ServerAddress, new OctoPrintDashboardHostView(OctoPrintServers[0].ServerAddress), _tabId));
                        OctoPrintDashboardHostView initView = TabItems[TabItems.Count - 1].View as OctoPrintDashboardHostView;
                        if (initView != null)
                            Task.Run(async () => await initView.OnViewVisibleAsync());
                    }
                }
                // Register some events
                //Messenger.Default.Register<RepetierServerProMessage>(this, RepetierMessageReceived);
            }
            catch (Exception exc)
            {
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
            }
        }

        void OctoPrintServers_CollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            SettingsManager.Save();
        }

        void LoadSettings()
        {
            ShowNote = SettingsManager.Current.OctoPrint_ShowNote;
            IsFirstStart = SettingsManager.Current.OctoPrint_FirstStart;

            ProfileWidth = ExpandProfileView ? new GridLength(SettingsManager.Current.OctoPrint_ProfileWidth) : new GridLength(GlobalStaticConfiguration.OctoPrint_WidthCollapsed);
            _tempProfileWidth = SettingsManager.Current.OctoPrint_ProfileWidth;
            ExpandProfileView = SettingsManager.Current.OctoPrint_ExpandView;

            OctoPrintServers = SettingsManager.Current.OctoPrintServers;
            if(OctoPrintServers.Count == 0)
            {
                // If a single instance is already setup (from an older version)
                var server = new OctoPrintServer()
                {
                    ServerAddress = SettingsManager.Current.OctoPrint_Address,
                    API = SettingsManager.Current.OctoPrint_API,
                    IsSecure = SettingsManager.Current.OctoPrint_EnableSecureConnection,
                };
                if(server.IsReady)
                {
                    OctoPrintServers.Add(server);
                }
            }
            HasServers = OctoPrintServers.Count > 0;
        }
        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
        }
        #endregion

        #region Methods

        #region Expander
        void ResizeProfile(bool dueToChangedSize)
        {
            _canProfileWidthChange = false;

            if (dueToChangedSize)
            {
                ExpandProfileView = Math.Abs(ProfileWidth.Value - GlobalStaticConfiguration.OctoPrint_WidthCollapsed) > GlobalStaticConfiguration.FloatPointFix;
            }
            else
            {
                if (ExpandProfileView)
                {
                    ProfileWidth = Math.Abs(_tempProfileWidth - GlobalStaticConfiguration.OctoPrint_WidthCollapsed) < GlobalStaticConfiguration.FloatPointFix ? 
                        new GridLength(GlobalStaticConfiguration.OctoPrint_DefaultWidthExpanded) : 
                        new GridLength(_tempProfileWidth);
                }
                else
                {
                    _tempProfileWidth = ProfileWidth.Value;
                    ProfileWidth = new GridLength(GlobalStaticConfiguration.OctoPrint_WidthCollapsed);
                }
            }

            _canProfileWidthChange = true;
        }
        #endregion

        public void OnViewVisible()
        {
            try
            {
                OnPropertyChanged(nameof(IsLicenseValid));
            }
            catch(Exception exc)
            {                
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
            }
        }

        public void OnViewHide()
        {

        }

        public async void AddTab(string host = null)
        {
            try
            {
                _tabId++;

                var _dialog = new CustomDialog() { Title = Strings.Servers };
                var newViewModel = new OctoPrintServerSelectionDialogViewModel(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    DragablzTabItem item = TabItems.FirstOrDefault(i => i.Header == instance.SelectedServer.ServerAddress);
                    if (item == null)
                    {
                        TabItems.Add(new DragablzTabItem(instance.SelectedServer.ServerAddress, new OctoPrintDashboardHostView(instance.SelectedServer.ServerAddress), _tabId));
                        OctoPrintDashboardHostView initView = TabItems[TabItems.Count - 1].View as OctoPrintDashboardHostView;
                        if (initView != null)
                            await initView.OnViewVisibleAsync();

                        SelectedTabIndex = TabItems.Count - 1;
                    }
                    else
                        SelectedTabIndex = TabItems.IndexOf(item);



                }, async instance =>
                {
                   await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                }
                , OctoPrintServers
                , _dialogCoordinator
                );

                _dialog.Content = new OctoPrintServerSelectionDialogView()
                {
                    DataContext = newViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
            }
        }
        #endregion

        #region iCommands & Actions

        public ICommand GoProCommand
        {
            get => new RelayCommand(p => GoProAction());
        }
        async void GoProAction()
        {
            try
            {
                string uri = GlobalStaticConfiguration.goProUri;
                if (!string.IsNullOrEmpty(uri))
                {
                    var res = await this._dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogGoProHeadline,
                        Strings.DialogGoProContent,
                        MessageDialogStyle.AffirmativeAndNegative
                        );
                    if (res == MessageDialogResult.Affirmative)
                    {
                        Process.Start(uri);
                        logger.Info(string.Format(Strings.EventOpenUri, uri));
                    }
                }
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }

        #region GoToSettings
        public ICommand OpenSettingsCommand
        {
            get { return new RelayCommand(p => OpenSettingsAction()); }
        }

        static void OpenSettingsAction()
        {
            EventSystem.RedirectToSettings(SettingsViewName.OctoPrint);
        }
        #endregion


        public ICommand AddTabCommand
        {
            get { return new RelayCommand(p => AddTabAction()); }
        }

        async void AddTabAction()
        {
            try
            {
                _tabId++;

                var _dialog = new CustomDialog() { Title = Strings.Servers };
                var newViewModel = new OctoPrintServerSelectionDialogViewModel(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    DragablzTabItem item = TabItems.FirstOrDefault(i => i.Header == instance.SelectedServer.ServerAddress);
                    if (item == null)
                    {
                        TabItems.Add(new DragablzTabItem(instance.SelectedServer.ServerAddress, new OctoPrintDashboardHostView(instance.SelectedServer.ServerAddress), _tabId));
                        OctoPrintDashboardHostView initView = TabItems[TabItems.Count - 1].View as OctoPrintDashboardHostView;
                        if (initView != null)
                            await initView.OnViewVisibleAsync();

                        SelectedTabIndex = TabItems.Count - 1;
                    }
                    else
                        SelectedTabIndex = TabItems.IndexOf(item);

                }, instance =>
                {
                    _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                }
                , OctoPrintServers
                , _dialogCoordinator
                );

                _dialog.Content = new OctoPrintServerSelectionDialogView()
                {
                    DataContext = newViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
            }
        }

        public ItemActionCallback CloseItemCommand => CloseItemAction;

        static void CloseItemAction(ItemActionCallbackArgs<TabablzControl> args)
        {
            try
            {
                ((args.DragablzItem.Content as DragablzTabItem)?.View as OctoPrintDashboardHostView)?.CloseTab();
            }
            catch (Exception exc)
            {
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
            }
        }
        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }
        #endregion
    }
}
