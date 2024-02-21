using AndreasReitberger.API.Repetier;
using AndreasReitberger.API.Repetier.Models;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Resources.Localization;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels
{
    public partial class RepetierPrinterSelectionDialogViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

        [ObservableProperty]
        RepetierClient? repetierServerPro;

        [ObservableProperty]
        bool isReady = false;

        [ObservableProperty]
        bool isOnline = false;

        [ObservableProperty]
        string ip = string.Empty;

        [ObservableProperty]
        int port = GlobalStaticConfiguration.RepetierServerPro_DefaultPort;

        [ObservableProperty]
        string api = string.Empty;

        [ObservableProperty]
        bool secureConnection = false;

        [ObservableProperty]
        RepetierPrinter? selectedPrinter;

        [ObservableProperty]
        new ObservableCollection<RepetierPrinter> printers = [];

        [ObservableProperty]
        string printer = string.Empty;

        #endregion

        #region Constructor

        public RepetierPrinterSelectionDialogViewModel(
            Action<RepetierPrinterSelectionDialogViewModel> saveCommand,
            Action<RepetierPrinterSelectionDialogViewModel> cancelHandler,
            RepetierClient instance,
            IDialogCoordinator dialogCoordinator
            )
        {
            _dialogCoordinator = dialogCoordinator;

            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            Task.Run(async () =>
            {
                await OnDialogVisibleAsync();
                await InitRepetierServerPro(instance);
            });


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
        async Task InitRepetierServerPro(RepetierClient instance)
        {
            try
            {
                RepetierServerPro = instance;
                IsReady = RepetierServerPro.IsReady;
                await RepetierServerPro.CheckOnlineAsync();
                IsOnline = RepetierServerPro.IsOnline;

                if (IsOnline)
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

        #region Database

        public ICommand LoadDatabaseSettingsCommand => new RelayCommand(async (p) => await LoadDatabaseSettingsAction());
        async Task LoadDatabaseSettingsAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                await Task.Run(async () =>
                {
                    Dictionary<ApplicationSettingsKey, object> settings = await DatabaseHandler.Instance.GetSettingsDictionaryAsync(new()
                    {
                        ApplicationSettingsKey.RepetierServerPro_LastPrinterSlug,

                    });
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            Printer = DatabaseHandler.Instance.GetSettingsObject<string>(settings, ApplicationSettingsKey.RepetierServerPro_LastPrinterSlug);

                            IsLoading = false;
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(RepetierPrinterSelectionDialogViewModel));
                        }
                        catch (Exception exc)
                        {
                            LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                            EventManager.Instance.LogError(exc);
                        }
                    });
                });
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
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter--);
        }
        #endregion

        public ICommand SelectedPrinterChangedCommand => new RelayCommand((p) => SelectedPrinterChangedAction(p));
        void SelectedPrinterChangedAction(object p)
        {
            if (p is RepetierPrinterInfo printer)
            {
                Printer = printer.Slug;
            }
        }
        public ICommand LoadPrinterListCommand => new RelayCommand(async (p) => await LoadPrinterListAction());
        async Task LoadPrinterListAction()
        {
            try
            {
                if (RepetierServerPro == null || !RepetierServerPro.IsReady)
                {
                    return;
                }

                await RepetierServerPro.CheckOnlineAsync();
                if (RepetierServerPro.IsOnline)
                {
                    var printers = await RepetierServerPro.GetPrintersAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Printers = printers;
                        if (Printers?.Count > 0)
                        {
                            SelectedPrinter = Printers.FirstOrDefault(printer => printer.Slug == Printer) ?? Printers.FirstOrDefault(printer => printer.Online > 0);
                            Printer = SelectedPrinter?.Slug;
                        }
                    });
                }
                else
                {
                    _ = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogRepetierServerProOfflineHeadline,
                        Strings.DialogRepetierServerProOfflineContent
                        );
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }
        #endregion

        #region LifeCycle
        async Task OnDialogVisibleAsync()
        {
            await Task.Run(async () =>
            {
                //await LoadPrintersAction();
                await LoadDatabaseSettingsAction();
                await DispatchManager.UpdateUIThreadSaveAsync(() =>
                {
                    OnPropertyChanged(nameof(IsLicenseValid));
                });
            });
        }
        #endregion
    }
}
