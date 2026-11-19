using CommunityToolkit.Mvvm.Input;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Files;
using PrintCostCalculator3d.Resources.Localization;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels
{
    public partial class SettingsEULAViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        //readonly bool _isLoading;

        #endregion

        #region Properties
        [ObservableProperty]
        public partial bool EULA_Agreed { get; set; } = false;

        partial void OnEULA_AgreedChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.EULA_Agreed, value);
            }
        }

        [ObservableProperty]
        public partial DateTime EULA_DateOfAgreement { get; set; } = DateTime.MinValue;

        partial void OnEULA_DateOfAgreementChanged(DateTime value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.EULA_DateOfAgreement, value);
            }
        }

        [ObservableProperty]
        public partial string EULAContent { get; set; } = string.Empty;

        #endregion

        #region Constructor, Load Settings
        public SettingsEULAViewModel(IDialogCoordinator instance)
        {
            _dialogCoordinator = instance;
#if OpenSource
            IsLicenseValid = true;
#else
            IsLicenseValid = LicenseManager.LicensesIsValid;
            //LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
#endif

            IsLoading = true;
            LoadSettings();
            IsLoading = false;

            //Task.Run(async () => await OnViewVisibleAsync());
        }
        void LoadSettings()
        {
            try
            {
                EULAContent = File.ReadAllText(
                    Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), GlobalStaticConfiguration.EulaLocalPath)
                    );
            }
            catch (Exception)
            {
                EULAContent = "";
            }

        }
        #endregion

        #region Commands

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
                        ApplicationSettingsKey.EULA_Agreed,
                        ApplicationSettingsKey.EULA_DateOfAgreement,
                    ]);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            //EULA_Agreed = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.EULA_Agreed, true);
                            // Must be agreed during installation
                            EULA_Agreed = true;
                            EULA_DateOfAgreement = DatabaseHandler.GetSettingsObject<DateTime>(settings, ApplicationSettingsKey.EULA_DateOfAgreement, DateTime.MinValue);

                            IsLoading = false;

                            if (EULA_DateOfAgreement == DateTime.MinValue)
                                EULA_DateOfAgreement = DateTime.Now;

                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(SettingsEULAViewModel));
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

        //public ICommand ShowEULAOnlineCommand => new RelayCommand(p => ShowEULAOnline());
        [RelayCommand]
        void ShowEULAOnline()
        {
            string path = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), GlobalStaticConfiguration.EulaLocalPath);
            FileManager.OpenFileOrParentFolder(path);
        }

        //public ICommand ShowEULACommand => new RelayCommand(p => ShowEULA());
        [RelayCommand]
        void ShowEULA() => ConfirmExternalUriHelper.OpenExternalUri(GlobalStaticConfiguration.EulaOnlinePath);

        #endregion

        #region LifeCycle
        public async Task OnViewVisibleAsync()
        {
            await Task.Run(async () =>
            {
                await LoadDatabaseSettings();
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
