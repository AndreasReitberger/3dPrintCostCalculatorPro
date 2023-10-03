using AndreasReitberger.Print3d.SQLite;
using AndreasReitberger.Print3d.SQLite.MaterialAdditions;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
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
using System.Threading.Tasks;
using System.Windows.Data;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels
{
    class SettingsGlobalConfigurationViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

        #region Module
        int _progress = 0;
        public int Progress
        {
            get => _progress;
            set
            {
                if (value == _progress)
                    return;
                _progress = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Settings

        bool _syncOnStartup = true;
        public bool SyncOnStartup
        {
            get => _syncOnStartup;
            set
            {
                if (value == _syncOnStartup)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Firebase_SyncOnStartup, value);
                }
                _syncOnStartup = value;
                OnPropertyChanged();
            }
        }

        bool _clearPresetsBeforeSyncing = false;
        public bool ClearPresetsBeforeSyncing
        {
            get => _clearPresetsBeforeSyncing;
            set
            {
                if (value == _clearPresetsBeforeSyncing)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Firebase_ClearPresetsBeforeSyncing, value);
                }
                _clearPresetsBeforeSyncing = value;
                OnPropertyChanged();
            }
        }

        #endregion

        #region Manufacturer
        ObservableCollection<Manufacturer> _manufacturers = new();
        public ObservableCollection<Manufacturer> Manufacturers
        {
            get => _manufacturers;
            set
            {
                if (value == _manufacturers)
                    return;
                _manufacturers = value;
                OnPropertyChanged();
            }
        }

        Manufacturer _selectedManufacturer;
        public Manufacturer SelectedManufacturer
        {
            get => _selectedManufacturer;
            set
            {
                if (value == _selectedManufacturer)
                    return;

                _selectedManufacturer = value;
                OnPropertyChanged();
            }
        }

        IList _selectedManufacturers = new ArrayList();
        public IList SelectedManufacturers
        {
            get => _selectedManufacturers;
            set
            {
                if (value == _selectedManufacturers)
                    return;
                _selectedManufacturers = value;
                OnPropertyChanged();
            }
        }

        public ICollectionView ManufacturerViews
        {
            get => _ManufacturerViews;
            set
            {
                if (_ManufacturerViews != value)
                {
                    _ManufacturerViews = value;
                    OnPropertyChanged();
                }
            }
        }
        ICollectionView _ManufacturerViews;

        #endregion

        #region MaterialTypes
        ObservableCollection<Material3dType> _materialTypes = new();
        public ObservableCollection<Material3dType> MaterialTypes
        {
            get => _materialTypes;
            set
            {
                if (value == _materialTypes)
                    return;
                _materialTypes = value;
                OnPropertyChanged();
            }
        }

        Material3dType _selectedMaterialType;
        public Material3dType SelectedMaterialType
        {
            get => _selectedMaterialType;
            set
            {
                if (value == _selectedMaterialType)
                    return;

                _selectedMaterialType = value;
                OnPropertyChanged();
            }
        }

        IList _selectedMaterialTypes = new ArrayList();
        public IList SelectedMaterialTypes
        {
            get => _selectedMaterialTypes;
            set
            {
                if (value == _selectedMaterialTypes)
                    return;

                _selectedMaterialTypes = value;
                OnPropertyChanged();
            }
        }

        public ICollectionView MaterialTypesViews
        {
            get => _materialTypesViews;
            set
            {
                if (_materialTypesViews != value)
                {
                    _materialTypesViews = value;
                    OnPropertyChanged();
                }
            }
        }
        ICollectionView _materialTypesViews;
        #endregion

        #region Materials
        ObservableCollection<Material3d> _materials = new();
        public ObservableCollection<Material3d> Materials
        {
            get => _materials;
            set
            {
                if (value == _materials)
                    return;
                _materials = value;
                OnPropertyChanged();
            }
        }

        Material3d _selectedMaterial;
        public Material3d SelectedMaterial
        {
            get => _selectedMaterial;
            set
            {
                if (value == _selectedMaterial)
                    return;

                _selectedMaterial = value;
                OnPropertyChanged();
            }
        }

        IList _selectedMaterials = new ArrayList();
        public IList SelectedMaterials
        {
            get => _selectedMaterials;
            set
            {
                if (value == _selectedMaterials)
                    return;

                _selectedMaterials = value;
                OnPropertyChanged();
            }
        }

        public ICollectionView MaterialViews
        {
            get => _materialViews;
            set
            {
                if (_materialViews != value)
                {
                    _materialViews = value;
                    OnPropertyChanged();
                }
            }
        }
        ICollectionView _materialViews;
        #endregion

        #region Printers
        ObservableCollection<Printer3d> _printers = new();
        public ObservableCollection<Printer3d> Printers
        {
            get => _printers;
            set
            {
                if (value == _printers)
                    return;
                _printers = value;
                OnPropertyChanged();
            }
        }

        Printer3d _selectedPrinter;
        public Printer3d SelectedPrinter
        {
            get => _selectedPrinter;
            set
            {
                if (value == _selectedPrinter)
                    return;

                _selectedPrinter = value;
                OnPropertyChanged();
            }
        }

        IList _selectedPrinters = new ArrayList();
        public IList SelectedPrinters
        {
            get => _selectedPrinters;
            set
            {
                if (value == _selectedPrinters)
                    return;

                _selectedPrinters = value;
                OnPropertyChanged();
            }
        }

        public ICollectionView PrinterViews
        {
            get => _printerViews;
            set
            {
                if (_printerViews != value)
                {
                    _printerViews = value;
                    OnPropertyChanged();
                }
            }
        }
        ICollectionView _printerViews;
        #endregion

        #endregion   

        #region Constructor, LoadSettings
        public SettingsGlobalConfigurationViewModel(IDialogCoordinator instance)
        {
            _dialogCoordinator = instance;
        }
        #endregion

        #region ICommands & Actions

        #region Database
        public ICommand LoadDatabaseSettingsCommand => new RelayCommand(async (p) => await LoadDatabaseSettingsAction());
        async Task LoadDatabaseSettingsAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++ );
                List<Task> tasks = new()
                {
                    LoadManufacturersAction(),
                    LoadMaterialTypesAction(),
                    LoadMaterialsAction(),
                    LoadPrintersAction(),
                };
                await Task.WhenAll(tasks);
                await Task.Run(async () =>
                {
                    Dictionary<ApplicationSettingsKey, object> settings = await DatabaseHandler.Instance.GetSettingsDictionaryAsync(new()
                    {
                        ApplicationSettingsKey.Firebase_SyncOnStartup,
                        ApplicationSettingsKey.Firebase_ClearPresetsBeforeSyncing,
                    });
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            SyncOnStartup = DatabaseHandler.Instance.GetSettingsObject(settings, ApplicationSettingsKey.Firebase_SyncOnStartup, true);
                            ClearPresetsBeforeSyncing = DatabaseHandler.Instance.GetSettingsObject(settings, ApplicationSettingsKey.Firebase_ClearPresetsBeforeSyncing, false);

                            IsLoading = false;
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(SettingsGlobalConfigurationViewModel));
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
            IsBusy = OverallBusyIndicator.IsOverallBusy(new()
            {
                IsSyncing,
                IsLoadingManufacturers,
                IsLoadingMaterialTypes,
                IsLoadingMaterials,
                IsLoadingPrinters
            });
        }

        public ICommand LoadManufacturersCommand => new RelayCommand(async (p) => await LoadManufacturersAction());
        async Task LoadManufacturersAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++ );
                if (IsLoadingManufacturers)
                    return;
                IsLoadingManufacturers = true;
                await Task.Run(async () =>
                {
                    List<Manufacturer> manufacturers =
                        await DatabasePresetsHandler.Instance.GetManufacturersWithChildrenAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Manufacturers = new ObservableCollection<Manufacturer>(manufacturers) ?? new();
                        CreateManufacturerViewInfos();
                    });
                    IsLoadingManufacturers = false;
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
            IsBusy = OverallBusyIndicator.IsOverallBusy(new()
            {
                IsSyncing,
                IsLoadingManufacturers,
                IsLoadingMaterialTypes,
                IsLoadingMaterials,
                IsLoadingPrinters
            });
        }

        public ICommand LoadMaterialTypesCommand => new RelayCommand(async (p) => await LoadMaterialTypesAction());
        async Task LoadMaterialTypesAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++ );
                if (IsLoadingMaterialTypes)
                    return;
                IsLoadingMaterialTypes = true;
                await Task.Run(async () =>
                {
                    List<Material3dType> materialTypes =
                        await DatabasePresetsHandler.Instance.GetMaterialTypesWithChildrenAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        MaterialTypes = new ObservableCollection<Material3dType>(materialTypes) ?? new();
                        CreateMaterialTypesViewInfos();
                    });
                    IsLoadingMaterialTypes = false;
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
            IsBusy = OverallBusyIndicator.IsOverallBusy(new()
            {
                IsSyncing,
                IsLoadingManufacturers,
                IsLoadingMaterialTypes,
                IsLoadingMaterials,
                IsLoadingPrinters
            });
        }

        public ICommand LoadMaterialsCommand => new RelayCommand(async (p) => await LoadMaterialsAction());
        async Task LoadMaterialsAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++ );
                if (IsLoadingMaterials)
                    return;
                IsLoadingMaterials = true;
                await Task.Run(async () =>
                {
                    List<Material3d> materials =
                        await DatabasePresetsHandler.Instance.GetMaterialsWithChildrenAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Materials = new ObservableCollection<Material3d>(materials) ?? new();
                        CreateMaterialsViewInfos();
                    });
                    IsLoadingMaterials = false;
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
            IsBusy = OverallBusyIndicator.IsOverallBusy(new()
            {
                IsSyncing,
                IsLoadingManufacturers,
                IsLoadingMaterialTypes,
                IsLoadingMaterials,
                IsLoadingPrinters
            });
        }

        public ICommand LoadPrintersCommand => new RelayCommand(async (p) => await LoadPrintersAction());
        async Task LoadPrintersAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++ );
                if (IsLoadingPrinters)
                    return;
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsLoadingPrinters = true );
                await Task.Run(async () =>
                {
                    List<Printer3d> printers =
                        await DatabasePresetsHandler.Instance.GetPrintersWithChildrenAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Printers = new ObservableCollection<Printer3d>(printers) ?? new();
                        CreatePrintersViewInfos();
                    });
                    await DispatchManager.UpdateUIThreadSaveAsync(() => IsLoadingPrinters = false );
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
            IsBusy = OverallBusyIndicator.IsOverallBusy(new()
            {
                IsSyncing,
                IsLoadingManufacturers,
                IsLoadingMaterialTypes,
                IsLoadingMaterials,
                IsLoadingPrinters
            });
        }

        #endregion

        #region Firebase
        public ICommand SyncWithFirebaseCommand => new RelayCommand(async (p) => await SyncWithFirebaseAction(), p => SyncWithFirebaseCommand_CanExecute());
        bool SyncWithFirebaseCommand_CanExecute() => !IsBusy && !IsSyncing;       
        async Task SyncWithFirebaseAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++ );
                if (IsSyncing)
                    return;
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsSyncing = true);
                await Task.Run(async () =>
                {
                    await DatabasePresetsHandler.Instance.SyncWithFirebaseAsync();
                    if (ClearPresetsBeforeSyncing)
                    {
                        var mappings = DatabasePresetsHandler.Instance.GetTableMappings();
                        await DatabasePresetsHandler.Instance.TryClearAllTableAsync();
                    }
                    await LoadDatabaseSettingsAction();
                    await DispatchManager.UpdateUIThreadSaveAsync(() => IsSyncing = false);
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
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter--);
        }
        #endregion

        #endregion

        #region Methods

        #region CollectionViews
        void CreateManufacturerViewInfos()
        {
            DispatchManager.UpdateUIThreadSave(() =>
            {
                //Canvas c = new();
                //_ = c.Children.Add(new PackIconMaterial { Kind = PackIconMaterialKind.Factory });
                ManufacturerViews = new CollectionViewSource
                {
                    Source = Manufacturers.ToList()
                }.View;
                ManufacturerViews.SortDescriptions.Add(new SortDescription(nameof(Manufacturer.Name), ListSortDirection.Ascending));
                ManufacturerViews.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Manufacturer.IsActive)));
            });
        }
        void CreateMaterialTypesViewInfos()
        {
            DispatchManager.UpdateUIThreadSave(() =>
            {
                //Canvas c = new();
                //_ = c.Children.Add(new PackIconMaterial { Kind = PackIconMaterialKind.Store });
                MaterialTypesViews = new CollectionViewSource
                {
                    Source = MaterialTypes.ToList()
                }.View;
                MaterialTypesViews.SortDescriptions.Add(new SortDescription(nameof(Material3dType.Material), ListSortDirection.Ascending));
                MaterialTypesViews.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Material3dType.Family)));
            });
        }
        void CreateMaterialsViewInfos()
        {
            DispatchManager.UpdateUIThreadSave(() =>
            {
                //Canvas c = new();
                //_ = c.Children.Add(new PackIconMaterial { Kind = PackIconMaterialKind.Store });
                MaterialViews = new CollectionViewSource
                {
                    Source = Materials.ToList()
                }.View;
                MaterialViews.SortDescriptions.Add(new SortDescription(nameof(Material3d.Name), ListSortDirection.Ascending));
                MaterialViews.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Material3d.MaterialFamily)));
            });
        }
        void CreatePrintersViewInfos()
        {
            DispatchManager.UpdateUIThreadSave(() =>
            {
                //Canvas c = new();
                //_ = c.Children.Add(new PackIconMaterial { Kind = PackIconMaterialKind.Store });
                PrinterViews = new CollectionViewSource
                {
                    Source = Printers.ToList()
                }.View;
                PrinterViews.SortDescriptions.Add(new SortDescription(nameof(Printer3d.Name), ListSortDirection.Ascending));
                PrinterViews.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Printer3d.MaterialType)));
            });
        }
        #endregion

        #region ProgressUpdate
        void OnProgressUpdateAction(int progress)
        {
            Progress = progress;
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
            });
        }

        public void OnViewHide()
        {

        }
        #endregion

        #endregion
    }

}
