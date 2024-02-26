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
        bool isEdit;

        [ObservableProperty]
        Guid id = Guid.NewGuid();

        [ObservableProperty]
        string name = string.Empty;

        [ObservableProperty]
        string debitorNumber = string.Empty;

        [ObservableProperty]
        string shopUri = string.Empty;

        [ObservableProperty]
        bool isActive = true;

        #endregion

        #region Constructors
        public SelectDefaultsFromFirebaseDialogViewModel(
            Action<SelectDefaultsFromFirebaseDialogViewModel> saveCommand, Action<SelectDefaultsFromFirebaseDialogViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator)
        {
            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));

            _dialogCoordinator = dialogCoordinator;
        }
        #endregion

        #region iCommands & Actions
        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }
        #endregion
    }
}
