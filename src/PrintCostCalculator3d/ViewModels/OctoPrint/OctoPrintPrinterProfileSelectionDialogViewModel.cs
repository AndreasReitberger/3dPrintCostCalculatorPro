using AndreasReitberger.API.OctoPrint;
using AndreasReitberger.API.OctoPrint.Models;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Resources.Localization;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels
{
    public partial class OctoPrintPrinterProfileSelectionDialogViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

        [ObservableProperty]
        public partial OctoPrintClient? OctoPrintServer { get; set; }

        [ObservableProperty]
        public partial bool IsReady { get; set; } = false;

        [ObservableProperty]
        public partial bool IsOnline { get; set; } = false;

        [ObservableProperty]
        public partial OctoPrintPrinter? SelectedPrinter { get; set; }

        [ObservableProperty]
        public partial ObservableCollection<OctoPrintPrinter> Printers { get; set; } = [];

        [ObservableProperty]
        public partial string Printer { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string ErrorMessage { get; set; } = string.Empty;

        #endregion

        #region Constructor

        public OctoPrintPrinterProfileSelectionDialogViewModel(
            Action<OctoPrintPrinterProfileSelectionDialogViewModel> saveCommand,
            Action<OctoPrintPrinterProfileSelectionDialogViewModel> cancelHandler,
            OctoPrintClient instance,
            IDialogCoordinator dialogCoordinator
            )
        {
            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));

            _dialogCoordinator = dialogCoordinator;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            Task.Run(async () => await InitOctoPrintAsync(instance));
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
        async Task InitOctoPrintAsync(OctoPrintClient instance)
        {
            try
            {
                OctoPrintServer = instance;
                IsReady = OctoPrintServer.IsReady;
                await OctoPrintServer.CheckOnlineAsync();
                IsOnline = OctoPrintServer.IsOnline;

                if (IsOnline) // && LoadPrinterListCommand.CanExecute(null))
                {
                    await LoadPrinterListAction();
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        #endregion

        #region Commands & Actions
        public ICommand SelectedPrinterChangedCommand => new RelayCommand(p => SelectedPrinterChangedAction(p));
        void SelectedPrinterChangedAction(object p)
        {
            if (p is OctoPrintPrinter printer)
            {
                Printer = printer.Id;
            }
        }

        public ICommand LoadPrinterListCommand => new RelayCommand(async (p) => await LoadPrinterListAction());
        async Task LoadPrinterListAction()
        {
            try
            {
                if (OctoPrintServer == null || !OctoPrintServer.IsReady)
                {
                    return;
                }
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsLoadingPrinters = true);
                await OctoPrintServer.CheckOnlineAsync();
                if (OctoPrintServer.IsOnline)
                {
                    try
                    {
                        ObservableCollection<OctoPrintPrinter> printers = await OctoPrintServer.GetAllPrinterProfilesAsync();
                        await DispatchManager.UpdateUIThreadSaveAsync(() =>
                        {
                            Printers = printers;
                            if (Printers?.Count > 0)
                            {
                                SelectedPrinter = Printers[0];
                            }
                        });
                    }
                    catch (Exception exc)
                    {
                        await DispatchManager.UpdateUIThreadSaveAsync(() => ErrorMessage = exc.Message);
                        LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                        EventManager.Instance.LogError(exc);
                    }
                }
                else
                {
                    _ = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogOctoPrintServerOfflineHeadline,
                        Strings.DialogOctoPrintServerOfflineContent
                        );
                }
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsLoadingPrinters = false);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
                await DispatchManager.UpdateUIThreadSaveAsync(() =>
                {
                    ErrorMessage = exc.Message;
                    IsLoadingPrinters = false;
                });
            }
        }

        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }
        #endregion

        #region LifeCycle

        public async Task OnViewVisibleAsync()
        {
            await Task.Run(async () =>
            {
                //await LoadDatabaseSettingsAction();
                await DispatchManager.UpdateUIThreadSaveAsync(() =>
                {
                    OnPropertyChanged(nameof(IsLicenseValid));
                });
            });
        }
        public void OnViewHide()
        {

        }
        #endregion
    }
}
