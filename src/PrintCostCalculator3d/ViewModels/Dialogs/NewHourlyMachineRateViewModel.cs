using CommunityToolkit.Mvvm.Input;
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
        public partial Guid Id { get; set; } = Guid.NewGuid();

        [ObservableProperty]
        public partial bool IsEdit { get; set; } = false;

        [ObservableProperty]
        public partial Printer3d? Printer { get; set; }

        [ObservableProperty]
        public partial string Name { get; set; } = string.Empty;

        [ObservableProperty]
        public partial double MachineHours { get; set; } = 0;

        partial void OnMachineHoursChanged(double value)
        {
            CalculateMachineHourRate();
            CalculateTotalCosts();
        }

        [ObservableProperty]
        public partial bool IsPerYear { get; set; } = false;

        partial void OnIsPerYearChanged(bool value)
        {
            // Dependencies
            CalculateDepreciation();
            CalculateInterest();
            CalculateMachineHourRate();
            CalculateTotalCosts();
        }

        [ObservableProperty]
        public partial int UsefulLifeYears { get; set; } = 4;

        partial void OnUsefulLifeYearsChanged(int value)
        {
            // Dependencies
            CalculateDepreciation();
            CalculateMachineHourRate();
            CalculateTotalCosts();
        }

        [ObservableProperty]
        public partial double Depreciation { get; set; } = 0;

        [ObservableProperty]
        public partial double InterestRate { get; set; } = 3;

        partial void OnInterestRateChanged(double value)
        {
            // Dependencies
            CalculateInterest();
            CalculateMachineHourRate();
            CalculateTotalCosts();
        }

        [ObservableProperty]
        public partial double Interest { get; set; } = 0;

        [ObservableProperty]
        public partial double ReplacementCosts { get; set; } = 0;

        partial void OnReplacementCostsChanged(double value)
        {
            // Dependencies
            CalculateDepreciation();
            CalculateInterest();
            CalculateMachineHourRate();
            CalculateTotalCosts();
        }

        [ObservableProperty]
        public partial double MaintenanceCosts { get; set; } = 0;

        partial void OnMaintenanceCostsChanged(double value)
        {
            // Dependencies
            CalculateMachineHourRate();
            CalculateTotalCosts();
        }
        [ObservableProperty]
        public partial double LocationCosts { get; set; } = 0;

        partial void OnLocationCostsChanged(double value)
        {
            // Dependencies
            CalculateMachineHourRate();
            CalculateTotalCosts();
        }

        [ObservableProperty]
        public partial double EnergyCosts { get; set; } = 0;

        partial void OnEnergyCostsChanged(double value)
        {
            // Dependencies
            CalculateMachineHourRate();
            CalculateTotalCosts();
        }

        [ObservableProperty]
        public partial double AdditionalCosts { get; set; } = 0;

        partial void OnAdditionalCostsChanged(double value)
        {
            // Dependencies
            CalculateMachineHourRate();
            CalculateTotalCosts();
        }

        [ObservableProperty]
        public partial double MaintenanceCostsVariable { get; set; } = 0;

        partial void OnMaintenanceCostsVariableChanged(double value)
        {
            // Dependencies
            CalculateMachineHourRate();
            CalculateTotalCosts();
        }

        [ObservableProperty]
        public partial double EnergyCostsVariable { get; set; } = 0;

        partial void OnEnergyCostsVariableChanged(double value)
        {
            // Dependencies
            CalculateMachineHourRate();
            CalculateTotalCosts();
        }

        [ObservableProperty]
        public partial double AdditionalCostsVariable { get; set; } = 0;

        partial void OnAdditionalCostsVariableChanged(double value)
        {
            // Dependencies
            CalculateMachineHourRate();
            CalculateTotalCosts();
        }

        [ObservableProperty]
        public partial double MachineHourRate { get; set; } = 0;

        [ObservableProperty]
        public partial double TotalCosts { get; set; } = 0;

        #endregion

        #region Constructor

        public NewHourlyMachineRateViewModel(
            Action<NewHourlyMachineRateViewModel> saveCommand,
            Action<NewHourlyMachineRateViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator,
            HourlyMachineRate? hourlyMachineRate = null
            )
        {
            SaveCommand = new RelayCommand(() => saveCommand(this));
            CancelCommand = new RelayCommand(() => cancelHandler(this));
            _dialogCoordinator = dialogCoordinator;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            IsEdit = hourlyMachineRate is not null;
            try
            {
                LoadItem(hourlyMachineRate ?? new HourlyMachineRate());
                LoadData();

                Task.Run(OnDialogVisibleAsync);

                LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventViewInitFormated, GetType().Name));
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
            if (machineRate is not null)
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

        //public ICommand SelectPrinterToLoadCommand => new RelayCommand(async (p) => await SelectPrinterToLoad());
        [RelayCommand]
        async Task SelectPrinterToLoad()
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
