using AndreasReitberger.Print3d.SQLite.MaterialAdditions;
using CommunityToolkit.Mvvm.Input;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Database;
using PrintCostCalculator3d.Resources.Localization;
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
    public partial class SettingsGlobalConfigurationViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

        #region Module
        [ObservableProperty]
        public partial int Progress { get; set; } = 0;

        #endregion

        #region Settings

        [ObservableProperty]
        public partial bool SyncOnStartup { get; set; } = true;

        partial void OnSyncOnStartupChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Firebase_SyncOnStartup, value);
            }
        }

        [ObservableProperty]
        public partial bool ClearPresetsBeforeSyncing { get; set; } = false;

        partial void OnClearPresetsBeforeSyncingChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Firebase_ClearPresetsBeforeSyncing, value);
            }
        }

        #endregion

        #region Manufacturer

        [ObservableProperty]
        public partial Manufacturer? SelectedManufacturer { get; set; }

        [ObservableProperty]
        public partial IList SelectedManufacturers { get; set; } = new ArrayList();

        [ObservableProperty]
        public partial ICollectionView? ManufacturerViews { get; set; }

        #endregion

        #region MaterialTypes

        [ObservableProperty]
        public partial Material3dType? SelectedMaterialType { get; set; }

        [ObservableProperty]
        public partial IList SelectedMaterialTypes { get; set; } = new ArrayList();

        [ObservableProperty]
        public partial ICollectionView? MaterialTypesViews { get; set; }
        #endregion

        #region Materials

        [ObservableProperty]
        public partial Material3d? SelectedMaterial { get; set; }

        [ObservableProperty]
        public partial IList SelectedMaterials { get; set; } = new ArrayList();

        [ObservableProperty]
        public partial ICollectionView? MaterialViews { get; set; }
        #endregion

        #region Printers

        [ObservableProperty]
        public partial Printer3d? SelectedPrinter { get; set; }

        [ObservableProperty]
        public partial IList SelectedPrinters { get; set; } = new ArrayList();

        [ObservableProperty]
        public partial ICollectionView? PrinterViews { get; set; }
        #endregion

        #endregion

        #region Constructor, LoadSettings
        public SettingsGlobalConfigurationViewModel(IDialogCoordinator instance)
        {
            _dialogCoordinator = instance;
#if OpenSource
            IsLicenseValid = true;
#else
            IsLicenseValid = LicenseManager.LicensesIsValid;
            //LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
#endif
        }
        #endregion

        #region ICommands & Actions

        #region Database
        //public ICommand LoadDatabaseSettingsCommand => new RelayCommand(async (p) => await LoadDatabaseSettings());
        [RelayCommand]
        async Task LoadDatabaseSettings()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                List<Task> tasks =
                [
                    LoadManufacturers(),
                    LoadMaterialTypes(),
                    LoadMaterialsView(),
                    LoadPrintersView(),
                ];
                await Task.WhenAll(tasks);
                await Task.Run(async () =>
                {
                    Dictionary<ApplicationSettingsKey, object> settings = await DatabaseHandler.Instance.GetSettingsDictionaryAsync(
                    [
                        ApplicationSettingsKey.Firebase_SyncOnStartup,
                        ApplicationSettingsKey.Firebase_ClearPresetsBeforeSyncing,
                    ]);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            SyncOnStartup = DatabaseHandler.GetSettingsObject(settings, ApplicationSettingsKey.Firebase_SyncOnStartup, true);
                            ClearPresetsBeforeSyncing = DatabaseHandler.GetSettingsObject(settings, ApplicationSettingsKey.Firebase_ClearPresetsBeforeSyncing, false);

                            IsLoading = false;
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(SettingsGlobalConfigurationViewModel));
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

        //public ICommand LoadManufacturersCommand => new RelayCommand(async (p) => await LoadManufacturers());
        [RelayCommand]
        async Task LoadManufacturers()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                if (IsLoadingManufacturers)
                    return;
                IsLoadingManufacturers = true;
                await Task.Run(async () =>
                {
                    List<Manufacturer> manufacturers =
                        await DatabasePresetsHandler.Instance.GetManufacturersWithChildrenAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Manufacturers = new ObservableCollection<Manufacturer>(manufacturers) ?? [];
                        CreateManufacturerViewInfos();
                    });
                    IsLoadingManufacturers = false;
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

        //public ICommand LoadMaterialTypesCommand => new RelayCommand(async (p) => await LoadMaterialTypes());
        [RelayCommand]
        async Task LoadMaterialTypes()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                if (IsLoadingMaterialTypes)
                    return;
                IsLoadingMaterialTypes = true;
                await Task.Run(async () =>
                {
                    List<Material3dType> materialTypes =
                        await DatabasePresetsHandler.Instance.GetMaterialTypesWithChildrenAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        MaterialTypes = new ObservableCollection<Material3dType>(materialTypes) ?? [];
                        CreateMaterialTypesViewInfos();
                    });
                    IsLoadingMaterialTypes = false;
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

        //new public ICommand LoadMaterialsCommand => new RelayCommand(async (p) => await LoadMaterialsView());
        [RelayCommand]
        async Task LoadMaterialsView()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                if (IsLoadingMaterials)
                    return;
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsLoadingMaterials = true);
                await Task.Run(async () =>
                {
                    List<Material3d> materials =
                        await DatabasePresetsHandler.Instance.GetMaterialsWithChildrenAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Materials = new ObservableCollection<Material3d>(materials) ?? [];
                        CreateMaterialsViewInfos();
                        IsLoadingMaterials = false;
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

        //new public ICommand LoadPrintersCommand => new RelayCommand(async (p) => await LoadPrintersView());
        [RelayCommand]
        async Task LoadPrintersView()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                if (IsLoadingPrinters)
                    return;
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsLoadingPrinters = true);
                await Task.Run(async () =>
                {
                    List<Printer3d> printers =
                        await DatabasePresetsHandler.Instance.GetPrintersWithChildrenAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Printers = new ObservableCollection<Printer3d>(printers) ?? [];
                        CreatePrintersViewInfos();
                        IsLoadingPrinters = false;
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

        #region Firebase
        //public ICommand SyncWithFirebaseCommand => new RelayCommand(async (p) => await SyncWithFirebaseAction(), p => SyncWithFirebaseCommand_CanExecute());
        //bool SyncWithFirebaseCommand_CanExecute() => !IsBusy && !IsSyncing;
        [RelayCommand]
        async Task SyncWithFirebase()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                if (IsSyncing)
                    return;
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsSyncing = true);
                await Task.Run(async () =>
                {
                    await DatabasePresetsHandler.Instance.SyncWithFirebaseAsync();
                    if (ClearPresetsBeforeSyncing)
                    {
                        List<SQLite.TableMapping> mappings = DatabasePresetsHandler.Instance.GetTableMappings();
                        await DatabasePresetsHandler.Instance.TryClearAllTableAsync();
                    }
                    await LoadDatabaseSettings();
                    await DispatchManager.UpdateUIThreadSaveAsync(() => IsSyncing = false);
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
                await LoadDatabaseSettings();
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
