using AndreasReitberger.API.OctoPrint;
using AndreasReitberger.API.OctoPrint.Models;
using AndreasReitberger.API.Print3dServer.Core.Interfaces;
using CommunityToolkit.Mvvm.Input;
using ControlzEx.Standard;
using MahApps.Metro.Controls.Dialogs;
using MahApps.Metro.SimpleChildWindow;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Views;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using Windows.Media.Protection.PlayReady;
using EventManager = PrintCostCalculator3d.Models.EventLogger.EventManager;

namespace PrintCostCalculator3d.ViewModels
{
    public partial class SettingsOctoPrintViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

        #region Servers

        [ObservableProperty]
        public partial ObservableCollection<OctoPrintClient> Servers { get; set; } = [];
        partial void OnServersChanged(ObservableCollection<OctoPrintClient> value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.OctoPrint_Servers, value);
            }
        }

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(DeleteSelectedServersCommand))]
        [NotifyCanExecuteChangedFor(nameof(EditSelectedServerCommand))]
        public partial OctoPrintClient? SelectedServer { get; set; }

        [ObservableProperty]
        public partial IList SelectedServersList { get; set; } = new ArrayList();

        #endregion

        #region Instance

        [ObservableProperty]
        public partial OctoPrintClient? OctoPrint { get; set; }

        [ObservableProperty]
        public partial int UpdateInterval { get; set; } = GlobalStaticConfiguration.OctoPrint_DefaultUpdateInterval;

        partial void OnUpdateIntervalChanged(int value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.OctoPrint_UpdateInterval, value);
            }
        }

        [ObservableProperty]
        public partial int UpdateMinInterval { get; set; } = GlobalStaticConfiguration.OctoPrint_MinUpdateInterval;

        [ObservableProperty]
        public partial int UpdateMaxInterval { get; set; } = GlobalStaticConfiguration.OctoPrint_MaxUpdateInterval;

        [ObservableProperty]
        public partial bool ShowOctoPrintFunctions { get; set; } = true;

        partial void OnShowOctoPrintFunctionsChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.OctoPrint_ShowFunctions, value);
            }
        }

        [ObservableProperty]
        public partial string Testfile { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string Address { get; set; } = string.Empty;

        partial void OnAddressChanged(string value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.OctoPrint_Address, value);
            }
        }

        [ObservableProperty]
        public partial int Port { get; set; } = GlobalStaticConfiguration.OctoPrint_DefaultPort;

        [ObservableProperty]
        public partial string API { get; set; } = string.Empty;

        partial void OnAPIChanged(string value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.OctoPrint_API, value);
            }
        }

        [ObservableProperty]
        public partial string PrinterSlug { get; set; } = string.Empty;

        partial void OnPrinterSlugChanged(string value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.OctoPrint_LastUsedPrinter, value);
            }
        }

        [ObservableProperty]
        public partial bool EnableLogging { get; set; } = true;

        partial void OnEnableLoggingChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.OctoPrint_EnableLogging, value);
            }
        }

        [ObservableProperty]
        public partial bool EnableSecureConnection { get; set; } = false;

        partial void OnEnableSecureConnectionChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.OctoPrint_EnableSecureConnection, value);
            }
        }
        #endregion

        #region Dynamic

        [ObservableProperty]
        public partial IPrinter3d? SelectedPrinterProfile { get; set; }

        [ObservableProperty]
        public partial ObservableCollection<IPrinter3d> PrinterProfiles { get; set; } = [];

        #endregion

        #endregion

        #region Constructor, Load Settings
        public SettingsOctoPrintViewModel(IDialogCoordinator instance)
        {
            _dialogCoordinator = instance;
            IsLicenseValid = LicenseManager.LicensesIsValid;
        }

        void Servers_CollectionChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.OctoPrint_Servers, Servers);
            //SettingsManager.Save();
        }
        #endregion

        #region Methods
        void InitOctoPrint()
        {
            string host = $"{(EnableSecureConnection ? "https://" : "http://")}{Address}:{Address}";
            string ws = $"{(EnableSecureConnection ? "wss://" : "ws://")}{Address}:{Address}/sockjs/websocket";
            OctoPrint = new OctoPrintClient.OctoPrintConnectionBuilder()
                .WithServerAddress(host)
                .WithApiKey(API)
                .WithWebSocket(ws)
                .WithTimeout(100)
                .Build();
        }
        #endregion

        #region iCommands & Actions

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
                        ApplicationSettingsKey.OctoPrint_Servers,
                        ApplicationSettingsKey.OctoPrint_ShowFunctions,
                        ApplicationSettingsKey.OctoPrint_EnableLogging,
                        ApplicationSettingsKey.OctoPrint_EnableSecureConnection,
                        ApplicationSettingsKey.OctoPrint_LastUsedPrinter,
                        ApplicationSettingsKey.OctoPrint_API,
                        ApplicationSettingsKey.OctoPrint_Address,
                        ApplicationSettingsKey.OctoPrint_UpdateInterval,

                    ]);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            Servers = DatabaseHandler.GetSettingsObject<ObservableCollection<OctoPrintClient>>(settings, ApplicationSettingsKey.OctoPrint_Servers, [], settings: OctoPrintClient.DefaultNewtonsoftJsonSerializerSettings);
                            Servers.CollectionChanged += Servers_CollectionChanged;

                            ShowOctoPrintFunctions = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.OctoPrint_ShowFunctions, true);
                            EnableLogging = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.OctoPrint_EnableLogging, true);
                            EnableSecureConnection = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.OctoPrint_EnableSecureConnection, true);

                            PrinterSlug = DatabaseHandler.GetSettingsObject<string>(settings, ApplicationSettingsKey.OctoPrint_LastUsedPrinter);
                            API = DatabaseHandler.GetSettingsObject<string>(settings, ApplicationSettingsKey.OctoPrint_API);
                            Address = DatabaseHandler.GetSettingsObject<string>(settings, ApplicationSettingsKey.OctoPrint_Address);
                            UpdateInterval = DatabaseHandler.GetSettingsObject<int>(settings, ApplicationSettingsKey.OctoPrint_UpdateInterval, GlobalStaticConfiguration.OctoPrint_DefaultUpdateInterval);

                            IsLoading = false;
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(SettingsOctoPrintViewModel));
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

        //public ICommand BrowseFileCommand => new RelayCommand(p => BrowseFile());
        [RelayCommand]
        void BrowseFile()
        {
            System.Windows.Forms.OpenFileDialog openFileDialog = new()
            {
                Filter = StaticStrings.FilterGCodeFile
            };
            if (openFileDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                Testfile = openFileDialog.FileName;
            }
        }

        //public ICommand LoadPrinterListCommand => new RelayCommand(async (p) => await LoadPrinterListAction(p));
        [RelayCommand]
        async Task LoadPrinterList(object p)
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsLoadingPrinters = true);
                InitOctoPrint();
                List<IPrinter3d> res = await OctoPrint.GetAllPrinterProfilesAsync();
                if (res is not null)
                {
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        PrinterProfiles = [.. res];
                        if (PrinterProfiles is not null)
                        {
                            IPrinter3d? profile = PrinterProfiles?.FirstOrDefault(pair => pair?.Id.ToString() == PrinterSlug);
                            SelectedPrinterProfile = profile ?? PrinterProfiles?.ElementAt(0);
                        }
                    });
                }
                else
                {
                    _ = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogNoPrinterProfileFoundHeadline,
                        Strings.DialogNoPrinterProfileFoundContent
                        );
                }
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsLoadingPrinters = false);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsLoadingPrinters = false);
            }
        }

        #region MultiServers
        //public ICommand AddServerToListCommand => new RelayCommand((p) => AddServerToList());
        [RelayCommand]
        void AddServerToList()
        {
            try
            {
                string host = $"{(EnableSecureConnection ? "https://" : "http://")}{Address}:{Port}";
                string ws = $"{(EnableSecureConnection ? "wss://" : "ws://")}{Address}:{Port}/sockjs/websocket";
                OctoPrintClient server = new OctoPrintClient.OctoPrintConnectionBuilder()
                    .WithServerAddress(host)
                    .WithApiKey(API)
                    .WithWebSocket(ws)
                    .WithTimeout(100)
                    .Build();
                Servers.Add(server);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand SelectedPrinterChangedCommand => new RelayCommand((p) => SelectedPrinterChangedAction(p));
        [RelayCommand]
        void SelectedPrinterChanged(object p)
        {
            try
            {
                PrinterSlug = SelectedPrinterProfile?.Slug;
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand AddNewServerCommand => new RelayCommand(async (p) => await AddNewServer());
        [RelayCommand]
        async Task AddNewServer()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.NewServer };
                OctoPrintNewServerDialogViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    OctoPrintClient server = InstanceConverter.GetServerFromInstance(instance);
                    if (server.IsReady)
                    {
                        _ = Task.Run(async () =>
                        {
                            await server.CheckOnlineAsync();
                            OnPropertyChanged(nameof(server));
                        });
                    }

                    Servers.Add(server);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, server.ToString()));
                }, instance =>
                {
                    _ = _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                    _dialogCoordinator
                );

                _dialog.Content = new OctoPrintNewServerDialog()
                {
                    DataContext = newViewModel
                };

                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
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
        }

        //public ICommand AddNewServerChildWindowCommand => new RelayCommand(async (p) => await AddNewServerChildWindow());
        [RelayCommand]
        async Task AddNewServerChildWindow()
        {
            try
            {
                ChildWindow _childWindow = new()
                {
                    Title = Strings.NewMaterial,
                    AllowMove = true,
                    ShowCloseButton = false,
                    CloseByEscape = false,
                    IsModal = true,
                    OverlayBrush = new SolidColorBrush() { Opacity = 0.7, Color = (Color)Application.Current.Resources["MahApps.Colors.Gray2"] },
                    Padding = new Thickness(50),
                };
                OctoPrintNewServerDialogViewModel newViewModel = new(instance =>
                {
                    _ = _childWindow.Close();

                    OctoPrintClient server = InstanceConverter.GetServerFromInstance(instance);
                    if (server.IsReady)
                    {
                        _ = Task.Run(async () =>
                        {
                            await server.CheckOnlineAsync();
                            OnPropertyChanged(nameof(server));
                        });
                    }
                    Servers.Add(server);

                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, server.ToString()));
                }, instance =>
                {
                    _ = _childWindow.Close();
                },
                    _dialogCoordinator
                );

                _childWindow.Content = new OctoPrintNewServerDialog()
                {
                    DataContext = newViewModel
                };
                await ChildWindowManager.ShowChildWindowAsync(Application.Current.MainWindow, _childWindow);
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
        }

        //public ICommand DeleteSelectedServersCommand => new RelayCommand(async (p) => await DeleteSelectedServers(), p => DeleteSelectedServerCommand_CanExecute());
        bool DeleteSelectedServerCommand_CanExecute() => SelectedServer is not null;
        [RelayCommand(CanExecute = nameof(DeleteSelectedServerCommand_CanExecute))]
        async Task DeleteSelectedServers()
        {
            try
            {
                MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                       string.Format(Strings.DialogDeleteSelectionFormatedHeadline, Strings.Servers),
                       string.Format(Strings.DialogDeleteSelectionFormatedContent, Strings.Servers),
                       MessageDialogStyle.AffirmativeAndNegative
                       );
                if (res == MessageDialogResult.Affirmative)
                {

                    IList collection = new ArrayList(SelectedServersList);
                    for (int i = 0; i < collection.Count; i++)
                    {
                        if (collection[i] is not OctoPrintClient obj)
                        {
                            continue;
                        }
                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, obj));
                        _ = Servers.Remove(obj);
                    }
                    OnPropertyChanged(nameof(Servers));
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand EditSelectedServerCommand => new RelayCommand(async (p) => await EditSelectedServer(), p => EditSelectedServerCommand_CanExecute());
        bool EditSelectedServerCommand_CanExecute() => SelectedServer is not null;
        [RelayCommand(CanExecute = nameof(EditSelectedServerCommand_CanExecute))]
        async Task EditSelectedServer()
        {
            try
            {
                OctoPrintClient? server = SelectedServer;
                CustomDialog _dialog = new() { Title = Strings.EditServer };
                OctoPrintNewServerDialogViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    UpdateServerFromInstance(instance, server);

                    await DatabaseHandler.Instance.SetSettingsAsync(ApplicationSettingsKey.OctoPrint_Servers, Servers);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventEditedItemFormated, server, server));
                }, instance =>
                {
                    _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                    _dialogCoordinator,
                    server
                );

                _dialog.Content = new OctoPrintNewServerDialog()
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
        #endregion

        #region TemplateCommands

        //public ICommand DeleteServerCommand => new RelayCommand(async (p) => await DeleteServerAction(p));
        [RelayCommand]
        async Task DeleteServer(object parameter)
        {
            try
            {
                if (parameter is OctoPrintClient instance)
                {
                    MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogDeleteMaterialHeadline, Strings.DialogDeleteMaterialContent,
                        MessageDialogStyle.AffirmativeAndNegative
                        );
                    if (res == MessageDialogResult.Affirmative)
                    {
                        await DispatchManager.UpdateUIThreadSaveAsync(() => _ = Servers.Remove(instance));
                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, instance.ToString()));
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand EditServerCommand => new RelayCommand(async (p) => await EditServerAction(p));
        [RelayCommand]
        async Task EditServer(object parameter)
        {
            try
            {
                if (parameter is not OctoPrintClient server)
                {
                    return;
                }
                CustomDialog _dialog = new() { Title = Strings.EditServer };
                OctoPrintNewServerDialogViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    UpdateServerFromInstance(instance, server);
                    await DatabaseHandler.Instance.SetSettingsAsync(ApplicationSettingsKey.OctoPrint_Servers, Servers);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventEditedItemFormated, server, (OctoPrintClient)parameter));
                }, instance =>
                {
                    _ = _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                    _dialogCoordinator,
                    server
                );
                _dialog.Content = new OctoPrintNewServerDialog()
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

        //public ICommand RefreshServerCommand => new RelayCommand(async (p) => await RefreshServerAction(p));
        [RelayCommand]
        async Task RefreshServer(object parameter)
        {
            try
            {
                if (parameter is OctoPrintClient instance)
                {
                    await instance.CheckOnlineAsync();
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand OpenServerCommand => new RelayCommand(async (p) => await OpenServerAction(p));
        [RelayCommand]
        async Task OpenServer(object parameter)
        {
            try
            {
                if (parameter is not OctoPrintClient instance)
                {
                    return;
                }
                string uri = instance.FullWebAddress;
                await ConfirmExternalUriHelper.OpenExternalUriAsync(uri, this, _dialogCoordinator);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        #endregion

        #endregion

        #region Methods

        void UpdateServerFromInstance(OctoPrintNewServerDialogViewModel instance, OctoPrintClient server)
        {
            try
            {
                OctoPrintClient newServer = InstanceConverter.GetServerFromInstance(instance, server);
                if (newServer.IsReady)
                {
                    _ = Task.Run(async () =>
                    {
                        await server.CheckOnlineAsync();
                        OnPropertyChanged(nameof(server));
                    });
                }
                OnPropertyChanged(nameof(Servers));
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorFormatThreadSave(logger, Strings.DialogExceptionFormatedContent, exc.Message, exc.TargetSite);
            }
        }
        public async Task CheckServersOnlineStateAsync()
        {

            List<Task> tasks = [];
            foreach (OctoPrintClient server in Servers)
            {
                tasks.Add(Task.Run(async () =>
                {
                    try
                    {
                        await server.CheckOnlineAsync();
                        OnPropertyChanged(nameof(server));
                    }
                    catch (Exception exc)
                    {
                        LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                        EventManager.Instance.LogError(exc);
                    }
                }));
            }
            await Task.WhenAll(tasks);
        }

        #endregion

        #region Lifecycle
        public async Task OnViewVisibleAsync()
        {
            await Task.Run(async () =>
            {
                await LoadDatabaseSettings();
                await DispatchManager.UpdateUIThreadSaveAsync(() =>
                {
                    OnPropertyChanged(nameof(IsLicenseValid));
                });
                await CheckServersOnlineStateAsync();
            });
        }

        public void OnViewHide()
        {

        }
        #endregion
    }
}
