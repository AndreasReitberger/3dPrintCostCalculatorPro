using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Database;
using PrintCostCalculator3d.Models.Dispatch;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels
{
    class SettingsEULAViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        //readonly bool _isLoading;

        #endregion

        #region Properties
        bool _eula_Agreed = false;
        public bool EULA_Agreed
        {
            get => _eula_Agreed;
            set
            {
                if(_eula_Agreed == value) return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.EULA_Agreed, value);
                }
                _eula_Agreed = value;
                OnPropertyChanged();
            }
        }

        DateTime _eula_DateOfAgreement = DateTime.MinValue;
        public DateTime EULA_DateOfAgreement
        {
            get => _eula_DateOfAgreement;
            set
            {
                if(_eula_DateOfAgreement == value) return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.EULA_DateOfAgreement, value);
                }
                _eula_DateOfAgreement = value;
                OnPropertyChanged();
            }
        }

        string _eulaContent = string.Empty;
        public string EULAContent
        {
            get => _eulaContent;
            set
            {
                _eulaContent = value;
                OnPropertyChanged();
            }
        }
        
        #endregion

        #region Constructor, Load Settings
        public SettingsEULAViewModel(IDialogCoordinator instance)
        {
            _dialogCoordinator = instance;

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
            catch(Exception)
            {
                EULAContent = "";
            }

        }
        #endregion

        #region Commands

        #region Database
        public ICommand LoadDatabaseSettingsCommand => new RelayCommand(async (p) => await LoadDatabaseSettingsAction());
        async Task LoadDatabaseSettingsAction()
        {
            try
            {
                IsBusy = true;
                await Task.Run(async () =>
                {
                    Dictionary<ApplicationSettingsKey, object> settings = await DatabaseHandler.Instance.GetSettingsDictionaryAsync(new()
                    {
                        ApplicationSettingsKey.EULA_Agreed,
                        ApplicationSettingsKey.EULA_DateOfAgreement,
                    });

                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            //EULA_Agreed = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.EULA_Agreed, true);
                            // Must be agreed during installation
                            EULA_Agreed = true;
                            EULA_DateOfAgreement = DatabaseHandler.Instance.GetSettingsObject<DateTime>(settings, ApplicationSettingsKey.EULA_DateOfAgreement, DateTime.MinValue);

                            IsLoading = false;

                            if (EULA_DateOfAgreement == DateTime.MinValue)
                                EULA_DateOfAgreement = DateTime.Now;

                            logger.InfoFormat(Strings.EventPageRefreshedFormated, nameof(SettingsEULAViewModel));
                        }
                        catch (Exception exc)
                        {
                            logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                        }
                    });
                });
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                _ = await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogExceptionHeadline,
                    string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                    );
            }
            IsBusy = false;
        }
        #endregion

        public ICommand ShowEULAOnlineCommand => new RelayCommand(p => ShowEULAOnlineAction());

        void ShowEULAOnlineAction()
        {
            try
            {
                string path = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), GlobalStaticConfiguration.EulaLocalPath);
                _ = Process.Start(path);
            }
            catch(Exception)
            {

            }
        }
        public ICommand ShowEULACommand => new RelayCommand(p => ShowEULAAction());

        void ShowEULAAction()
        {
            try
            {
                _ = Process.Start(GlobalStaticConfiguration.EulaOnlinePath);
            }
            catch (Exception)
            {

            }
        }

        #endregion

        #region LifeCycle
        public async Task OnViewVisibleAsync()
        {
            await Task.Run(async () =>
            {
                await LoadDatabaseSettingsAction();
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
