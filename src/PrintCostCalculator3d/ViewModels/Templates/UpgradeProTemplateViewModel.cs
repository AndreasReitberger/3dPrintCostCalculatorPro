using CommunityToolkit.Mvvm.Input;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Resources.Localization;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Templates
{
    public partial class UpgradeProTemplateViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Constructor, LoadSettings
        public UpgradeProTemplateViewModel(IDialogCoordinator dialog)
        {
            _dialogCoordinator = dialog;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventViewInitFormated, GetType().Name));
        }
        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object? sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
        }
        #endregion

        #region ICommand & Actions

        #region Pro Version
        //public ICommand GoProCommand => new RelayCommand(async (p) => await GoPro());
        [RelayCommand]
        Task GoPro() => ConfirmExternalUriHelper.OpenExternalUriAsync(GlobalStaticConfiguration.GoProUri, this, _dialogCoordinator);
        #endregion

        #endregion

        #region Methods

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
