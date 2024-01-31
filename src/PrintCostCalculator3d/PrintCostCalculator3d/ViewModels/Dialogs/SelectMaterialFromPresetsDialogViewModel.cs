using AndreasReitberger.Print3d.SQLite;
using MahApps.Metro.Controls.Dialogs;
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
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public class SelectMaterialFromPresetsDialogViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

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

        IList _SelectedMaterials = new ArrayList();
        public IList SelectedMaterials
        {
            get => _SelectedMaterials;
            set
            {
                if (value == _SelectedMaterials)
                    return;

                _SelectedMaterials = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Collections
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

        ICollectionView _materialViews;
        public ICollectionView MaterialViews
        {
            get => _materialViews;
            set
            {
                if (value == _materialViews)
                    return;
                _materialViews = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Constructor, LoadSettings
        public SelectMaterialFromPresetsDialogViewModel(
            Action<SelectMaterialFromPresetsDialogViewModel> saveCommand,
            Action<SelectMaterialFromPresetsDialogViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator
            )
        {
            SaveCommand = new RelayCommand(p => saveCommand(this), p => SaveCommand_CanExecute());
            CancelCommand = new RelayCommand(p => cancelHandler(this));

            _dialogCoordinator = dialogCoordinator;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            IsLoading = true;
            LoadSettings();
            IsLoading = false;

            Task.Run(async () => await OnDialogVisibleAsync());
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

        #region Commands & Actions

        #region Database
        public ICommand LoadDatabaseSettingsCommand => new RelayCommand(async (p) => await LoadDatabaseSettingsAction());
        async Task LoadDatabaseSettingsAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                await DatabasePresetsHandler.Instance.SyncWithFirebaseAsync();
                // Keep this order!
                await LoadMaterialsAction();
                await LoadManufacturersAction();
                LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(SelectMaterialFromPresetsDialogViewModel));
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

        public ICommand LoadManufacturersCommand => new RelayCommand(async (p) => await LoadManufacturersAction());
        async Task LoadManufacturersAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                if (IsLoadingManufacturers)
                    return;
                await Task.Run(async () =>
                {
                    await DispatchManager.UpdateUIThreadSaveAsync(() => IsLoadingManufacturers = true);
                    List<Manufacturer> manufacturers = await DatabasePresetsHandler.Instance.GetManufacturersWithChildrenAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Manufacturers = new ObservableCollection<Manufacturer>(manufacturers) ?? new();
                        if (SelectedManufacturer == null)
                        {
                            SelectedManufacturer = Manufacturers?.FirstOrDefault();
                            FilterPrinters();
                        }
                        IsLoadingManufacturers = false;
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

        public ICommand LoadPrintersCommand => new RelayCommand(async (p) => await LoadMaterialsAction());
        async Task LoadMaterialsAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                if (IsLoadingMaterials)
                    return;
                await Task.Run(async () =>
                {
                    await DispatchManager.UpdateUIThreadSaveAsync(() => IsLoadingMaterials = true);
                    List<Material3d> materials = await DatabasePresetsHandler.Instance.GetMaterialsWithChildrenAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Materials = new ObservableCollection<Material3d>(materials) ?? new();
                        CreateViewInfos();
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
        #endregion

        #region Selection
        public ICommand OnSelectedManufacturerChangedCommand => new RelayCommand((p) => OnSelectedManufacturerChangedAction(p));
        void OnSelectedManufacturerChangedAction(object parameter)
        {
            try
            {
                DispatchManager.UpdateUIThreadSave(() => IsBusyCounter++);
                if (parameter is not SelectionChangedEventArgs)
                    return;
                FilterPrinters();
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            DispatchManager.UpdateUIThreadSave(() => IsBusyCounter--);
        }
        #endregion

        public ICommand SaveCommand { get; }
        bool SaveCommand_CanExecute() => SelectedMaterial != null;

        public ICommand CancelCommand { get; }

        #endregion

        #region Methods
        void CreateViewInfos()
        {
            //Application.Current.Dispatcher.Invoke(() =>
            DispatchManager.UpdateUIThreadSave(() =>
            {
                //Canvas c = new();
                //_ = c.Children.Add(new PackIconMaterial { Kind = PackIconMaterialKind.Printer3d });
                MaterialViews = new CollectionViewSource
                {
                    Source = Materials.ToList()
                }.View;
                //PrinterViews.SortDescriptions.Add(new SortDescription(nameof(Printer3d.Manufacturer), ListSortDirection.Ascending));
                //PrinterViews.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Printer3d.Name)));
            });
        }

        void FilterPrinters()
        {
            if (MaterialViews == null) CreateViewInfos();
            MaterialViews?.Refresh();

            ICollectionView view = CollectionViewSource.GetDefaultView(MaterialViews);
            IEqualityComparer<String> comparer = StringComparer.InvariantCultureIgnoreCase;
            view.Filter = o =>
            {
                if (o is not Material3d p) return false;
                return (p.Manufacturer?.Equals(SelectedManufacturer) ?? false || p.Manufacturer?.Name == SelectedManufacturer?.Name);
            };
        }
        #endregion

        #region LifeCycle
        async Task OnDialogVisibleAsync()
        {
            await LoadDatabaseSettingsAction();
        }
        #endregion
    }
}
