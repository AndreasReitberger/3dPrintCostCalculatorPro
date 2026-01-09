using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Resources.Localization;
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
        public partial bool IsEdit { get; set; }

        [ObservableProperty]
        public partial Guid Id { get; set; } = Guid.NewGuid();

        [ObservableProperty]
        public partial string Name { get; set; } = string.Empty;

        [ObservableProperty]
        public partial int Order { get; set; } = 0;

        [ObservableProperty]
        public partial double Percentage { get; set; } = 0;

        [ObservableProperty]
        public partial CustomAdditionCalculationType CalculationType { get; set; } = CustomAdditionCalculationType.AfterApplingMargin;

        #endregion

        #region Constructor

        public NewCustomAdditionDialogViewModel(Action<NewCustomAdditionDialogViewModel> saveCommand,
            Action<NewCustomAdditionDialogViewModel> cancelHandler, IDialogCoordinator dialogCoordinator, CustomAddition? addition = null)
        {
            SaveCommand = new RelayCommand(() => saveCommand(this));
            CancelCommand = new RelayCommand(() => cancelHandler(this));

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

                LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventViewInitFormated, GetType().Name));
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
