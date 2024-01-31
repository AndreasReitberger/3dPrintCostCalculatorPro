using AndreasReitberger.Print3d.Enums;
using AndreasReitberger.Print3d.SQLite.CalculationAdditions;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public class NewCustomAdditionDialogViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties
        bool _isEdit;
        public bool IsEdit
        {
            get => _isEdit;
            set
            {
                if (value == _isEdit)
                    return;

                _isEdit = value;
                OnPropertyChanged();
            }
        }

        Guid _id = Guid.NewGuid();
        public Guid Id
        {
            get => _id;
            set
            {
                if (_id != value)
                {
                    _id = value;
                    OnPropertyChanged();
                }
            }
        }

        string _name = string.Empty;
        public string Name
        {
            get { return _name; }
            set
            {
                _name = value;
                OnPropertyChanged(nameof(Name));
            }
        }

        int _order = 0;
        public int Order
        {
            get => _order;
            set
            {
                if (_order == value) return;

                _order = value;
                OnPropertyChanged();

            }
        }

        double _percentage = 0;
        public double Percentage
        {
            get => _percentage;
            set
            {
                if (_percentage == value) return;

                _percentage = value;
                OnPropertyChanged();

            }
        }

        CustomAdditionCalculationType _calculationType = CustomAdditionCalculationType.AfterApplingMargin;
        public CustomAdditionCalculationType CalculationType
        {
            get => _calculationType;
            set
            {
                if (_calculationType != value)
                {
                    _calculationType = value;
                    OnPropertyChanged();
                }
            }
        }
        #endregion

        #region EnumCollections

        ObservableCollection<CustomAdditionCalculationType> _calculationTypes = new(
            Enum.GetValues(typeof(CustomAdditionCalculationType)).Cast<CustomAdditionCalculationType>().ToList()
            );
        public ObservableCollection<CustomAdditionCalculationType> CalculationTypes
        {
            get => _calculationTypes;
            set
            {
                if (_calculationTypes == value) return;

                _calculationTypes = value;
                OnPropertyChanged();

            }
        }
        #endregion

        #region Constructor

        public NewCustomAdditionDialogViewModel(Action<NewCustomAdditionDialogViewModel> saveCommand,
            Action<NewCustomAdditionDialogViewModel> cancelHandler, IDialogCoordinator dialogCoordinator, CustomAddition addition = null)
        {
            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));

            _dialogCoordinator = dialogCoordinator;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            IsEdit = addition != null;
            try
            {
                var customAddition = addition ?? new CustomAddition();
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
