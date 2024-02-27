using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Resources.Localization;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public partial class NewCustomAdditionDialogViewModel : ViewModelBase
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
        string name = string.Empty;

        [ObservableProperty]
        int order = 0;

        [ObservableProperty]
        double percentage = 0;

        [ObservableProperty]
        CustomAdditionCalculationType calculationType = CustomAdditionCalculationType.AfterApplingMargin;

        #endregion

        #region EnumCollections

        [ObservableProperty]
        ObservableCollection<CustomAdditionCalculationType> calculationTypes = new(
            Enum.GetValues(typeof(CustomAdditionCalculationType)).Cast<CustomAdditionCalculationType>().ToList()
            );

        #endregion

        #region Constructor

        public NewCustomAdditionDialogViewModel(Action<NewCustomAdditionDialogViewModel> saveCommand,
            Action<NewCustomAdditionDialogViewModel> cancelHandler, IDialogCoordinator dialogCoordinator, CustomAddition? addition = null)
        {
            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));

            _dialogCoordinator = dialogCoordinator;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            IsEdit = addition is not null;
            try
            {
                CustomAddition customAddition = addition ?? new();
                Name = customAddition.Name;
                Percentage = customAddition.Percentage;
                Order = customAddition.Order;
                CalculationType = customAddition.CalculationType;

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

        #region Commands & Actions
        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }
        #endregion
    }
}
