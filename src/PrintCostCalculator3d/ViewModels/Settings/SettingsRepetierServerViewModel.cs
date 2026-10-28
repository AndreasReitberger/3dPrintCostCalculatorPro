using AndreasReitberger.API.OctoPrint;
using AndreasReitberger.API.Print3dServer.Core.Interfaces;
using AndreasReitberger.API.Repetier;
using AndreasReitberger.API.Repetier.Enum;
using AndreasReitberger.API.Repetier.Models;
using CommunityToolkit.Mvvm.Input;
using MahApps.Metro.Controls.Dialogs;
using MahApps.Metro.SimpleChildWindow;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Views;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using EventManager = PrintCostCalculator3d.Models.EventLogger.EventManager;

namespace PrintCostCalculator3d.ViewModels
{
    public partial class SettingsRepetierServerViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

        #region Servers
        [ObservableProperty]
        public partial ObservableCollection<RepetierClient> Servers { get; set; } = [];
        partial void OnServersChanged(ObservableCollection<RepetierClient> value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_Servers, value);
            }
        }

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(DeleteSelectedServersCommand))]
        [NotifyCanExecuteChangedFor(nameof(EditSelectedServerCommand))]
        public partial RepetierClient? SelectedServer { get; set; }

        [ObservableProperty]
        public partial IList SelectedServersList { get; set; } = new ArrayList();

        #endregion

        #region Instance
        [ObservableProperty]
        public partial RepetierClient? RepetierServerPro { get; set; }

        [ObservableProperty]
        public partial bool ShowRepetierServerFunctions { get; set; } = true;

        partial void OnShowRepetierServerFunctionsChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_ShowFunctions, value);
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
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_Address, value);
            }
        }

        [ObservableProperty]
        public partial int Port { get; set; } = GlobalStaticConfiguration.RepetierServerPro_DefaultPort;

        partial void OnPortChanged(int value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_Port, value);
            }
        }

        [ObservableProperty]
        public partial string API { get; set; } = string.Empty;

        partial void OnAPIChanged(string value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_API, value);
            }
        }

        [ObservableProperty]
        public partial string PrinterSlug { get; set; } = string.Empty;

        partial void OnPrinterSlugChanged(string value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_LastPrinterSlug, value);
            }
        }

        [ObservableProperty]
        public partial bool EnableLogging { get; set; } = true;

        partial void OnEnableLoggingChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_EnableLogging, value);
            }
        }

        [ObservableProperty]
        public partial bool EnableSecureConnection { get; set; } = false;

        partial void OnEnableSecureConnectionChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_EnableSecureConnection, value);
            }
        }

        #endregion

        #region Dynamic
        [ObservableProperty]
        public partial IPrinter3d? SelectedPrinter { get; set; }

        [ObservableProperty]
        public new partial ObservableCollection<IPrinter3d> Printers { get; set; } = [];

        #endregion

        #endregion

        #region Constructor, Load Settings
        public SettingsRepetierServerViewModel(IDialogCoordinator instance)
        {
            _dialogCoordinator = instance;
            IsLicenseValid = LicenseManager.LicensesIsValid;
        }

        void Servers_CollectionChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_Servers, Servers);
            //SettingsManager.Save();
        }
        #endregion

        #region Methods
        void InitRepetierServer()
        {
            string host = $"{(EnableSecureConnection ? "https://" : "http://")}{Address}:{Address}";
            string ws = $"{(EnableSecureConnection ? "wss://" : "ws://")}{Address}:{Address}/socket";
            RepetierServerPro = new RepetierClient.RepetierConnectionBuilder()
                .WithServerAddress(host)
                .WithApiKey(API)
                .WithWebSocket(ws)
                .WithTimeout(100)
                .Build();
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
                        ApplicationSettingsKey.RepetierServerPro_Servers,
                        ApplicationSettingsKey.RepetierServerPro_ShowFunctions,
                        ApplicationSettingsKey.RepetierServerPro_EnableLogging,
                        ApplicationSettingsKey.RepetierServerPro_EnableSecureConnection,
                        ApplicationSettingsKey.RepetierServerPro_LastPrinterSlug,
                        ApplicationSettingsKey.RepetierServerPro_API,
                        ApplicationSettingsKey.RepetierServerPro_Address,

                    ]);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            Servers = DatabaseHandler.GetSettingsObject<ObservableCollection<RepetierClient>>(settings, ApplicationSettingsKey.RepetierServerPro_Servers, [], settings: RepetierClient.DefaultNewtonsoftJsonSerializerSettings);
                            Servers ??= [];
                            Servers.CollectionChanged += Servers_CollectionChanged;

                            ShowRepetierServerFunctions = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.RepetierServerPro_ShowFunctions, true);
                            EnableLogging = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.RepetierServerPro_EnableLogging, true);
                            EnableSecureConnection = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.RepetierServerPro_EnableSecureConnection, true);

                            PrinterSlug = DatabaseHandler.GetSettingsObject<string>(settings, ApplicationSettingsKey.RepetierServerPro_LastPrinterSlug);
                            API = DatabaseHandler.GetSettingsObject<string>(settings, ApplicationSettingsKey.RepetierServerPro_API);
                            Address = DatabaseHandler.GetSettingsObject<string>(settings, ApplicationSettingsKey.RepetierServerPro_Address);
                            //UpdateInterval = DatabaseHandler.GetSettingsObject<int>(settings, ApplicationSettingsKey.OctoPrint_UpdateInterval, GlobalStaticConfiguration.OctoPrint_DefaultUpdateInterval);

                            IsLoading = false;
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(SettingsRepetierServerViewModel));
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
                Testfile = openFileDialog.FileName;
        }


        //public ICommand SendTestFileCommand => new RelayCommand(async (p) => await SendTestFile());
        [RelayCommand]
        async Task SendTestFile()
        {
            if (string.IsNullOrEmpty(Testfile))
            {
                await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogGcodeFileSentSuccessfullyHeadline,
                    string.Format(Strings.DialogGcodeFileSentSuccessfullyFormatedContent, Testfile)
                    );
                return;
            }
            InitRepetierServer();
            RepetierErrorCodes res = await RepetierServerPro.SendGcodeFileAsync(PrinterSlug, Testfile);
            if (res == RepetierErrorCodes.SUCCESS)
            {
                await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogGcodeFileSentSuccessfullyHeadline,
                    string.Format(Strings.DialogGcodeFileSentSuccessfullyFormatedContent, Testfile)
                    , MessageDialogStyle.Affirmative);
            }
            else
            {
                await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogGcodeFileSentFailedHeadline,
                    string.Format(Strings.DialogGcodeFileSentFailedFormatedContent, Testfile)
                    , MessageDialogStyle.Affirmative);
            }
        }

        //public ICommand SelectedPrinterChangedCommand => new RelayCommand((p) => SelectedPrinterChangedAction(p));
        [RelayCommand]
        void SelectedPrinterChanged(object p)
        {
            if (p is RepetierPrinter printer)
            {
                PrinterSlug = printer.Slug;
            }
        }

        //public ICommand LoadPrinterListCommand => new RelayCommand(async (p) => await LoadPrinterListAction(p));
        [RelayCommand]
        async Task LoadPrinterList(object p)
        {
            try
            {
                InitRepetierServer();
                await RepetierServerPro.CheckOnlineAsync();
                if (RepetierServerPro.IsOnline)
                {
                    List<IPrinter3d> printers = await RepetierServerPro.GetPrintersAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Printers = [.. printers];
                        if (Printers?.Count > 0)
                        {
                            SelectedPrinter = Printers[0];
                            PrinterSlug = SelectedPrinter.Slug;
                        }
                    });
                }
                else
                {
                    await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogRepetierServerProOfflineHeadline,
                        Strings.DialogRepetierServerProOfflineContent
                        );
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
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
                string ws = $"{(EnableSecureConnection ? "wss://" : "ws://")}{Address}:{Port}/socket";
                RepetierClient server = new RepetierClient.RepetierConnectionBuilder()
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

        //public ICommand AddNewServerCommand => new RelayCommand(async (p) => await AddNewServer());
        [RelayCommand]
        async Task AddNewServer()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.NewServer };
                RepetierServerProNewServerDialogViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    RepetierClient server = InstanceConverter.GetServerFromInstance(instance);
                    Servers.Add(server);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, server.ToString()));
                }, instance =>
                {
                    _ = _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                    _dialogCoordinator
                );

                _dialog.Content = new RepetierServerProNewServerDialog()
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
                RepetierServerProNewServerDialogViewModel newViewModel = new(instance =>
                {
                    _ = _childWindow.Close();

                    RepetierClient server = InstanceConverter.GetServerFromInstance(instance);
                    Servers.Add(server);

                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, server.ToString()));
                }, instance =>
                {
                    _ = _childWindow.Close();
                },
                    _dialogCoordinator
                );

                _childWindow.Content = new RepetierServerProNewServerDialog()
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
                        if (collection[i] is not RepetierClient obj)
                        {
                            continue;
                        }
                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, obj));
                        await DispatchManager.UpdateUIThreadSaveAsync(() => _ = Servers.Remove(obj));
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
                RepetierClient? server = SelectedServer;
                CustomDialog _dialog = new() { Title = Strings.EditServer };
                RepetierServerProNewServerDialogViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    UpdateServerFromInstance(instance, server);
                    await DatabaseHandler.Instance.SetSettingsAsync(ApplicationSettingsKey.RepetierServerPro_Servers, Servers);

                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventEditedItemFormated, server, server));
                }, instance =>
                {
                    _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                    _dialogCoordinator,
                    server
                );

                _dialog.Content = new RepetierServerProNewServerDialog()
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
                if (parameter is RepetierClient instance)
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
                if (parameter is not RepetierClient server)
                {
                    return;
                }
                CustomDialog _dialog = new() { Title = Strings.EditServer };
                RepetierServerProNewServerDialogViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    UpdateServerFromInstance(instance, server);

                    await DatabaseHandler.Instance.SetSettingsAsync(ApplicationSettingsKey.RepetierServerPro_Servers, Servers);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventEditedItemFormated, server, (RepetierClient)parameter));
                }, instance =>
                {
                    _ = _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                    _dialogCoordinator,
                    server
                );
                _dialog.Content = new RepetierServerProNewServerDialog()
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
                if (parameter is RepetierClient instance)
                {
                    instance.Error += (s, e) =>
                    {

                    };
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
                if (parameter is not RepetierClient instance)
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

        void UpdateServerFromInstance(RepetierServerProNewServerDialogViewModel instance, RepetierClient server)
        {
            try
            {
                RepetierClient newServer = InstanceConverter.GetServerFromInstance(instance, server);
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
            foreach (RepetierClient server in Servers)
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
