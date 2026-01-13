using MahApps.Metro.Controls.Dialogs;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Firebase
{
    public partial class SelectDefaultsFromFirebaseDialogViewModel : ViewModelBase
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
        public partial string DebitorNumber { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string ShopUri { get; set; } = string.Empty;

        [ObservableProperty]
        public partial bool IsActive { get; set; } = true;

        #endregion

        #region Constructors
        public SelectDefaultsFromFirebaseDialogViewModel(
            Action<SelectDefaultsFromFirebaseDialogViewModel> saveCommand, Action<SelectDefaultsFromFirebaseDialogViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator)
        {
            SaveCommand = new RelayCommand(() => saveCommand(this));
            CancelCommand = new RelayCommand(() => cancelHandler(this));

            _dialogCoordinator = dialogCoordinator;
        }
        #endregion

        #region iCommands & Actions
        public RelayCommand SaveCommand { get; }

        public RelayCommand CancelCommand { get; }
        #endregion
    }
}
