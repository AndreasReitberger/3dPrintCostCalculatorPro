using AndreasReitberger.API.Repetier;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Resources.Localization;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels
{
    public partial class RepetierServerProNewServerDialogViewModel : ViewModelBase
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
        string serverName = string.Empty;

        [ObservableProperty]
        string address = string.Empty;

        [ObservableProperty]
        int port = GlobalStaticConfiguration.RepetierServerPro_DefaultPort;

        [ObservableProperty]
        string aPI = string.Empty;

        [ObservableProperty]
        string printerSlug = string.Empty;

        [ObservableProperty]
        bool sSL = false;

        #endregion

        #region Constructor
        public RepetierServerProNewServerDialogViewModel(
            Action<RepetierServerProNewServerDialogViewModel> saveCommand,
            Action<RepetierServerProNewServerDialogViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator,
            RepetierClient server = null
            )
        {
            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));
            _dialogCoordinator = dialogCoordinator;

            IsLoading = true;
            LoadSettings();
            IsLoading = false;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            IsEdit = server is not null;
            try
            {
                LoadItem(server ?? new RepetierClient() { Port = GlobalStaticConfiguration.RepetierServerPro_DefaultPort });
                LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventViewInitFormated, GetType().Name));
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        void LoadSettings()
        {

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
        void LoadItem(RepetierClient server)
        {
            // Load Id if material is not null
            if (server is not null && server.Id != Guid.Empty)
            {
                Id = server.Id;
            }
            ServerName = server.ServerName;
            Address = server.ServerAddress;
            API = server.ApiKey;
            SSL = server.IsSecure;
            Port = server.Port;
        }
        #endregion

        #region Commands & Actions
        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }
        #endregion
    }
}
