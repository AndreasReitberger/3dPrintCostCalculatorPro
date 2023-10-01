using AndreasReitberger.API.Repetier;
using AndreasReitberger.API.Repetier.Enum;
using AndreasReitberger.API.Repetier.Models;
using MahApps.Metro.Controls.Dialogs;
using MahApps.Metro.SimpleChildWindow;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Dispatch;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using PrintCostCalculator3d.Views;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace PrintCostCalculator3d.ViewModels
{
    class SettingsRepetierServerViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

        #region Servers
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

        RepetierClient _selectedServer;
        public RepetierClient SelectedServer
        {
            get => _selectedServer;
            set
            {
                if (_selectedServer == value) return;
                _selectedServer = value;
                OnPropertyChanged();
            }
        }

        IList _selectedServersList = new ArrayList();
        public IList SelectedServersList
        {
            get => _selectedServersList;
            set
            {
                if (Equals(value, _selectedServersList))
                    return;
                _selectedServersList = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Instance
        RepetierClient RepetierServerPro;

        bool _showRepetierServerFunctions = true;
        public bool ShowRepetierServerFunctions
        {
            get => _showRepetierServerFunctions;
            set
            {
                if (_showRepetierServerFunctions == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_ShowFunctions, value);
                }
                _showRepetierServerFunctions = value;
                OnPropertyChanged();
            }
        }

        string _testfile = string.Empty;
        public string Testfile
        {
            get => _testfile;
            set
            {
                if (_testfile == value) return;
                _testfile = value;
                OnPropertyChanged();
            }
        }

        string _address;
        public string Address
        {
            get => _address;
            set
            {
                if (_address == value) return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_Address, value);
                }
                _address = value;
                OnPropertyChanged();
            }
        }

        int _port = GlobalStaticConfiguration.RepetierServerPro_DefaultPort;
        public int Port
        {
            get => _port;
            set
            {
                if (_port == value) return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_Port, value);
                }
                _port = value;
                OnPropertyChanged();
            }
        }

        string _api;
        public string API
        {
            get => _api;
            set
            {
                if (_api == value) return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_API, value);
                }
                _api = value;
                OnPropertyChanged();
            }
        }

        string _printerSlug;
        public string PrinterSlug
        {
            get => _printerSlug;
            set
            {
                if (_printerSlug == value) return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_LastPrinterSlug, value);
                }
                _printerSlug = value;
                OnPropertyChanged();
            }
        }

        bool _EnableLogging = true;
        public bool EnableLogging
        {
            get => _EnableLogging;
            set
            {
                if (_EnableLogging == value) return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_EnableLogging, value);
                }
                _EnableLogging = value;
                OnPropertyChanged();
            }
        }

        bool _EnableSecureConnection = false;
        public bool EnableSecureConnection
        {
            get => _EnableSecureConnection;
            set
            {
                if (_EnableSecureConnection == value)
                    return;
                _EnableSecureConnection = value;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_EnableSecureConnection, value);
                }
                OnPropertyChanged();
            }
        }
        #endregion

        #region Dynamic
        RepetierPrinter _selectedPrinter;
        public RepetierPrinter SelectedPrinter
        {
            get => _selectedPrinter;
            set
            {
                if (_selectedPrinter != value)
                {
                    _selectedPrinter = value;
                    OnPropertyChanged();
                }
            }
        }

        ObservableCollection<RepetierPrinter> _printers = new();
        public ObservableCollection<RepetierPrinter> Printers
        {
            get => _printers;
            set
            {
                if (_printers != value)
                {
                    _printers = value;
                    OnPropertyChanged();
                }
            }
        }
        #endregion

        #endregion

        #region Constructor, Load Settings
        public SettingsRepetierServerViewModel(IDialogCoordinator instance)
        {
            _dialogCoordinator = instance;
        }

        void Servers_CollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_Servers, Servers);
            //SettingsManager.Save();
        }
        #endregion

        #region Methods
        void InitRepetierServerPro()
        {
            RepetierServerPro = new(Address, API, Port, EnableSecureConnection);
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
                        ApplicationSettingsKey.RepetierServerPro_ShowFunctions,
                        ApplicationSettingsKey.RepetierServerPro_EnableLogging,
                        ApplicationSettingsKey.RepetierServerPro_EnableSecureConnection,
                        ApplicationSettingsKey.RepetierServerPro_LastPrinterSlug,
                        ApplicationSettingsKey.RepetierServerPro_API,
                        ApplicationSettingsKey.RepetierServerPro_Address,

                    });

                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            Servers = DatabaseHandler.Instance.GetSettingsObject<ObservableCollection<RepetierClient>>(settings, ApplicationSettingsKey.RepetierServerPro_Servers, new());
                            Servers.CollectionChanged += Servers_CollectionChanged;

                            ShowRepetierServerFunctions = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.RepetierServerPro_ShowFunctions, true);
                            EnableLogging = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.RepetierServerPro_EnableLogging, true);
                            EnableSecureConnection = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.RepetierServerPro_EnableSecureConnection, true);

                            PrinterSlug = DatabaseHandler.Instance.GetSettingsObject<string>(settings, ApplicationSettingsKey.RepetierServerPro_LastPrinterSlug);
                            API = DatabaseHandler.Instance.GetSettingsObject<string>(settings, ApplicationSettingsKey.RepetierServerPro_API);
                            Address = DatabaseHandler.Instance.GetSettingsObject<string>(settings, ApplicationSettingsKey.RepetierServerPro_Address);
                            //UpdateInterval = DatabaseHandler.Instance.GetSettingsObject<int>(settings, ApplicationSettingsKey.OctoPrint_UpdateInterval, GlobalStaticConfiguration.OctoPrint_DefaultUpdateInterval);

                            IsLoading = false;
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(SettingsRepetierServerViewModel));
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

        public ICommand BrowseFileCommand => new RelayCommand(p => BrowseFileAction());
        void BrowseFileAction()
        {
            var openFileDialog = new System.Windows.Forms.OpenFileDialog
            {
                Filter = StaticStrings.FilterGCodeFile
            };

            if (openFileDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                Testfile = openFileDialog.FileName;
        }


        public ICommand SendTestFileCommand => new RelayCommand(async (p) => await SendTestFileAction());
        async Task SendTestFileAction()
        {
            if (string.IsNullOrEmpty(Testfile))
            {
                await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogGcodeFileSentSuccessfullyHeadline,
                    string.Format(Strings.DialogGcodeFileSentSuccessfullyFormatedContent, Testfile)
                    );
                return;
            }
            InitRepetierServerPro();
            var res = await RepetierServerPro.SendGcodeAsync(PrinterSlug, Testfile);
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

        public ICommand SelectedPrinterChangedCommand => new RelayCommand((p) => SelectedPrinterChangedAction(p));
        void SelectedPrinterChangedAction(object p)
        {
            if (p is RepetierPrinter printer)
            {
                PrinterSlug = printer.Slug;
            }
        }

        public ICommand LoadPrinterListCommand => new RelayCommand(async (p) => await LoadPrinterListAction(p));
        async Task LoadPrinterListAction(object p)
        {
            try
            {
                InitRepetierServerPro();
                await RepetierServerPro.CheckOnlineAsync();
                if (RepetierServerPro.IsOnline)
                {
                    //var printers = await RepetierServerPro.GetPrinterInfoResponeAsync();
                    Printers = await RepetierServerPro.GetPrintersAsync();
                    if (Printers?.Count > 0)
                    {
                        SelectedPrinter = Printers[0];
                        PrinterSlug = SelectedPrinter.Slug;
                    }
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
            }
        }

        #region MultiServers
        public ICommand AddServerToListCommand => new RelayCommand((p) => AddServerToListAction());
        void AddServerToListAction()
        {
            try
            {
                RepetierClient server = new(Address, API, Port, EnableSecureConnection);
                Servers.Add(server);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }

        public ICommand AddNewServerCommand => new RelayCommand(async (p) => await AddNewServerAction());
        async Task AddNewServerAction()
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
                _ = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogExceptionHeadline,
                        string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                        );
            }
        }

        public ICommand AddNewServerChildWindowCommand => new RelayCommand(async (p) => await AddNewServerChildWindowAction());
        async Task AddNewServerChildWindowAction()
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
                _ = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogExceptionHeadline,
                        string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                        );
            }
        }

        public ICommand DeleteSelectedServersCommand => new RelayCommand(async (p) => await DeleteSelectedServersAction(), p => DeleteSelectedServerCommand_CanExecute());
        bool DeleteSelectedServerCommand_CanExecute()
        {
            return SelectedServer != null;
        }
        async Task DeleteSelectedServersAction()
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
                        _ = Servers.Remove(obj);
                    }
                    OnPropertyChanged(nameof(Servers));
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }

        public ICommand EditSelectedServerCommand => new RelayCommand(async (p) => await EditSelectedServerAction(), p => EditSelectedServerCommand_CanExecute());
        bool EditSelectedServerCommand_CanExecute()
        {
            return SelectedServer != null;
        }
        async Task EditSelectedServerAction()
        {
            try
            {
                RepetierClient server = SelectedServer;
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
            }
        }
        #endregion

        #region TemplateCommands

        public ICommand DeleteServerCommand => new RelayCommand(async (p) => await DeleteServerAction(p));
        async Task DeleteServerAction(object parameter)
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
                        _ = Servers.Remove(instance);
                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, instance.ToString()));
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }

        public ICommand EditServerCommand => new RelayCommand(async (p) => await EditServerAction(p));
        async Task EditServerAction(object parameter)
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
            }
        }

        public ICommand RefreshServerCommand => new RelayCommand(async (p) => await RefreshServerAction(p));
        async Task RefreshServerAction(object parameter)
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
            }
        }

        public ICommand OpenServerCommand => new RelayCommand(async (p) => await OpenServerAction(p));
        async Task OpenServerAction(object parameter)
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
            }
        }

        /* Not supported yet
        public ICommand DuplicateServerCommand => new RelayCommand(async (p) => await DuplicateServerAction(p));
        async Task DuplicateServerAction(object parameter)
        {
            try
            {
                if (parameter is RepetierClient server)
                {
                    IEnumerable<RepetierClient> duplicates = Servers.Where(m => m.ServerName.StartsWith(m.ServerName.Split('_')[0]));

                    RepetierClient newServer = (RepetierClient)server.Clone();
                    newServer.Id = Guid.NewGuid();
                    newServer.ServerName = string.Format("{0}_{1}", newServer.ServerName.Split('_')[0], duplicates.Count());

                    await newServer.CheckOnlineAsync();
                    Servers.Add(newServer);

                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, newServer.ServerName));
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }
        */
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

            List<Task> tasks = new();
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
                await LoadDatabaseSettingsAction();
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
