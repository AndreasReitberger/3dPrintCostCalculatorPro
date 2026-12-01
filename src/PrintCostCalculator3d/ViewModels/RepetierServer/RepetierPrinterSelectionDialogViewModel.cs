using AndreasReitberger.API.Repetier;
using AndreasReitberger.API.Repetier.Models;
using CommunityToolkit.Mvvm.Input;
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
        public partial RepetierClient? RepetierServerPro { get; set; }

        [ObservableProperty]
        public partial bool IsReady { get; set; } = false;

        [ObservableProperty]
        public partial bool IsOnline { get; set; } = false;

        [ObservableProperty]
        public partial string Ip { get; set; } = string.Empty;

        [ObservableProperty]
        public partial int Port { get; set; } = GlobalStaticConfiguration.RepetierServerPro_DefaultPort;

        [ObservableProperty]
        public partial string Api { get; set; } = string.Empty;

        [ObservableProperty]
        public partial bool SecureConnection { get; set; } = false;

        [ObservableProperty]
        public partial RepetierPrinter? SelectedPrinter { get; set; }

        [ObservableProperty]
        public new partial ObservableCollection<RepetierPrinter> Printers { get; set; } = [];

        [ObservableProperty]
        public partial string Printer { get; set; } = string.Empty;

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

            SaveCommand = new RelayCommand(() => saveCommand(this));
            CancelCommand = new RelayCommand(() => cancelHandler(this));
#if OpenSource
            IsLicenseValid = true;
#else
            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
#endif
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
                    await LoadPrinterList();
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

        //public ICommand LoadDatabaseSettingsCommand => new RelayCommand(async (p) => await LoadDatabaseSettings());
        [RelayCommand]
        async Task LoadDatabaseSettings()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                await Task.Run(async () =>
                {
                    Dictionary<ApplicationSettingsKey, object> settings = await DatabaseHandler.Instance.GetSettingsDictionaryAsync(
                    [
                        ApplicationSettingsKey.RepetierServerPro_LastPrinterSlug,

                    ]);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            Printer = DatabaseHandler.GetSettingsObject<string>(settings, ApplicationSettingsKey.RepetierServerPro_LastPrinterSlug);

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

        //public ICommand SelectedPrinterChangedCommand => new RelayCommand((p) => SelectedPrinterChangedAction(p));
        [RelayCommand]
        void SelectedPrinterChanged(object p)
        {
            if (p is RepetierPrinterInfo printer)
            {
                Printer = printer.Slug;
            }
        }
        //public ICommand LoadPrinterListCommand => new RelayCommand(async (p) => await LoadPrinterList());
        [RelayCommand]
        async Task LoadPrinterList()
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
                    ObservableCollection<RepetierPrinter> printers = await RepetierServerPro.GetPrintersAsync();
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

        public RelayCommand SaveCommand { get; }

        public RelayCommand CancelCommand { get; }
        #endregion

        #region LifeCycle
        async Task OnDialogVisibleAsync()
        {
            await Task.Run(async () =>
            {
                //await LoadPrintersAction();
                await LoadDatabaseSettings();
                await DispatchManager.UpdateUIThreadSaveAsync(() =>
                {
                    OnPropertyChanged(nameof(IsLicenseValid));
                });
            });
        }
        #endregion
    }
}
