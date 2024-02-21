using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Views.Dialogs;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public partial class NewHourlyMachineRateViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator? _dialogCoordinator;
        #endregion

        #region Properties
        [ObservableProperty]
        Guid id = Guid.NewGuid();

        [ObservableProperty]
        bool isEdit = false;

        [ObservableProperty]
        Printer3d? printer;

        [ObservableProperty]
        string name = string.Empty;

        [ObservableProperty]
        double machineHours = 0;
        partial void OnMachineHoursChanged(double value)
        {
                CalculateMachineHourRate();
                CalculateTotalCosts();
        }

        [ObservableProperty]
        bool isPerYear = false;
        partial void OnIsPerYearChanged(bool value)
        {
            // Dependencies
            CalculateDepreciation();
            CalculateInterest();
            CalculateMachineHourRate();
            CalculateTotalCosts();
        }

        [ObservableProperty]
        int usefulLifeYears = 4;
        partial void OnUsefulLifeYearsChanged(int value)
        {
            // Dependencies
            CalculateDepreciation();
            CalculateMachineHourRate();
            CalculateTotalCosts();
        }

        [ObservableProperty]
        double depreciation = 0;

        [ObservableProperty]
        double interestRate = 3;
        partial void OnInterestRateChanged(double value)
        {
            // Dependencies
            CalculateInterest();
            CalculateMachineHourRate();
            CalculateTotalCosts();
        }

        [ObservableProperty]
        double interest = 0;

        [ObservableProperty]
        double replacementCosts = 0;
        partial void OnReplacementCostsChanged(double value)
        {
            // Dependencies
            CalculateDepreciation();
            CalculateInterest();
            CalculateMachineHourRate();
            CalculateTotalCosts();
        }

        [ObservableProperty]
        double maintenanceCosts = 0;
        partial void OnMaintenanceCostsChanged(double value)
        {
            // Dependencies
            CalculateMachineHourRate();
            CalculateTotalCosts();
        }
        [ObservableProperty]
        double locationCosts = 0;
        partial void OnLocationCostsChanged(double value)
        {
            // Dependencies
            CalculateMachineHourRate();
            CalculateTotalCosts();
        }

        [ObservableProperty]
        double energyCosts = 0;
        partial void OnEnergyCostsChanged(double value)
        {
            // Dependencies
            CalculateMachineHourRate();
            CalculateTotalCosts();
        }

        [ObservableProperty]
        double additionalCosts = 0;
        partial void OnAdditionalCostsChanged(double value)
        {
            // Dependencies
            CalculateMachineHourRate();
            CalculateTotalCosts();
        }

        [ObservableProperty]
        double maintenanceCostsVariable = 0;
        partial void OnMaintenanceCostsVariableChanged(double value)
        {
            // Dependencies
            CalculateMachineHourRate();
            CalculateTotalCosts();
        }

        [ObservableProperty]
        double energyCostsVariable = 0;
        partial void OnEnergyCostsVariableChanged(double value)
        {
            // Dependencies
            CalculateMachineHourRate();
            CalculateTotalCosts();
        }

        [ObservableProperty]
        double additionalCostsVariable = 0;
        partial void OnAdditionalCostsVariableChanged(double value)
        {
            // Dependencies
            CalculateMachineHourRate();
            CalculateTotalCosts();
        }

        [ObservableProperty]
        double machineHourRate = 0;

        [ObservableProperty]
        double totalCosts = 0;

        #endregion

        #region Constructor

        public NewHourlyMachineRateViewModel(
            Action<NewHourlyMachineRateViewModel> saveCommand,
            Action<NewHourlyMachineRateViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator,
            HourlyMachineRate? hourlyMachineRate = null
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
        void LicenseManager_OnLicenseStateChanged(object? sender, Models.Events.LicenseStateChangedEventArgs e)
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
