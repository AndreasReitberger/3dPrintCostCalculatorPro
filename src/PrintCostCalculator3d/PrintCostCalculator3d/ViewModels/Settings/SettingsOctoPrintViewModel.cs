using AndreasReitberger;
using AndreasReitberger.API.OctoPrint;
using AndreasReitberger.API.OctoPrint.Models;
using AndreasReitberger.Models;
using MahApps.Metro.Controls.Dialogs;
using MahApps.Metro.SimpleChildWindow;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Database;
using PrintCostCalculator3d.Models.Dispatch;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using PrintCostCalculator3d.Views;
using System;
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
    class SettingsOctoPrintViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

        #region Servers
        ObservableCollection<OctoPrintClient> _servers = new();
        public ObservableCollection<OctoPrintClient> Servers
        {
            get => _servers;
            set
            {
                if (_servers == value) return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.OctoPrint_Servers, value);
                }
                _servers = value;
                OnPropertyChanged();
            }
        }

        OctoPrintClient _selectedServer;
        public OctoPrintClient SelectedServer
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

        OctoPrintClient OctoPrint;

        int _updateInterval = GlobalStaticConfiguration.OctoPrint_DefaultUpdateInterval;
        public int UpdateInterval
        {
            get => _updateInterval;
            set
            {
                if (_updateInterval == value) return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.OctoPrint_UpdateInterval, value);
                }

                _updateInterval = value;
                OnPropertyChanged();
            }
        }

        int _updateMinInterval = GlobalStaticConfiguration.OctoPrint_MinUpdateInterval;
        public int UpdateMinInterval
        {
            get => _updateMinInterval;
            set
            {
                if (_updateMinInterval == value) return;
                _updateMinInterval = value;
                OnPropertyChanged();
            }
        }

        int _updateMaxInterval = GlobalStaticConfiguration.OctoPrint_MaxUpdateInterval;
        public int UpdateMaxInterval
        {
            get => _updateMaxInterval;
            set
            {
                if (_updateMaxInterval == value) return;
                _updateMaxInterval = value;
                OnPropertyChanged();
            }
        }

        bool _showOctoPrintFunctions = true;
        public bool ShowOctoPrintFunctions
        {
            get => _showOctoPrintFunctions;
            set
            {
                if (_showOctoPrintFunctions == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.OctoPrint_ShowFunctions, value);
                }
                _showOctoPrintFunctions = value;
                OnPropertyChanged();
            }
        }

        string _testfile = string.Empty;
        public string Testfile
        {
            get => _testfile;
            set
            {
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
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.OctoPrint_Address, value);
                }
                _address = value;
                OnPropertyChanged();
            }
        }

        int _port = GlobalStaticConfiguration.OctoPrint_DefaultPort;
        public int Port
        {
            get => _port;
            set
            {
                if (_port == value) return;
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
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.OctoPrint_API, value);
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
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.OctoPrint_LastUsedPrinter, value);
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
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.OctoPrint_EnableLogging, value);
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
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.OctoPrint_EnableSecureConnection, value);
                }
                OnPropertyChanged();
            }
        }
        #endregion

        #region Dynamic
        OctoPrintPrinter _selectedPrinterProfile;
        public OctoPrintPrinter SelectedPrinterProfile
        {
            get => _selectedPrinterProfile;
            set
            {
                if (_selectedPrinterProfile.Equals(value)) return;
                _selectedPrinterProfile = value;
                OnPropertyChanged();
            }
        }

        ObservableCollection<OctoPrintPrinter> _printerProfiles = new();
        public ObservableCollection<OctoPrintPrinter> PrinterProfiles
        {
            get => _printerProfiles;
            set
            {
                if (_printerProfiles == value) return;
                _printerProfiles = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #endregion

        #region Constructor, Load Settings
        public SettingsOctoPrintViewModel(IDialogCoordinator instance)
        {
            _dialogCoordinator = instance;
        }

        void Servers_CollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.OctoPrint_Servers, Servers);
            //SettingsManager.Save();
        }
        #endregion

        #region Methods
        void InitOctoPrint()
        {
            OctoPrint = new OctoPrintClient()
            {
                ServerAddress = Address,
                ApiKey = API,
                IsSecure = EnableSecureConnection,
            };
        }
        #endregion

        #region iCommands & Actions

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
                        ApplicationSettingsKey.OctoPrint_Servers,
                        ApplicationSettingsKey.OctoPrint_ShowFunctions,
                        ApplicationSettingsKey.OctoPrint_EnableLogging,
                        ApplicationSettingsKey.OctoPrint_EnableSecureConnection,
                        ApplicationSettingsKey.OctoPrint_LastUsedPrinter,
                        ApplicationSettingsKey.OctoPrint_API,
                        ApplicationSettingsKey.OctoPrint_Address,
                        ApplicationSettingsKey.OctoPrint_UpdateInterval,

                    });

                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            Servers = DatabaseHandler.Instance.GetSettingsObject<ObservableCollection<OctoPrintClient>>(settings, ApplicationSettingsKey.OctoPrint_Servers, new());
                            Servers.CollectionChanged += Servers_CollectionChanged;

                            ShowOctoPrintFunctions = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.OctoPrint_ShowFunctions, true);
                            EnableLogging = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.OctoPrint_EnableLogging, true);
                            EnableSecureConnection = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.OctoPrint_EnableSecureConnection, true);

                            PrinterSlug = DatabaseHandler.Instance.GetSettingsObject<string>(settings, ApplicationSettingsKey.OctoPrint_LastUsedPrinter);
                            API = DatabaseHandler.Instance.GetSettingsObject<string>(settings, ApplicationSettingsKey.OctoPrint_API);
                            Address = DatabaseHandler.Instance.GetSettingsObject<string>(settings, ApplicationSettingsKey.OctoPrint_Address);
                            UpdateInterval = DatabaseHandler.Instance.GetSettingsObject<int>(settings, ApplicationSettingsKey.OctoPrint_UpdateInterval, GlobalStaticConfiguration.OctoPrint_DefaultUpdateInterval);

                            IsLoading = false;
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(SettingsOctoPrintViewModel));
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
            System.Windows.Forms.OpenFileDialog openFileDialog = new()
            {
                Filter = StaticStrings.FilterGCodeFile
            };
            if (openFileDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                Testfile = openFileDialog.FileName;
            }
        }

        public ICommand SendTestFileCommand => new RelayCommand((p) => SendTestFileAction());

        void SendTestFileAction()
        {
            /*
            if (string.IsNullOrEmpty(testfile))
            {
                await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogGcodeFileSentSuccessfullyHeadline,
                    string.Format(Strings.DialogGcodeFileSentSuccessfullyFormatedContent, testfile)
                    );
                return;
            }
            initRepetierServerPro();
            var res = await RepetierServerPro.sendGcode(testfile);
            if (res == RepetierErrorCodes.SUCCESS)
            {
                await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogGcodeFileSentSuccessfullyHeadline,
                    string.Format(Strings.DialogGcodeFileSentSuccessfullyFormatedContent, testfile)
                    , MessageDialogStyle.Affirmative);
            }
            else
            {
                await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogGcodeFileSentFailedHeadline,
                    string.Format(Strings.DialogGcodeFileSentFailedFormatedContent, testfile)
                    , MessageDialogStyle.Affirmative);
            }
            */
        }

        public ICommand LoadPrinterListCommand => new RelayCommand(async (p) => await LoadPrinterListAction(p));
        async Task LoadPrinterListAction(object p)
        {
            try
            {
                IsLoadingPrinters = true;
                InitOctoPrint();
                ObservableCollection<OctoPrintPrinter> res = await OctoPrint.GetAllPrinterProfilesAsync();
                if (res != null)
                {
                    PrinterProfiles = res;

                    if (PrinterProfiles != null)
                    {
                        OctoPrintPrinter profile = PrinterProfiles.FirstOrDefault(pair => pair.Id == PrinterSlug);
                        SelectedPrinterProfile = profile ?? PrinterProfiles.ElementAt(0);
                    }
                }
                else
                {
                    _ = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogNoPrinterProfileFoundHeadline,
                        Strings.DialogNoPrinterProfileFoundContent
                        );
                }
                IsLoadingPrinters = false;
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                IsLoadingPrinters = false;
            }
        }

        #region MultiServers
        public ICommand AddServerToListCommand => new RelayCommand((p) => AddServerToListAction());
        void AddServerToListAction()
        {
            try
            {
                OctoPrintClient server = new(Address, API, Port, EnableSecureConnection);
                Servers.Add(server);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                IsLoadingPrinters = false;
            }
        }

        public ICommand SelectedPrinterChangedCommand => new RelayCommand((p) => SelectedPrinterChangedAction(p));
        void SelectedPrinterChangedAction(object p)
        {
            try
            {
                PrinterSlug = SelectedPrinterProfile.Id;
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
                OctoPrintClient server = SelectedServer;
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
            }
        }
        #endregion

        #region TemplateCommands

        public ICommand DeleteServerCommand => new RelayCommand(async (p) => await DeleteServerAction(p));
        async Task DeleteServerAction(object parameter)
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

        public ICommand DuplicateServerCommand => new RelayCommand((p) => DuplicateServerAction(p));
        void DuplicateServerAction(object parameter)
        {
            try
            {
                /*
                Material3d material = parameter as Material3d;
                if (material != null)
                {
                    var duplicates = Materials.Where(mat => mat.Name.StartsWith(material.Name.Split('_')[0]));

                    Material3d newMaterial = (Material3d)material.Clone();
                    newMaterial.Id = Guid.NewGuid();
                    newMaterial.Name = string.Format("{0}_{1}", newMaterial.Name.Split('_')[0], duplicates.Count());
                    Materials.Add(newMaterial);
                    MaterialViews.Refresh();

                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, newMaterial.Name));
                
                }*/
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
            }
        }

        public ICommand RefreshServerCommand => new RelayCommand(async (p) => await RefreshServerAction(p));
        async Task RefreshServerAction(object parameter)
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
            }
        }

        public ICommand OpenServerCommand => new RelayCommand(async (p) => await OpenServerAction(p));
        async Task OpenServerAction(object parameter)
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

            List<Task> tasks = new();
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
