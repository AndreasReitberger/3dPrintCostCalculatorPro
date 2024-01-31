using AndreasReitberger.Print3d.SQLite;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Models.Database;
using PrintCostCalculator3d.Models.Dispatch;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using PrintCostCalculator3d.Views.Dialogs;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public class NewHourlyMachineRateViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties
        Guid _id = Guid.NewGuid();
        public Guid Id
        {
            get => _id;
            set
            {
                if (_id == value) return;
                _id = value;
                OnPropertyChanged();

            }
        }

        bool _isEdit = false;
        public bool IsEdit
        {
            get => _isEdit;
            set
            {
                if (_isEdit == value) return;

                _isEdit = value;
                OnPropertyChanged();
            }
        }

        Printer3d _printer;
        public Printer3d Printer
        {
            get => _printer;
            set
            {
                if (_printer == value) return;
                _printer = value;
                OnPropertyChanged();
            }
        }

        string _name = string.Empty;
        public string Name
        {
            get => _name;
            set
            {
                if (_name == value) return;
                _name = value;
                OnPropertyChanged();
            }
        }

        double _machineHours = 0;
        public double MachineHours
        {
            get => _machineHours;
            set
            {
                if (_machineHours == value) return;

                _machineHours = value;
                OnPropertyChanged();

                // Dependencies
                CalculateMachineHourRate();
                CalculateTotalCosts();
            }
        }

        bool _isPerYear = false;
        public bool IsPerYear
        {
            get => _isPerYear;
            set
            {
                if (_isPerYear == value) return;

                _isPerYear = value;
                OnPropertyChanged();

                // Dependencies
                CalculateDepreciation();
                CalculateInterest();
                CalculateMachineHourRate();
                CalculateTotalCosts();
            }
        }

        int _usefulLifeYears = 4;
        public int UsefulLifeYears
        {
            get => _usefulLifeYears;
            set
            {
                if (_usefulLifeYears == value) return;

                _usefulLifeYears = value;
                OnPropertyChanged();

                // Dependencies
                CalculateDepreciation();
                CalculateMachineHourRate();
                CalculateTotalCosts();
            }
        }

        double _depreciation = 0;
        public double Depreciation
        {
            get => _depreciation;
            set
            {
                if (_depreciation == value) return;

                _depreciation = value;
                OnPropertyChanged();

            }
        }

        double _interestRate = 3;
        public double InterestRate
        {
            get => _interestRate;
            set
            {
                if (_interestRate == value) return;

                _interestRate = value;
                OnPropertyChanged();

                // Dependencies
                CalculateInterest();
                CalculateMachineHourRate();
                CalculateTotalCosts();
            }
        }

        double _interest = 0;
        public double Interest
        {
            get => _interest;
            set
            {
                if (_interest == value) return;

                _interest = value;
                OnPropertyChanged();
            }
        }

        double _replacementCosts = 0;
        public double ReplacementCosts
        {
            get => _replacementCosts;
            set
            {
                if (_replacementCosts == value) return;

                _replacementCosts = value;
                OnPropertyChanged();

                // Dependencies
                CalculateDepreciation();
                CalculateInterest();
                CalculateMachineHourRate();
                CalculateTotalCosts();
            }
        }

        double _maintenanceCosts = 0;
        public double MaintenanceCosts
        {
            get => _maintenanceCosts;
            set
            {
                if (_maintenanceCosts == value) return;

                _maintenanceCosts = value;
                OnPropertyChanged();

                // Dependencies
                CalculateMachineHourRate();
                CalculateTotalCosts();
            }
        }

        double _locationCosts = 0;
        public double LocationCosts
        {
            get => _locationCosts;
            set
            {
                if (_locationCosts == value) return;

                _locationCosts = value;
                OnPropertyChanged();

                // Dependencies
                CalculateMachineHourRate();
                CalculateTotalCosts();
            }
        }

        double _energyCosts = 0;
        public double EnergyCosts
        {
            get => _energyCosts;
            set
            {
                if (_energyCosts == value) return;

                _energyCosts = value;
                OnPropertyChanged();

                // Dependencies
                CalculateMachineHourRate();
                CalculateTotalCosts();
            }
        }

        double _additionalCosts = 0;
        public double AdditionalCosts
        {
            get => _additionalCosts;
            set
            {
                if (_additionalCosts == value) return;

                _additionalCosts = value;
                OnPropertyChanged();

                // Dependencies
                CalculateMachineHourRate();
                CalculateTotalCosts();
            }
        }

        double _maintenanceCostsVariable = 0;
        public double MaintenanceCostsVariable
        {
            get => _maintenanceCostsVariable;
            set
            {
                if (_maintenanceCostsVariable == value) return;

                _maintenanceCostsVariable = value;
                OnPropertyChanged();

                // Dependencies
                CalculateMachineHourRate();
                CalculateTotalCosts();
            }
        }

        double _energyCostsVariable = 0;
        public double EnergyCostsVariable
        {
            get => _energyCostsVariable;
            set
            {
                if (_energyCostsVariable == value) return;

                _energyCostsVariable = value;
                OnPropertyChanged();

                // Dependencies
                CalculateMachineHourRate();
                CalculateTotalCosts();
            }
        }

        double _additionalCostsVariable = 0;
        public double AdditionalCostsVariable
        {
            get => _additionalCostsVariable;
            set
            {
                if (_additionalCostsVariable == value) return;

                _additionalCostsVariable = value;
                OnPropertyChanged();

                // Dependencies
                CalculateMachineHourRate();
                CalculateTotalCosts();
            }
        }

        double _machineHourRate = 0;
        public double MachineHourRate
        {
            get => _machineHourRate;
            set
            {
                if (_machineHourRate == value) return;

                _machineHourRate = value;
                OnPropertyChanged();

            }
        }

        double _totalCosts = 0;
        public double TotalCosts
        {
            get => _totalCosts;
            set
            {
                if (_totalCosts == value) return;

                _totalCosts = value;
                OnPropertyChanged();

            }
        }

        #endregion

        #region Constructor

        public NewHourlyMachineRateViewModel(
            Action<NewHourlyMachineRateViewModel> saveCommand,
            Action<NewHourlyMachineRateViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator,
            HourlyMachineRate hourlyMachineRate = null
            )
        {
            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));
            _dialogCoordinator = dialogCoordinator;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            IsEdit = hourlyMachineRate != null;
            try
            {
                LoadItem(hourlyMachineRate ?? new HourlyMachineRate());
                LoadData();

                Task.Run(async () => await OnDialogVisibleAsync());

                LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventViewInitFormated, this.GetType().Name));
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public void LoadData()
        {
            CalculateDepreciation();
            CalculateInterest();
        }

        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
        }
        #endregion

        #region Methods
        void LoadItem(HourlyMachineRate machineRate)
        {
            // Load Id if material is not null
            if (machineRate != null)
                Id = machineRate.Id;

            Name = machineRate.Name;
            IsPerYear = machineRate.PerYear;
            MachineHours = machineRate.MachineHours;
            ReplacementCosts = machineRate.ReplacementCosts;
            UsefulLifeYears = machineRate.UsefulLifeYears;
            InterestRate = machineRate.InterestRate;
            MaintenanceCosts = machineRate.MaintenanceCosts;
            LocationCosts = machineRate.LocationCosts;
            EnergyCosts = machineRate.EnergyCosts;
            AdditionalCosts = machineRate.AdditionalCosts;
            MaintenanceCostsVariable = machineRate.MaintenanceCostsVariable;
            EnergyCostsVariable = machineRate.EnergyCostsVariable;
            AdditionalCostsVariable = machineRate.AdditionalCostsVariable;
            MachineHourRate = machineRate.CalcMachineHourRate;
        }
        double CalculateDepreciation()
        {
            Depreciation = 0;

            if (ReplacementCosts > 0 && UsefulLifeYears > 0)
                Depreciation = Math.Round(ReplacementCosts / UsefulLifeYears, 2);

            return Depreciation;
        }
        double CalculateInterest()
        {
            Interest = 0;

            if (ReplacementCosts > 0 && InterestRate > 0)
                Interest = Math.Round((ReplacementCosts / 2) / 100 * InterestRate, 2);

            return Interest;
        }
        double CalculateMachineHourRate()
        {
            MachineHourRate = 0;
            try
            {
                MachineHourRate = (Depreciation + Interest + (MaintenanceCosts + LocationCosts + EnergyCosts + AdditionalCosts) * (IsPerYear ? 1 : 12)
                    + (MaintenanceCostsVariable + EnergyCostsVariable + AdditionalCostsVariable) * (IsPerYear ? 1 : 12)) / (MachineHours * (IsPerYear ? 1 : 12));
                return MachineHourRate;
            }
            catch (Exception)
            {
                return 0;
            }
        }
        double CalculateTotalCosts()
        {
            TotalCosts = 0;
            try
            {
                TotalCosts = (ReplacementCosts + (Interest +
                    ((MaintenanceCosts + LocationCosts + EnergyCosts + AdditionalCosts)
                    + (MaintenanceCostsVariable + EnergyCostsVariable + AdditionalCostsVariable)) * (IsPerYear ? 1 : 12))
                    * UsefulLifeYears);
                return TotalCosts;
            }
            catch (Exception)
            {
                return 0;
            }
        }
        #endregion

        #region Commands & Actions

        public ICommand SelectPrinterToLoadCommand => new RelayCommand(async (p) => await SelectPrinterToLoadAction());
        async Task SelectPrinterToLoadAction()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.LabelSelectPrinter };
                SelectPrinterViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Printer = instance.SelectedPrinter;
                        Name = Printer.Name;
                        ReplacementCosts = Printer.Price;
                    });
                }, instance =>
                {
                    _ = _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                _dialogCoordinator
                );

                _dialog.Content = new SelectPrinterDialog()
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

        #region LifeCycle
        async Task OnDialogVisibleAsync()
        {
            List<Printer3d> printers = await DatabaseHandler.Instance.GetPrintersWithChildrenAsync();
            await DispatchManager.UpdateUIThreadSaveAsync(() =>
            {
                //Printers = new(printers ?? new());
            });
        }
        #endregion
    }
}
