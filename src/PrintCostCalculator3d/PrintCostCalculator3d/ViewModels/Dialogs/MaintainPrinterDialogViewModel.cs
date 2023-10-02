using AndreasReitberger.Print3d.SQLite.MaintenanceAdditions;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Models.Dispatch;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public class MaintainPrinterDialogViewModel : ViewModelBase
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
                if (_id == value) return;
                _id = value;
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

        List<Printer3d> _printers = new();
        public List<Printer3d> Printers
        {
            get => _printers;
            set
            {
                if (_printers == value) return;
                _printers = value;
                OnPropertyChanged();
            }
        }

        string _category = string.Empty;
        public string Category
        {
            get => _category;
            set
            {
                if (_category == value) return;
                _category = value;
                OnPropertyChanged();
            }
        }

        string _description = string.Empty;
        public string Description
        {
            get => _description;
            set
            {
                if (_description == value) return;
                _description = value;
                OnPropertyChanged();
            }
        }

        DateTimeOffset _dateTime = DateTimeOffset.Now;
        public DateTimeOffset DateTime
        {
            get => _dateTime;
            set
            {
                if (_dateTime == value) return;
                _dateTime = value;
                OnPropertyChanged();
            }
        }

        double _duration = 0;
        public double Duration
        {
            get => _duration;
            set
            {
                if (_duration == value) return;
                _duration = value;
                OnPropertyChanged();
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
            }
        }

        #endregion

        #region Spareparts
        ObservableCollection<Sparepart> _spareparts = new();
        public ObservableCollection<Sparepart> Spareparts
        {
            get => _spareparts;
            set
            {
                if (_spareparts == value) return;
                _spareparts = value;
                OnPropertyChanged();
            }
        }

        #endregion

        #region Constructor, LoadSettings
        public MaintainPrinterDialogViewModel(
            Action<MaintainPrinterDialogViewModel> saveCommand,
            Action<MaintainPrinterDialogViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator,
            Printer3d printer,
            Maintenance3d maintenance = null
            )
        {
            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));

            _dialogCoordinator = dialogCoordinator;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            IsLoading = true;
            LoadSettings();
            IsLoading = false;

            Printer = printer;
            IsEdit = maintenance != null;
            try
            {
                Id = maintenance?.Id ?? Guid.NewGuid();
                //LoadItem(customer ?? new Printer3d());
                if (IsEdit)
                {
                    LoadItem(maintenance);
                }
                Task.Run(async () => await OnDialogVisibleAsync());
                LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventViewInitFormated, this.GetType().Name));
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }

        void LoadSettings()
        {

        }
        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
        }
        #endregion

        #region ICommands & Actions
        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }

        [Obsolete("Not used")]
        public ICommand SelectedMaterialChangedCommand => new RelayCommand((p) => SelectedMaterialChangedAction(p));
        [Obsolete("Not used")]
        void SelectedMaterialChangedAction(object material)
        {
            try
            {

            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }
        #endregion

        #region Methods
        void LoadItem(Maintenance3d maintenance)
        {
            // Load Id if material is not null
            Description = maintenance.Description;
            Category = maintenance.Category;
            Duration = maintenance.Duration;
            DateTime = maintenance.Date;
            AdditionalCosts = maintenance.AdditionalCosts;
            Spareparts = new(maintenance.Spareparts ?? new());
        }
        #endregion

        #region LifeCycle
        async Task OnDialogVisibleAsync()
        {
            List<Printer3d> printers = await DatabaseHandler.Instance.GetPrintersWithChildrenAsync();
            await DispatchManager.UpdateUIThreadSaveAsync(() =>
            {
                Printers = printers;
                //LoadItem(printer);
            });
        }
        #endregion
    }
}
