using CommunityToolkit.Mvvm.Input;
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

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public partial class SelectPrinterFromPresetsDialogViewModel : ViewModelBase
    {
        #region Properties

        [ObservableProperty]
        public partial Manufacturer? SelectedManufacturer { get; set; }

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
        public partial Printer3d? SelectedPrinter { get; set; }

        [ObservableProperty]
        public partial IList SelectedPrinters { get; set; } = new ArrayList();

        #endregion

        #region Collections

        [ObservableProperty]
        public partial ICollectionView? PrinterViews { get; set; }

        #endregion

        #region Constructor, LoadSettings
        public SelectPrinterFromPresetsDialogViewModel(
            Action<SelectPrinterFromPresetsDialogViewModel> saveCommand,
            Action<SelectPrinterFromPresetsDialogViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator
            ) : base(dialogCoordinator)
        {
            SaveCommand = new RelayCommand(() => saveCommand(this), SaveCommand_CanExecute);
            CancelCommand = new RelayCommand(() => cancelHandler(this));

            DialogCoordinator = dialogCoordinator;
#if OpenSource
            IsLicenseValid = true;
#else
            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
#endif
            Task.Run(OnDialogVisibleAsync);
        }

        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object? sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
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
                await DatabasePresetsHandler.Instance.SyncWithFirebaseAsync();
                // Keep this order!
                await LoadPrintersView();
                await LoadManufacturersView();
                LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(SelectPrinterFromPresetsDialogViewModel));
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
                _ = await DialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogExceptionHeadline,
                    string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                    );
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter--);
        }

        //public ICommand LoadManufacturersCommand => new RelayCommand(async (p) => await LoadManufacturersView());
        [RelayCommand]
        async Task LoadManufacturersView()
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
                        Manufacturers = new ObservableCollection<Manufacturer>(manufacturers) ?? [];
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
                _ = await DialogCoordinator.ShowMessageAsync(this,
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
                await Task.Run(async () =>
                {
                    await DispatchManager.UpdateUIThreadSaveAsync(() => IsLoadingPrinters = true);
                    List<Printer3d> printers = await DatabasePresetsHandler.Instance.GetPrintersWithChildrenAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Printers = new ObservableCollection<Printer3d>(printers) ?? [];
                        CreateViewInfos();
                        IsLoadingPrinters = false;
                    });
                });
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
                _ = await DialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogExceptionHeadline,
                    string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                    );
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter--);
        }
        #endregion

        #region Selection
        //public ICommand OnSelectedManufacturerChangedCommand => new RelayCommand((p) => OnSelectedManufacturerChangedAction(p));
        [RelayCommand]
        void OnSelectedManufacturerChanged(object parameter)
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

        public RelayCommand SaveCommand { get; }
        bool SaveCommand_CanExecute() => SelectedPrinter is not null;

        public RelayCommand CancelCommand { get; }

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
            IEqualityComparer<string> comparer = StringComparer.InvariantCultureIgnoreCase;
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
            await LoadDatabaseSettings();
        }
        #endregion
    }
}
