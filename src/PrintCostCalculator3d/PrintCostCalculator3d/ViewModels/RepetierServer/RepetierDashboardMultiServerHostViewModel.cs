using AndreasReitberger;
using AndreasReitberger.API.Repetier;
using Dragablz;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Controls;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Database;
using PrintCostCalculator3d.Models.Dispatch;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using PrintCostCalculator3d.Views;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;

namespace PrintCostCalculator3d.ViewModels
{
    class RepetierDashboardMultiServerHostViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        readonly DispatcherTimer _dispatcherTimer = new();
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

        bool _isFirstStart = true;
        public bool IsFirstStart
        {
            get => _isFirstStart;
            set
            {
                if (_isFirstStart == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_FirstStart, value);
                }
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
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_ShowNote, value);
                }
                _ShowNote = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Servers
        Guid _server;
        public Guid LastUsedServerId
        {
            get => _server;
            set
            {
                if (_server == value) return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_LastUsedServerId, value);
                }
                _server = value;
                OnPropertyChanged();
            }
        }

        ObservableCollection<RepetierClient> _servers = new();
        public ObservableCollection<RepetierClient> Servers
        {
            get => _servers;
            set
            {
                if (_servers == value) return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_Servers, value);
                }
                _servers = value;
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
                OnPropertyChanged();
            }
        }
        #endregion

        #endregion

        #region Constructor, LoadSettings
        public RepetierDashboardMultiServerHostViewModel(IDialogCoordinator dialogCoordinator)
        {
            try
            {
                IsLoading = true;
                LoadSettings();
                IsLoading = false;

                IsLicenseValid = LicenseManager.LicensesIsValid;
                LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

                Servers.CollectionChanged += Servers_CollectionChanged;

                _dialogCoordinator = dialogCoordinator;
                InterTabClient = new DragablzInterTabClient("RepetierServerMultiServerDashboard");

                TabItems = new();
                /*
                if (TabItems.Count > 0)
                {
                    if (TabItems[TabItems.Count - 1].View is RepetierDashboardHostView initView)
                    {
                        Task.Run(async () => await initView.OnViewVisibleAsync());
                    }
                }
                else
                {
                    //If only one server is added
                    if (Servers.Count == 1)
                    {
                        TabItems.Add(new DragablzTabItem(Servers[0].ServerAddress, new RepetierDashboardHostView(Servers[0].ServerAddress), _tabId));
                        if (TabItems[TabItems.Count - 1].View is RepetierDashboardHostView initView)
                        {
                            Task.Run(async () => await initView.OnViewVisibleAsync());
                        }
                    }
                }
                */
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }

        void Servers_CollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_Servers, Servers);
            //SettingsManager.Save();
        }

        void LoadSettings()
        {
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
        public async Task AddTab(string host = null)
        {
            try
            {
                _tabId++;

                CustomDialog _dialog = new() { Title = Strings.Servers };
                RepetierServerSelectionDialogViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    await DispatchManager.UpdateUIThreadSaveAsync(async () =>
                    {
                        SelectedTabIndex = await AddTabByNameAsync(instance.SelectedServer.ServerName);
                    });
                    /*
                    DragablzTabItem item = TabItems.FirstOrDefault(i => i.Header == instance.SelectedServer.ServerAddress);
                    if (item == null)
                    {
                        TabItems.Add(new DragablzTabItem(instance.SelectedServer.ServerAddress, new RepetierDashboardHostView(instance.SelectedServer.ServerAddress), _tabId));
                        if (TabItems[TabItems.Count - 1].View is RepetierDashboardHostView initView)
                            await initView.OnViewVisibleAsync();

                        SelectedTabIndex = TabItems.Count - 1;
                    }
                    else
                    {
                        SelectedTabIndex = TabItems.IndexOf(item);
                    }
                    */
                }, async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                }
                , Servers
                , _dialogCoordinator
                );

                _dialog.Content = new RepetierServerSelectionDialogView()
                {
                    DataContext = newViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }
        async Task<int> AddTabByNameAsync(string name)
        {
            DragablzTabItem item = TabItems.FirstOrDefault(i => i.Header == name);
            if (item == null)
            {
                TabItems.Add(new DragablzTabItem(name, new RepetierDashboardHostView(name), _tabId));
                if (TabItems[TabItems.Count - 1].View is RepetierDashboardHostView initView)
                {
                    await initView.OnViewVisibleAsync();
                }
                return TabItems.Count - 1;
            }
            else
            {
                return TabItems.IndexOf(item);
            }
        }
        #endregion

        #region Commands & Actions

        #region Database

        public ICommand LoadDatabaseSettingsCommand => new RelayCommand(async (p) => await LoadDatabaseSettingsAction());
        async Task LoadDatabaseSettingsAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++ );
                await Task.Run(async () =>
                {
                    Dictionary<ApplicationSettingsKey, object> settings = await DatabaseHandler.Instance.GetSettingsDictionaryAsync(new()
                    {
                        ApplicationSettingsKey.RepetierServerPro_Servers,
                        ApplicationSettingsKey.RepetierServerPro_LastUsedServerId,
                        ApplicationSettingsKey.RepetierServerPro_LastPrinterSlug,

                        ApplicationSettingsKey.RepetierServerPro_ShowNote,
                        ApplicationSettingsKey.RepetierServerPro_FirstStart,

                        ApplicationSettingsKey.RepetierServerPro_UpdateInterval,

                    });
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            Servers = DatabaseHandler.Instance.GetSettingsObject<ObservableCollection<RepetierClient>>(settings, ApplicationSettingsKey.RepetierServerPro_Servers, new());
                            HasServers = Servers?.Count > 0;

                            LastUsedServerId = DatabaseHandler.Instance.GetSettingsObject(settings, ApplicationSettingsKey.RepetierServerPro_LastUsedServerId, Guid.Empty);

                            ShowNote = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.RepetierServerPro_ShowNote);
                            IsFirstStart = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.RepetierServerPro_FirstStart);

                            IsLoading = false;
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(RepetierDashboardMultiServerHostViewModel));
                        }
                        catch (Exception exc)
                        {
                            LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                        }
                    });
                });

            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                _ = await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogExceptionHeadline,
                    string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                    );
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter-- );
        }
        #endregion

        #region Pro Version
        public ICommand GoProCommand => new RelayCommand(async (p) => await GoProAction());
        async Task GoProAction()
        {
            try
            {
                string uri = GlobalStaticConfiguration.GoProUri;
                await ConfirmExternalUriHelper.OpenExternalUriAsync(uri, this, _dialogCoordinator);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }
        #endregion

        #region GoToSettings
        public ICommand OpenSettingsCommand => new RelayCommand(p => OpenSettingsAction());

        static void OpenSettingsAction()
        {
            EventSystem.RedirectToSettings(SettingsViewName.Repetier);
        }
        #endregion

        public ICommand AddTabCommand => new RelayCommand(async (p) => await AddTabAction());
        async Task AddTabAction()
        {
            try
            {
                _tabId++;
                CustomDialog _dialog = new() { Title = Strings.Servers };
                RepetierServerSelectionDialogViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    //SelectedTabIndex = await AddTabByNameAsync(instance.SelectedServer.ServerName);
                    await DispatchManager.UpdateUIThreadSaveAsync(async () =>
                    {
                        SelectedTabIndex = await AddTabByNameAsync(instance.SelectedServer.ServerName);
                    });
                    /*
                    DragablzTabItem item = TabItems.FirstOrDefault(i => i.Header == instance.SelectedServer.ServerAddress);
                    if (item == null)
                    {
                        TabItems.Add(new DragablzTabItem(instance.SelectedServer.ServerAddress, new RepetierDashboardHostView(instance.SelectedServer.ServerAddress), _tabId));
                        if (TabItems[TabItems.Count - 1].View is RepetierDashboardHostView initView)
                        {
                            await initView.OnViewVisibleAsync();
                        }
                        SelectedTabIndex = TabItems.Count - 1;
                    }
                    else
                    {
                        SelectedTabIndex = TabItems.IndexOf(item);
                    }
                    */
                }, instance =>
                {
                    _ = _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                }
                , Servers
                , _dialogCoordinator
                );

                _dialog.Content = new RepetierServerSelectionDialogView()
                {
                    DataContext = newViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }

        public ItemActionCallback CloseItemCommand => CloseItemAction;

        static void CloseItemAction(ItemActionCallbackArgs<TabablzControl> args)
        {
            try
            {
                ((args.DragablzItem.Content as DragablzTabItem)?.View as RepetierDashboardHostView)?.CloseTab();
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }

        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }
        #endregion

        #region LifeCycle

        public async Task OnViewVisibleAsync()
        {
            await Task.Run(async () =>
            {
                await LoadDatabaseSettingsAction();
                await DispatchManager.UpdateUIThreadSaveAsync(async () =>
                {
                    OnPropertyChanged(nameof(IsLicenseValid));
                    string serverName = string.Empty;
                    if (LastUsedServerId != Guid.Empty)
                    {
                        serverName = Servers?.FirstOrDefault(server => server.Id == LastUsedServerId)?.ServerName;
                    }
                    else if (Servers.Count > 0)
                    {
                        serverName = Servers?.FirstOrDefault()?.ServerName;
                    }
                    if (!string.IsNullOrEmpty(serverName))
                    {
                        SelectedTabIndex = await AddTabByNameAsync(serverName);
                    }
                });
            });
        }
        public void OnViewHide()
        {
            _dispatcherTimer?.Stop();
        }
        #endregion
    }
}
