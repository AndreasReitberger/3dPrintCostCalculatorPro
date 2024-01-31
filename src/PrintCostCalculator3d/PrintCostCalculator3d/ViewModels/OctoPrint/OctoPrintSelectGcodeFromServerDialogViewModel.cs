using AndreasReitberger;
using AndreasReitberger.API.OctoPrint;
using AndreasReitberger.API.OctoPrint.Models;
using AndreasReitberger.Models;
using MahApps.Metro.Controls.Dialogs;
using MahApps.Metro.IconPacks;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Applications;
using PrintCostCalculator3d.Models.Database;
using PrintCostCalculator3d.Models.Dispatch;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels
{
    class OctoPrintSelectGcodeFromServerDialogViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

        #region Severs
        ObservableCollection<OctoPrintClient> _servers = new();
        public ObservableCollection<OctoPrintClient> Servers
        {
            get => _servers;
            set
            {
                if (_servers == value) return;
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

        ObservableCollection<OctoPrintPrinter> _printers = new();
        public ObservableCollection<OctoPrintPrinter> Printers
        {
            get => _printers;
            set
            {
                if (_printers == value) return;
                _printers = value;
                OnPropertyChanged();
            }
        }

        OctoPrintPrinter _selectedPrinter;
        public OctoPrintPrinter SelectedPrinter
        {
            get => _selectedPrinter;
            set
            {
                if (_selectedPrinter == value) return;
                _selectedPrinter = value;
                OnPropertyChanged();
            }
        }

        bool _isConnecting = false;
        public bool IsConnecting
        {
            get => _isConnecting;
            set
            {
                if (_isConnecting == value)
                    return;

                _isConnecting = value;
                OnPropertyChanged();
            }
        }

        bool _isLoadingFiles = false;
        public bool IsLoadingFiles
        {
            get => _isLoadingFiles;
            set
            {
                if (_isLoadingFiles == value)
                    return;

                _isLoadingFiles = value;
                OnPropertyChanged();
            }
        }

        bool _isOnline = false;
        public bool IsOnline
        {
            get => _isOnline;
            set
            {
                if (_isOnline == value)
                    return;

                _isOnline = value;
                OnPropertyChanged();
            }
        }

        #endregion

        #region Models 
        ObservableCollection<OctoPrintModel> _models = new();
        public ObservableCollection<OctoPrintModel> Models
        {
            get => _models;
            set
            {
                if (_models == value) return;
                _models = value;
                OnPropertyChanged();
            }
        }

        OctoPrintModelViewInfo _modelView;
        public OctoPrintModelViewInfo ModelView
        {
            get => _modelView;
            set
            {
                if (_modelView != value)
                {
                    _modelView = value;

                    OnPropertyChanged();
                }
            }
        }

        public ICollectionView ModelViews
        {
            get => _ModelViews;
            set
            {
                if (_ModelViews != value)
                {
                    _ModelViews = value;
                    OnPropertyChanged();
                }
            }
        }
        ICollectionView _ModelViews;

        OctoPrintModelViewInfo _selectedModelView;
        public OctoPrintModelViewInfo SelectedModelView
        {
            get => _selectedModelView;
            set
            {
                if (_selectedModelView != value)
                {
                    _selectedModelView = value;
                    OnPropertyChanged();
                }
            }
        }

        IList _selectedModelsView = new ArrayList();
        public IList SelectedModelsView
        {
            get => _selectedModelsView;
            set
            {
                if (Equals(value, _selectedModelsView))
                    return;

                _selectedModelsView = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Path
        OctoPrintFileLocation _location;
        public OctoPrintFileLocation Location
        {
            get => _location;
            set
            {
                if (_location == value) return;
                _location = value;
                OnPropertyChanged();
            }
        }

        ObservableCollection<OctoPrintFileLocation> _locations = new();
        public ObservableCollection<OctoPrintFileLocation> Locations
        {
            get => _locations;
            set
            {
                if (_locations == value) return;
                _locations = value;
                OnPropertyChanged();
            }
        }

        string _target = "";
        public string Target
        {
            get => _target;
            set
            {
                if (_target == value)
                    return;
                _target = value;
                OnPropertyChanged();
            }
        }

        bool _currentPathIsEmpty = false;
        public bool CurrentPathIsEmpty
        {
            get => _currentPathIsEmpty;
            set
            {
                if (value == _currentPathIsEmpty) return;
                _currentPathIsEmpty = value;
                OnPropertyChanged();
            }
        }

        string _currentPath = string.Empty;
        public string CurrentPath
        {
            get => _currentPath;
            set
            {
                if (value == _currentPath) return;
                _currentPath = value;
                OnPropertyChanged();
            }
        }

        Stack<string> _subfolders = new();
        public Stack<string> SubFolders
        {
            get => _subfolders;
            set
            {
                if (_subfolders == value) return;
                _subfolders = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #endregion

        #region Constructor, LoadSettings
        public OctoPrintSelectGcodeFromServerDialogViewModel(
            Action<OctoPrintSelectGcodeFromServerDialogViewModel> saveCommand,
            Action<OctoPrintSelectGcodeFromServerDialogViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator
            )
        {
            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));
            _dialogCoordinator = dialogCoordinator;

            try
            {
                IsLicenseValid = LicenseManager.LicensesIsValid;
                LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

                Task.Run(async () => await OnViewVisibleAsync());
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        void Models_CollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            CreateModelViewInfos();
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
        void CreateModelViewInfos()
        {

            Canvas file = new();
            file.Children.Add(new PackIconMaterial { Kind = PackIconMaterialKind.File });

            Canvas folder = new();
            folder.Children.Add(new PackIconMaterial { Kind = PackIconMaterialKind.Folder });

            ModelViews = new CollectionViewSource
            {
                Source = (Models.Select(m => new OctoPrintModelViewInfo()
                {
                    Name = m.Name,
                    Model = m,
                    Type = m.Type,
                    Icon = m.Type == "folder" ? folder : file,
                    GroupName = m.Location,
                })).ToList()
            }.View;
            ModelViews.SortDescriptions.Add(new SortDescription(nameof(OctoPrintModelViewInfo.Type), ListSortDirection.Ascending));
            ModelViews.GroupDescriptions.Add(new PropertyGroupDescription(nameof(OctoPrintModelViewInfo.GroupName)));
            FilterModelView();
        }

        void FilterModelView()
        {
            ModelViews.Refresh();

            ICollectionView view = CollectionViewSource.GetDefaultView(ModelViews);
            IEqualityComparer<String> comparer = StringComparer.InvariantCultureIgnoreCase;
            view.Filter = o =>
            {
                OctoPrintModelViewInfo modelInfo = o as OctoPrintModelViewInfo;
                List<string> elements = modelInfo.Model.Path.Split(new string[] { "/" }, StringSplitOptions.RemoveEmptyEntries).ToList(); //modelInfo.Model.Path.Split('/').ToList();

                if (elements.Count == 0)
                {
                    return modelInfo.Model.Location == Location.Location;
                }
                else
                {
                    string[] fileTypes = GlobalStaticConfiguration.Gcode_ValidFileTypes;
                    if (fileTypes.Any(filetype => elements[elements.Count - 1].EndsWith(filetype)))//elements[elements.Count - 1].EndsWith(".gcode"))
                    {
                        //Remove filename
                        elements.RemoveAt(elements.Count - 1);
                    }
                    //Remove folder name
                    if (elements.Count > 0 && modelInfo.Model.Type == "folder")
                        elements.RemoveAt(elements.Count - 1);
                    StringBuilder sb = new();
                    for (int i = 0; i < elements.Count; i++)
                    {
                        sb.Append(elements[i]);
                        if (i < elements.Count - 1)
                            sb.Append("/");
                    }
                    return modelInfo.Model.Location == Location.Location && CurrentPath == sb.ToString();
                }
            };
            CurrentPathIsEmpty = _ModelViews.Cast<OctoPrintModelViewInfo>().Count() == 0;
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
                    Dictionary<ApplicationSettingsKey, object> settings = await DatabaseHandler.Instance.GetSettingsDictionaryAsync(new()
                    {
                        ApplicationSettingsKey.OctoPrint_Servers,

                    });

                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            Servers = DatabaseHandler.Instance.GetSettingsObject<ObservableCollection<OctoPrintClient>>(settings, ApplicationSettingsKey.OctoPrint_Servers, new());
                            SelectedServer = Servers?.FirstOrDefault();

                            Locations = new ObservableCollection<OctoPrintFileLocation>(OctoPrintFileLocation.GetList());
                            Location = Locations?.FirstOrDefault();

                            IsLoading = false;
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(OctoPrintSelectGcodeFromServerDialogViewModel));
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

        #region GoToSettings
        public ICommand OpenSettingsCommand => new RelayCommand(p => OpenSettingsAction());

        void OpenSettingsAction()
        {
            EventSystem.RedirectToSettings(SettingsViewName.OctoPrint);
            // Close dialog
            CancelCommand.Execute(null);
        }
        #endregion

        public ICommand RefreshCommand => new RelayCommand(async (p) => await RefreshAction());
        async Task RefreshAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsConnecting = true);
                if (SelectedServer == null) return;
                if (SelectedServer.IsReady)
                {
                    await SelectedServer.CheckOnlineAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() => IsOnline = SelectedServer.IsOnline);
                    if (SelectedServer.IsOnline)
                    {
                        ObservableCollection<OctoPrintPrinter> printers = await SelectedServer.GetAllPrinterProfilesAsync();
                        await DispatchManager.UpdateUIThreadSaveAsync(async () =>
                        {
                            Printers = printers;
                            if (Printers.Count > 0)
                            {
                                SelectedPrinter = Printers[0];
                                await RefreshModelListAction();
                            }
                        });
                    }
                    else
                    {
                        _ = await _dialogCoordinator.ShowMessageAsync(this,
                            Strings.DialogOctoPrintServerOfflineHeadline,
                            Strings.DialogOctoPrintServerOfflineContent
                            );
                    }
                }
                else
                {
                    _ = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogOctoPrintServerNotConfiguredHeadline,
                        Strings.DialogOctoPrintServerNotConfiguredContent
                        );
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsConnecting = false);
        }

        public ICommand RefreshModelListCommand => new RelayCommand(async (p) => await RefreshModelListAction());
        async Task RefreshModelListAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsLoadingFiles = true);
                if (SelectedServer == null) return;
                if (SelectedServer.IsReady)
                {
                    await SelectedServer.CheckOnlineAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() => IsOnline = SelectedServer.IsOnline);
                    if (SelectedServer.IsOnline)
                    {
                        var models = await SelectedServer.GetAllFilesAsync(Location.Location);
                        await DispatchManager.UpdateUIThreadSaveAsync(() =>
                        {
                            Models = models;
                            CreateModelViewInfos();
                        });
                    }
                    else
                    {
                        _ = await _dialogCoordinator.ShowMessageAsync(this,
                            Strings.DialogOctoPrintServerOfflineHeadline,
                            Strings.DialogOctoPrintServerOfflineContent
                            );
                    }
                }
                else
                {
                    _ = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogOctoPrintServerNotConfiguredHeadline,
                        Strings.DialogOctoPrintServerNotConfiguredContent
                        );
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsLoadingFiles = false);
        }

        public ICommand SelectedLocationChangedCommand => new RelayCommand(async (p) => await SelectedLocationChangedAction());
        async Task SelectedLocationChangedAction()
        {
            try
            {
                if (SelectedServer == null) return;
                if (SelectedServer.IsReady)
                {
                    await SelectedServer.CheckOnlineAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() => IsOnline = SelectedServer.IsOnline);
                    if (SelectedServer.IsOnline)
                    {
                        // fetch files and folders from the server
                        ObservableCollection<OctoPrintModel> models = await SelectedServer.GetAllFilesAsync(Location.Location);
                        await DispatchManager.UpdateUIThreadSaveAsync(() =>
                        {
                            Models = models;
                            CreateModelViewInfos();
                        });
                    }
                    else
                    {
                        _ = await _dialogCoordinator.ShowMessageAsync(this,
                            Strings.DialogOctoPrintServerOfflineHeadline,
                            Strings.DialogOctoPrintServerOfflineContent
                            );
                    }
                }
                else
                {
                    _ = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogOctoPrintServerNotConfiguredHeadline,
                        Strings.DialogOctoPrintServerNotConfiguredContent
                        );
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand SelectedServerChangedCommand => new RelayCommand(async (p) => await SelectedServerChangedAction());
        async Task SelectedServerChangedAction()
        {
            try
            {
                await RefreshAction();
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand EnterOctoPrintFolderCommand => new RelayCommand((p) => EnterOctoPrintFolderAction(p));
        void EnterOctoPrintFolderAction(object item)
        {
            try
            {
                if (item is OctoPrintModelViewInfo info)
                {
                    switch (info.Type)
                    {
                        case "folder":
                            SubFolders.Push(info.Name);
                            CurrentPath = OctoPrintClient.ConvertStackToPath(SubFolders, "/");
                            CreateModelViewInfos();
                            break;
                        case "gcode":
                        default:
                            return;
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand EnterOctoPrintFolderFromTemplateCommand => new RelayCommand((p) => EnterOctoPrintFolderFromTemplateAction(p));
        void EnterOctoPrintFolderFromTemplateAction(object obj)
        {
            EnterOctoPrintFolderAction(obj);
        }

        public ICommand DeleteModelFromTemplateCommand => new RelayCommand(async (p) => await DeleteModelFromTemplateAction(p));
        async Task DeleteModelFromTemplateAction(object obj)
        {
            _ = await _dialogCoordinator.ShowMessageAsync(this,
                Strings.DialogActionNotAllowedHereHeadline,
                Strings.DialogActionNotAllowedHereContent);
        }

        public ICommand PrintModelFromTemplateCommand => new RelayCommand(async (p) => await PrintModelFromTemplateAction(p));
        async Task PrintModelFromTemplateAction(object obj)
        {
            _ = await _dialogCoordinator.ShowMessageAsync(this,
                Strings.DialogActionNotAllowedHereHeadline,
                Strings.DialogActionNotAllowedHereContent);
        }

        public ICommand DownloadGcodeFileFromTemplateCommand => new RelayCommand(async (p) => await DownloadGcodeFileFromTemplateAction(p));
        async Task DownloadGcodeFileFromTemplateAction(object obj)
        {
            _ = await _dialogCoordinator.ShowMessageAsync(this,
                Strings.DialogActionNotAllowedHereHeadline,
                Strings.DialogActionNotAllowedHereContent);
        }

        public ICommand GoBackFolderCommand => new RelayCommand((p) => GoBackFolderAction());
        void GoBackFolderAction()
        {
            if (string.IsNullOrEmpty(CurrentPath))
            {
                return;
            }
            try
            {
                string p = SubFolders.Pop();
                CurrentPath = OctoPrintClient.ConvertStackToPath(SubFolders, "/");
                CreateModelViewInfos();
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
                await DispatchManager.UpdateUIThreadSaveAsync(() =>
                {
                    OnPropertyChanged(nameof(IsLicenseValid));
                });
                await RefreshAction();
            });
        }
        public void OnViewHide()
        {

        }
        #endregion
    }
}
