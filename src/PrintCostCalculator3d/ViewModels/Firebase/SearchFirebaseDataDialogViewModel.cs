using CommunityToolkit.Mvvm.Input;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Models.Firebase;
using PrintCostCalculator3d.Models.Presets;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.ViewModels.Dialogs;
using PrintCostCalculator3d.Views.Dialogs;
using System.Collections;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Firebase
{
    public partial class SearchFirebaseDataDialogViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        FirebaseHandler Firebase;
        #endregion

        #region Properties
        [ObservableProperty]
        public partial bool IsEdit { get; set; }

        [ObservableProperty]
        public partial string Name { get; set; } = string.Empty;

        [ObservableProperty]
        public partial Guid Id { get; set; } = Guid.NewGuid();

        [ObservableProperty]
        public partial string DebitorNumber { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string ShopUri { get; set; } = string.Empty;

        [ObservableProperty]
        public partial bool IsActive { get; set; } = true;

        #endregion

        #region Printers

        [ObservableProperty]
        public partial ICollectionView? PrinterViews { get; set; }

        [ObservableProperty]
        public partial PrinterViewInfo? SelectedPrinterView { get; set; }

        [ObservableProperty]
        public partial IList SelectedPrintersView { get; set; } = new ArrayList();

        #endregion

        #region Materials

        [ObservableProperty]
        public partial ICollectionView? MaterialViews { get; set; }

        [ObservableProperty]
        public partial MaterialViewInfo? SelectedMaterialView { get; set; }

        [ObservableProperty]
        public partial IList SelectedMaterialsView { get; set; } = new ArrayList();
        #endregion

        #region Constructor
        public SearchFirebaseDataDialogViewModel(Action<SearchFirebaseDataDialogViewModel> saveCommand, Action<SearchFirebaseDataDialogViewModel> cancelHandler, IDialogCoordinator dialogCoordinator)
        {
            SaveCommand = new RelayCommand(() => saveCommand(this));
            CancelCommand = new RelayCommand(() => cancelHandler(this));

            _dialogCoordinator = dialogCoordinator;
#if OpenSource
            IsLicenseValid = true;
#else
            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
#endif
            // Auth key goes here
            Firebase = new FirebaseHandler("");
            _ = Task.Run(LoadDataFromFirebase);
        }
        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object? sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
        }
        #endregion

        #region iCommands & Actions
        //public ICommand LoadFromManufacturerCommand => new RelayCommand(async (p) => await LoadFromManufacturer());
        [RelayCommand]
        async Task LoadFromManufacturer()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.Manufacturers };
                SelectManufacturerViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Name = instance.SelectedManufacturer.Name;
                        DebitorNumber = instance.SelectedManufacturer.DebitorNumber;
                        IsActive = instance.SelectedManufacturer.IsActive;
                        ShopUri = instance.SelectedManufacturer.Website;
                    });

                }, instance =>
                {
                    _ = _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                _dialogCoordinator
                );

                _dialog.Content = new SelectManufacturerDialog()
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
        public RelayCommand SaveCommand { get; }
        public RelayCommand CancelCommand { get; }
        #endregion

        #region Methods
        new async Task LoadDataFromFirebase()
        {
            try
            {
                PresetCatalog catalog = await PresetCatalogService.Instance.RefreshAsync();
                Printers = [.. catalog.Printers];
                Materials = [.. catalog.Materials];
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
                await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogExceptionHeadline,
                    string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                    );
            }
        }
        #endregion
    }
}
