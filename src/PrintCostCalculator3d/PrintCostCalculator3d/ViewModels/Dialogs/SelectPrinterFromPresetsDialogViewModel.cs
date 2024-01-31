using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Models.Database;
using PrintCostCalculator3d.Resources.Localization;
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
    public class SelectPrinterFromPresetsDialogViewModel : ViewModelBase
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

        IList _SelectedPrinters = new ArrayList();
        public IList SelectedPrinters
        {
            get => _SelectedPrinters;
            set
            {
                if (value == _SelectedPrinters)
                    return;

                _SelectedPrinters = value;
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

        ICollectionView _printerViews;
        public ICollectionView PrinterViews
        {
            get => _printerViews;
            set
            {
                if (value == _printerViews)
                    return;
                _printerViews = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Constructor, LoadSettings
        public SelectPrinterFromPresetsDialogViewModel(
            Action<SelectPrinterFromPresetsDialogViewModel> saveCommand,
            Action<SelectPrinterFromPresetsDialogViewModel> cancelHandler,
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
                await LoadPrintersAction();
                await LoadManufacturersAction();
                LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(SelectPrinterFromPresetsDialogViewModel));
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

        public ICommand LoadPrintersCommand => new RelayCommand(async (p) => await LoadPrintersAction());
        async Task LoadPrintersAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                if (IsLoadingPrinters)
                    return;
                await Task.Run(async () =>
                {
                    await DispatchManager.UpdateUIThreadSaveAsync(() => IsLoadingPrinters = true);
                    List<Printer3d> printers = await DatabasePresetsHandler.Instance.GetPrintersWithChildrenAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Printers = new ObservableCollection<Printer3d>(printers) ?? new();
                        CreateViewInfos();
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
        bool SaveCommand_CanExecute() => SelectedPrinter != null;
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
                PrinterViews = new CollectionViewSource
                {
                    Source = Printers.ToList()
                }.View;
                //PrinterViews.SortDescriptions.Add(new SortDescription(nameof(Printer3d.Manufacturer), ListSortDirection.Ascending));
                //PrinterViews.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Printer3d.Name)));
            });
        }

        void FilterPrinters()
        {
            if (PrinterViews == null) CreateViewInfos();
            PrinterViews?.Refresh();

            ICollectionView view = CollectionViewSource.GetDefaultView(PrinterViews);
            IEqualityComparer<String> comparer = StringComparer.InvariantCultureIgnoreCase;
            view.Filter = o =>
            {
                if (o is not Printer3d p) return false;
                return (p.Manufacturer?.Equals(SelectedManufacturer) ?? false || p.Manufacturer.Name == SelectedManufacturer?.Name);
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
