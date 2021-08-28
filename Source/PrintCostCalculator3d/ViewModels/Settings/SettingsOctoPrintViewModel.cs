using AndreasReitberger;
using AndreasReitberger.Models;
using MahApps.Metro.Controls.Dialogs;
using MahApps.Metro.SimpleChildWindow;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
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
        #endregion

        #region Servers
        ObservableCollection<OctoPrintServer> _servers = new();
        public ObservableCollection<OctoPrintServer> Servers
        {
            get => _servers;
            set
            {
                if (_servers == value) return;
                if (!IsLoading)
                    SettingsManager.Current.OctoPrintServers = value;
                _servers = value;
                OnPropertyChanged();
            }
        }

        OctoPrintServer _selectedServer;
        public OctoPrintServer SelectedServer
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

        OctoPrintServer OctoPrint;

        int _updateInterval = GlobalStaticConfiguration.OctoPrint_DefaultUpdateInterval;
        public int UpdateInterval
        {
            get => _updateInterval;
            set
            {
                if (_updateInterval == value) return;
                if (!IsLoading)
                    SettingsManager.Current.OctoPrint_UpdateInterval = value;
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
                    SettingsManager.Current.OctoPrint_ShowFunctions = value;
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
                    SettingsManager.Current.OctoPrint_Address = value;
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
                    SettingsManager.Current.OctoPrint_API = value;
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
                    SettingsManager.Current.OctoPrint_LastUsedPrinter = value;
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
                if (_EnableLogging == value)return;
                
                if (!IsLoading)
                    SettingsManager.Current.OctoPrint_EnableLogging = value;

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
                    SettingsManager.Current.OctoPrint_EnableSecureConnection = value;
                OnPropertyChanged();
            }
        }

        bool _IsLoadingPrinters = false;
        public bool IsLoadingPrinters
        {
            get => _IsLoadingPrinters;
            set
            {
                if (_IsLoadingPrinters == value)
                    return;
                _IsLoadingPrinters = value;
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
            IsLoading = true;
            LoadSettings();
            IsLoading = false;

            Servers.CollectionChanged += Servers_CollectionChanged;
            Task.Run(async() => await OnViewVisibleAsync());
            //initOctoPrint();
        }

        void Servers_CollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            SettingsManager.Save();
        }

        void LoadSettings()
        {
            Servers = SettingsManager.Current.OctoPrintServers;

            ShowOctoPrintFunctions = SettingsManager.Current.OctoPrint_ShowFunctions;
            UpdateInterval = SettingsManager.Current.OctoPrint_UpdateInterval;
            Address = SettingsManager.Current.OctoPrint_Address;
            API = SettingsManager.Current.OctoPrint_API;
            PrinterSlug = SettingsManager.Current.OctoPrint_LastUsedPrinter;
            EnableSecureConnection = SettingsManager.Current.OctoPrint_EnableSecureConnection;
            EnableLogging = SettingsManager.Current.OctoPrint_EnableLogging;
        }
        #endregion

        #region Methods
        void InitOctoPrint()
        {
            OctoPrint = new OctoPrintServer()
            {
                ServerAddress = Address,
                API = API,
                IsSecure = EnableSecureConnection,
            };
        }
        #endregion

        #region iCommands & Actions
        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }

        public ICommand BrowseFileCommand
        {
            get { return new RelayCommand(p => BrowseFileAction()); }
        }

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

        public ICommand SendTestFileCommand
        {
            get { return new RelayCommand((p) => SendTestFileAction()); }
        }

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

        public ICommand LoadPrinterListCommand
        {
            get => new RelayCommand(async(p) => await LoadPrinterListAction(p));
        }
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
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                IsLoadingPrinters = false;
            }
        }
        public ICommand AddServerToListCommand
        {
            get => new RelayCommand((p) => AddServerToListAction());
        }
        void AddServerToListAction()
        {
            try
            {
                OctoPrintServer server = new(Address, API, Port, EnableSecureConnection);
                Servers.Add(server);
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                IsLoadingPrinters = false;
            }
        }

        public ICommand SelectedPrinterChangedCommand
        {
            get => new RelayCommand((p) => SelectedPrinterChangedAction(p));
        }
        void SelectedPrinterChangedAction(object p)
        {
            try
            {
                PrinterSlug = SelectedPrinterProfile.Id;
            }
            catch(Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }

        
        public ICommand AddNewServerCommand
        {
            get { return new RelayCommand(async (p) => await AddNewServerAction()); }
        }
        async Task AddNewServerAction()
        {
            try
            {
                var _dialog = new CustomDialog() { Title = Strings.NewServer };
                var newViewModel = new OctoPrintNewServerDialogViewModel(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    Servers.Add(GetServerFromInstance(instance));
                    logger.Info(string.Format(Strings.EventAddedItemFormated, Servers[Servers.Count - 1].ToString()));
                }, instance =>
                {
                    _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                    this._dialogCoordinator
                );

                _dialog.Content = new Views.OctoPrintNewServerDialog()
                {
                    DataContext = newViewModel
                };

                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogExceptionHeadline,
                        string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                        );
            }
        }

        public ICommand AddNewServerChildWindowCommand
        {
            get { return new RelayCommand(async (p) => await AddNewServerChildWindowAction()); }
        }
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
                    Servers.Add(GetServerFromInstance(instance));
                    logger.Info(string.Format(Strings.EventAddedItemFormated, Servers[Servers.Count - 1].ToString()));
                }, instance =>
                {
                    _childWindow.Close();
                },
                    _dialogCoordinator
                );

                _childWindow.Content = new Views.OctoPrintNewServerDialog()
                {
                    DataContext = newViewModel
                };
                await ChildWindowManager.ShowChildWindowAsync(Application.Current.MainWindow, _childWindow);
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogExceptionHeadline,
                        string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                        );
            }
        }

        public ICommand DeleteSelectedServersCommand
        {
            get => new RelayCommand(async (p) => await DeleteSelectedServersAction());
        }
        async Task DeleteSelectedServersAction()
        {
            try
            {
                var res = await _dialogCoordinator.ShowMessageAsync(this,
                       string.Format(Strings.DialogDeleteSelectionFormatedHeadline, Strings.Servers), 
                       string.Format(Strings.DialogDeleteSelectionFormatedContent, Strings.Servers),
                       MessageDialogStyle.AffirmativeAndNegative
                       );
                if (res == MessageDialogResult.Affirmative)
                {

                    IList collection = new ArrayList(SelectedServersList);
                    for (int i = 0; i < collection.Count; i++)
                    {
                        if (collection[i] is not OctoPrintServer obj)
                        {
                            continue;
                        }

                        logger.Info(string.Format(Strings.EventDeletedItemFormated, obj));
                        _ = Servers.Remove(obj);
                    }

                    OnPropertyChanged(nameof(Servers));
                }
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }

        public ICommand EditSelectedServerCommand
        {
            get => new RelayCommand(async (p) => await EditSelectedServerAction());
        }
        async Task EditSelectedServerAction()
        {
            try
            {
                OctoPrintServer server = SelectedServer;
                CustomDialog _dialog = new() { Title = Strings.EditServer };
                OctoPrintNewServerDialogViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    UpdateServerFromInstance(instance, server);
                    logger.Info(string.Format(Strings.EventEditedItemFormated, server, server));
                }, instance =>
                {
                    _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                    _dialogCoordinator,
                    server
                );

                _dialog.Content = new Views.OctoPrintNewServerDialog()
                {
                    DataContext = newViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }

        #region TemplateCommands

        public ICommand DeleteServerCommand
        {
            get => new RelayCommand(async (p) => await DeleteServerAction(p));
        }
        async Task DeleteServerAction(object parameter)
        {
            try
            {
                if (parameter is OctoPrintServer instance)
                {
                    MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogDeleteMaterialHeadline, Strings.DialogDeleteMaterialContent,
                        MessageDialogStyle.AffirmativeAndNegative
                        );
                    if (res == MessageDialogResult.Affirmative)
                    {
                        _ = Servers.Remove(instance);
                        logger.Info(string.Format(Strings.EventDeletedItemFormated, instance.ToString()));
                    }
                }
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }

        public ICommand DuplicateServerCommand
        {
            get => new RelayCommand((p) => DuplicateServerAction(p));
        }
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

                    logger.Info(string.Format(Strings.EventAddedItemFormated, newMaterial.Name));
                
                }*/
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }

        public ICommand EditServerCommand
        {
            get => new RelayCommand(async (p) => await EditServerAction(p));
        }
        async Task EditServerAction(object parameter)
        {
            try
            {
                if (parameter is not OctoPrintServer server)
                {
                    return;
                }
                CustomDialog _dialog = new() { Title = Strings.EditServer };
                OctoPrintNewServerDialogViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    UpdateServerFromInstance(instance, server);
                    logger.Info(string.Format(Strings.EventEditedItemFormated, server, (OctoPrintServer)parameter));
                }, instance =>
                {
                    _ = _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                    _dialogCoordinator,
                    server
                );

                _dialog.Content = new Views.OctoPrintNewServerDialog()
                {
                    DataContext = newViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }

        public ICommand RefreshServerCommand
        {
            get => new RelayCommand(async (p) => await RefreshServerAction(p));
        }
        async Task RefreshServerAction(object parameter)
        {
            try
            {
                if (parameter is OctoPrintServer instance)
                {
                    await instance.CheckOnlineAsync();
                }
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }

        public ICommand OpenServerCommand
        {
            get => new RelayCommand(async (p) => await OpenServerAction(p));
        }
        async Task OpenServerAction(object parameter)
        {
            try
            {
                if (parameter is not OctoPrintServer instance)
                {
                    return;
                }

                string uri = instance.ToString();
                if (!string.IsNullOrEmpty(uri))
                {
                    MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogOpenExternalUriHeadline,
                        string.Format(Strings.DialogOpenExternalUriFormatedContent, uri),
                        MessageDialogStyle.AffirmativeAndNegative
                        );
                    if (res == MessageDialogResult.Affirmative)
                    {
                         _ = Process.Start(uri);
                        logger.Info(string.Format(Strings.EventOpenUri, uri));
                    }
                }
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }
        #endregion

        #endregion

        #region Methods
        OctoPrintServer GetServerFromInstance(OctoPrintNewServerDialogViewModel instance, OctoPrintServer server = null)
        {
            OctoPrintServer temp = server ?? new OctoPrintServer();
            try
            {
                temp.Id = instance.Id;
                temp.ServerAddress = instance.Address;
                temp.Port = instance.Port;
                temp.API = instance.API;
                temp.IsSecure = instance.SSL;

                if (temp.IsReady)
                {
                    _ = Task.Run(async () => {
                        await temp.CheckOnlineAsync();
                        OnPropertyChanged(nameof(temp));
                    });
                }
            }
            catch (Exception exc)
            {
                logger.ErrorFormat(Strings.DialogExceptionFormatedContent, exc.Message, exc.TargetSite);
            }
            return temp;
        }
        void UpdateServerFromInstance(OctoPrintNewServerDialogViewModel instance, OctoPrintServer server)
        {
            try
            {
                _ = GetServerFromInstance(instance, server);

                SettingsManager.Current.OctoPrintServers = Servers;
                SettingsManager.Save();

                OnPropertyChanged(nameof(Servers));
            }
            catch (Exception exc)
            {
                logger.ErrorFormat(Strings.DialogExceptionFormatedContent, exc.Message, exc.TargetSite);
            }
        }
        public async Task OnViewVisibleAsync()
        {

            List<Task> tasks = new();
            foreach (OctoPrintServer server in Servers)
            {
                tasks.Add(Task.Run(async () =>
                {
                    try
                    {
                        await server.CheckOnlineAsync();
                        OnPropertyChanged(nameof(server));
                    }
                    catch(Exception exc)
                    {
                        logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                    }
                }));
            }

            await Task.WhenAll(tasks);
        }

        public void OnViewHide()
        {

        }
        #endregion
    }
}
