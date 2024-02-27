using AndreasReitberger.Print3d.SQLite.MaterialAdditions;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Resources.Localization;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public partial class NewMaterialTypeDialogViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties
        [ObservableProperty]
        bool isEdit;

        [ObservableProperty]
        Guid id = Guid.NewGuid();

        [ObservableProperty]
        string material = string.Empty;

        [ObservableProperty]
        string polymer = string.Empty;

        [ObservableProperty]
        Material3dFamily materialFamily = Material3dFamily.Filament;
        #endregion

        #region EnumCollections

        #region MaterialFamilies
        [ObservableProperty]
        ObservableCollection<Material3dFamily> materialFamilies = new(
            Enum.GetValues(typeof(Material3dFamily)).Cast<Material3dFamily>().ToList()
            );

        #endregion

        #endregion

        #region Constructor, LoadSettings

        public NewMaterialTypeDialogViewModel(
            Action<NewMaterialTypeDialogViewModel> saveCommand,
            Action<NewMaterialTypeDialogViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator,
            Material3dType? materialType = null
            )
        {
            SaveCommand = new RelayCommand(p => saveCommand(this), p => SaveCommand_CanExecute());
            CancelCommand = new RelayCommand(p => cancelHandler(this));
            _dialogCoordinator = dialogCoordinator;

            IsEdit = materialType is not null;
            try
            {
                LoadItem(materialType ?? new Material3dType());
                Task.Run(OnDialogVisibleAsync);
                LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventViewInitFormated, this.GetType().Name));
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object? sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
        }
        #endregion

        #region Methods
        void LoadItem(Material3dType materialType)
        {
            // Load Id if material is not null
            if (materialType is not null && materialType.Id != Guid.Empty)
            {
                Id = materialType.Id;
            }

            Material = materialType.Material;
            Polymer = materialType.Polymer;
            MaterialFamily = materialType.Family;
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
                LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(NewMaterialTypeDialogViewModel));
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

        public ICommand SaveCommand { get; }
        bool SaveCommand_CanExecute()
        {
            return !string.IsNullOrEmpty(Material);
        }

        public ICommand CancelCommand { get; }
        #endregion

        #region LifeCycle
        async Task OnDialogVisibleAsync()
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
        #endregion
    }
}
