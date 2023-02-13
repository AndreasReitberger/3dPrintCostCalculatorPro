using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Utilities;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public class DashboardSelectTabContentDialogViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

        ObservableCollection<string> _printers = new();
        public ObservableCollection<string> TabContents
        {
            get => _printers;
            set
            {
                if (_printers != value)
                {
                    _printers = value;
                    OnPropertyChanged();
                }
            }
        }

        DashboardTabContentType _tabContent;
        public DashboardTabContentType TabContent
        {
            get => _tabContent;
            set
            {
                if (_tabContent == value) return;
                _tabContent = value;
                OnPropertyChanged();
                
            }
        }
        #endregion

        #region EnumCollections

        #region ContentTypes
        ObservableCollection<DashboardTabContentType> _contentTypes = new(
            Enum.GetValues(typeof(DashboardTabContentType)).Cast<DashboardTabContentType>().ToList()
            );
        public ObservableCollection<DashboardTabContentType> ContentTypes
        {
            get => _contentTypes;
            set
            {
                if (_contentTypes == value) return;
                _contentTypes = value;
                OnPropertyChanged();

            }
        }

        #endregion

        #endregion

        #region Constructor
        public DashboardSelectTabContentDialogViewModel(
            Action<DashboardSelectTabContentDialogViewModel> saveCommand,
            Action<DashboardSelectTabContentDialogViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator
            )
        {
            _dialogCoordinator = dialogCoordinator;

            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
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

        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }
        #endregion
    }
}
