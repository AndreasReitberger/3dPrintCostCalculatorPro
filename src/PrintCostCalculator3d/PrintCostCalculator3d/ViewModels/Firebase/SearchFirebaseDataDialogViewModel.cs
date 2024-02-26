using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Models.Firebase;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.ViewModels.Dialogs;
using PrintCostCalculator3d.Views.Dialogs;
using System.Collections;
using System.Collections.ObjectModel;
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
        bool isEdit;

        [ObservableProperty]
        string name = string.Empty;

        [ObservableProperty]
        Guid id = Guid.NewGuid();

        [ObservableProperty]
        string debitorNumber = string.Empty;

        [ObservableProperty]
        string shopUri = string.Empty;

        [ObservableProperty]
        bool isActive = true;

        #endregion

        #region Printers

        [ObservableProperty]
        ICollectionView? printerViews;

        [ObservableProperty]
        PrinterViewInfo? selectedPrinterView;

        [ObservableProperty]
        IList selectedPrintersView = new ArrayList();

        #endregion

        #region Materials

        [ObservableProperty]
        ICollectionView? materialViews;

        [ObservableProperty]
        MaterialViewInfo? selectedMaterialView;

        [ObservableProperty]
        IList selectedMaterialsView = new ArrayList();
        #endregion

        #region Constructor
        public SearchFirebaseDataDialogViewModel(Action<SearchFirebaseDataDialogViewModel> saveCommand, Action<SearchFirebaseDataDialogViewModel> cancelHandler, IDialogCoordinator dialogCoordinator)
        {
            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));

            _dialogCoordinator = dialogCoordinator;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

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
        public ICommand LoadFromManufacturerCommand => new RelayCommand(async (p) => await LoadFromManufacturerAction());
        async Task LoadFromManufacturerAction()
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
        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }
        #endregion

        #region Methods
        new async Task LoadDataFromFirebase()
        {
            try
            {
                Printers = await Firebase.GetDefaultPrintersAsync();
                Materials = await Firebase.GetDefaultMaterialsAsync();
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
