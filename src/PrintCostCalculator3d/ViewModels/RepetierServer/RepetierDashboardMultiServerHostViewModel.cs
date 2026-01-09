using AndreasReitberger.API.Repetier;
using Dragablz;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Controls;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Views;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Threading;
using EventManager = PrintCostCalculator3d.Models.EventLogger.EventManager;

namespace PrintCostCalculator3d.ViewModels
{
    public partial class RepetierDashboardMultiServerHostViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        readonly DispatcherTimer _dispatcherTimer = new();
        #endregion

        #region Properties
        [ObservableProperty]
        public partial bool IsEdit { get; set; }

        [ObservableProperty]
        public partial bool IsStartup { get; set; } = true;

        [ObservableProperty]
        public partial bool HasServers { get; set; } = false;

        [ObservableProperty]
        public partial int PingCounter { get; set; } = 0;

        #region ModulState

        [ObservableProperty]
        public partial bool IsFirstStart { get; set; } = true;

        partial void OnIsFirstStartChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_FirstStart, value);
            }
        }

        [ObservableProperty]
        public partial bool IsInitialView { get; set; } = true;

        [ObservableProperty]
        public partial bool ShowNote { get; set; } = true;

        partial void OnShowNoteChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_ShowNote, value);
            }
        }
        #endregion

        #region Servers
        [ObservableProperty]
        public partial Guid LastUsedServerId { get; set; } = Guid.Empty;

        partial void OnLastUsedServerIdChanged(Guid value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_LastUsedServerId, value);
            }
        }

        [ObservableProperty]
        public partial ObservableCollection<RepetierClient> Servers { get; set; } = [];

        partial void OnServersChanged(ObservableCollection<RepetierClient> value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_Servers, value);
            }
        }
        #endregion

        #region Tabs
        public IInterTabClient InterTabClient { get; }
        public ObservableCollection<DragablzTabItem> TabItems { get; }

        int _tabId;

        [ObservableProperty]
        public partial int SelectedTabIndex { get; set; }
        #endregion

        #endregion

        #region Constructor, LoadSettings
        public RepetierDashboardMultiServerHostViewModel(IDialogCoordinator dialogCoordinator)
        {
            try
            {
                IsLicenseValid = LicenseManager.LicensesIsValid;
                LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

                Servers.CollectionChanged += Servers_CollectionChanged;

                _dialogCoordinator = dialogCoordinator;
                InterTabClient = new DragablzInterTabClient("RepetierServerMultiServerDashboard");

                TabItems = [];
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        void Servers_CollectionChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_Servers, Servers);
            //SettingsManager.Save();
        }

        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object? sender, Models.Events.LicenseStateChangedEventArgs e)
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
                EventManager.Instance.LogError(exc);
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
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                await Task.Run(async () =>
                {
                    Dictionary<ApplicationSettingsKey, object> settings = await DatabaseHandler.Instance.GetSettingsDictionaryAsync(
                    [
                        ApplicationSettingsKey.RepetierServerPro_Servers,
                        ApplicationSettingsKey.RepetierServerPro_LastUsedServerId,
                        ApplicationSettingsKey.RepetierServerPro_LastPrinterSlug,

                        ApplicationSettingsKey.RepetierServerPro_ShowNote,
                        ApplicationSettingsKey.RepetierServerPro_FirstStart,

                        ApplicationSettingsKey.RepetierServerPro_UpdateInterval,

                    ]);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            Servers = DatabaseHandler.GetSettingsObject<ObservableCollection<RepetierClient>>(settings, ApplicationSettingsKey.RepetierServerPro_Servers, []);
                            HasServers = Servers?.Count > 0;

                            LastUsedServerId = DatabaseHandler.GetSettingsObject(settings, ApplicationSettingsKey.RepetierServerPro_LastUsedServerId, Guid.Empty);

                            ShowNote = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.RepetierServerPro_ShowNote);
                            IsFirstStart = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.RepetierServerPro_FirstStart);

                            IsLoading = false;
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(RepetierDashboardMultiServerHostViewModel));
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
                EventManager.Instance.LogError(exc);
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
                    await DispatchManager.UpdateUIThreadSaveAsync(async () =>
                    {
                        SelectedTabIndex = await AddTabByNameAsync(instance.SelectedServer.ServerName);
                    });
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
                EventManager.Instance.LogError(exc);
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
                EventManager.Instance.LogError(exc);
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
