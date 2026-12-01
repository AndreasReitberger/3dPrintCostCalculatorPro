using CommunityToolkit.Mvvm.Input;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Resources.Localization;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Data;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels
{
    public partial class SettingsLanguageViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties
        public ICollectionView Languages { get; private set; }

        [ObservableProperty]
        public partial string CultureCode { get; set; } = string.Empty;

        partial void OnCultureCodeChanged(string value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Localization_CultureCode, value);
            }
        }

        [ObservableProperty]
        public partial LocalizationInfo? SelectedLanguage { get; set; }

        partial void OnSelectedLanguageChanged(LocalizationInfo? oldValue, LocalizationInfo? newValue)
        {
            if (!IsLoading && newValue is not null) // Don't change if the value is null (can happen when a user searchs for a language....)
            {
                LocalizationManager.GetInstance().Change(newValue);
                CultureCode = newValue.Code;
                RestartRequired = (newValue.Code != CultureCode);
            }
        }

        [ObservableProperty]
        public partial string Search { get; set; }

        partial void OnSearchChanged(string value)
        {
            Languages?.Refresh();
        }

        [ObservableProperty]
        public partial bool RestartRequired { get; set; }

        #endregion

        #region Construtor, LoadSettings
        public SettingsLanguageViewModel(IDialogCoordinator dialogCoordinator)
        {
            _dialogCoordinator = dialogCoordinator;
#if OpenSource
            IsLicenseValid = true;
#else
            IsLicenseValid = LicenseManager.LicensesIsValid;
            //LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
#endif
            InitLanaguageList();
        }
        void InitLanaguageList()
        {
            IsLoading = true;
            Languages = CollectionViewSource.GetDefaultView(LocalizationManager.List);
            Languages.SortDescriptions.Add(new SortDescription(nameof(LocalizationInfo.IsOfficial), ListSortDirection.Descending));
            Languages.SortDescriptions.Add(new SortDescription(nameof(LocalizationInfo.PercentTranslated), ListSortDirection.Descending));
            Languages.SortDescriptions.Add(new SortDescription(nameof(LocalizationInfo.Name), ListSortDirection.Ascending));

            Languages.Filter = o =>
            {
                if (string.IsNullOrEmpty(Search))
                    return true;

                if (o is not LocalizationInfo info)
                    return false;

                string search = Search.Trim();
                // Search by: Name
                return info.Name.IndexOf(search, StringComparison.OrdinalIgnoreCase) > -1 || info.NativeName.IndexOf(search, StringComparison.OrdinalIgnoreCase) > -1;
            };

            SelectedLanguage = Languages.Cast<LocalizationInfo>().FirstOrDefault(x => x.Code == LocalizationManager.GetInstance().Current.Code);
            IsLoading = false;
        }
        #endregion

        #region ICommands & Actions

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
                        ApplicationSettingsKey.Localization_CultureCode,

                    ]);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            CultureCode = DatabaseHandler.GetSettingsObject<string>(settings, ApplicationSettingsKey.Localization_CultureCode, "en-US");

                            IsLoading = false;
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(SettingsLanguageViewModel));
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

        //public ICommand ClearSearchCommand => new RelayCommand(p => ClearSearch());
        [RelayCommand]
        void ClearSearch()
        {
            Search = string.Empty;
        }

        //public ICommand OpenWebsiteCommand => new RelayCommand(async (p) => await OpenWebsiteAction(p));
        [RelayCommand]
        Task OpenWebsite(object url) => ConfirmExternalUriHelper.OpenExternalUriAsync((string)url, this, _dialogCoordinator, false);
        #endregion

        #region Lifecycle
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
