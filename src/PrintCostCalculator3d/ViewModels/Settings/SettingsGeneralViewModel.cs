using CommunityToolkit.Mvvm.Input;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Applications;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Resources.Localization;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Data;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels
{
    public partial class SettingsGeneralViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties
        [ObservableProperty]
        public partial ObservableCollection<ApplicationViewInfo> AvailableApplications { get; set; } = [];

        [ObservableProperty]
        public partial ICollectionView? Applications { get; set; }

        [ObservableProperty]
        public partial ApplicationName? DefaultApplicationSelectedName { get; set; }

        partial void OnDefaultApplicationSelectedNameChanged(ApplicationName? value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.General_DefaultApplicationViewName, value);
            }
        }

        [ObservableProperty]
        public partial ApplicationViewInfo? DefaultApplicationSelectedItem { get; set; }

        partial void OnDefaultApplicationSelectedItemChanged(ApplicationViewInfo? value)
        {
            if (value is not null && !IsLoading)
            {
                DefaultApplicationSelectedName = value?.Name;
            }
        }

        [ObservableProperty]
        public partial ICollectionView? ApplicationsVisible { get; set; }

        [ObservableProperty]
        public partial ApplicationViewInfo? VisibleApplicationSelectedItem { get; set; }

        partial void OnVisibleApplicationSelectedItemChanged(ApplicationViewInfo? value) => ValidateHideVisibleApplications();

        [ObservableProperty]
        public partial bool IsVisibleToHideApplicationEnabled { get; set; }

        [ObservableProperty]
        public partial ICollectionView? ApplicationsHidden { get; set; }

        [ObservableProperty]
        public partial ApplicationViewInfo? HiddenApplicationSelectedItem { get; set; }

        partial void OnHiddenApplicationSelectedItemChanged(ApplicationViewInfo? value) => ValidateHideVisibleApplications();

        [ObservableProperty]
        public partial bool IsHideToVisibleApplicationEnabled { get; set; }

        [ObservableProperty]
        public partial int BackgroundJobInterval { get; set; }

        partial void OnBackgroundJobIntervalChanged(int value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.General_BackgroundJobInterval, value);
            }
        }

        [ObservableProperty]
        public partial int HistoryListEntries { get; set; }

        partial void OnHistoryListEntriesChanged(int value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.General_HistoryListEntries, value);
            }
        }

        [ObservableProperty]
        public partial bool OverwriteCurrencySymbol { get; set; }

        partial void OnOverwriteCurrencySymbolChanged(bool oldValue, bool newValue)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.General_OverwriteCurrencySymbol, newValue);
                RestartRequired = oldValue != newValue;
            }
        }

        [ObservableProperty]
        public partial bool OverwriteNumberFormats { get; set; }

        partial void OnOverwriteNumberFormatsChanged(bool oldValue, bool newValue)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.General_OverwriteNumberFormats, newValue);
                RestartRequired = oldValue != newValue;
            }
        }

        [ObservableProperty]
        public partial string CurrencySymbol { get; set; }

        partial void OnCurrencySymbolChanged(string value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.General_CurrencySymbol, value);
            }
        }

        [ObservableProperty]
        public partial string OverwriteCultureCode { get; set; }
        partial void OnOverwriteCultureCodeChanged(string oldValue, string newValue)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.General_OverwriteCultureCode, newValue);
                RestartRequired = oldValue != newValue;
            }
        }

        [ObservableProperty]
        public partial bool RestartRequired { get; set; }

        [ObservableProperty]
        public partial double ExampleValue { get; set; } = 5;

        [ObservableProperty]
        public partial DateTime ExampleDateTime { get; set; } = DateTime.Now;

        [ObservableProperty]
        public partial CultureInfo CurrentCulture { get; set; } = LocalizationManager.GetInstance().Culture;

        [ObservableProperty]
        public partial CultureInfo SelectedCulture { get; set; } = LocalizationManager.GetInstance().Culture;

        partial void OnSelectedCultureChanged(CultureInfo value)
        {
            if (value is not null)
            {
                CurrencySymbol = value.NumberFormat.CurrencySymbol;
                OverwriteCultureCode = value.Name;
            }
        }

        #region Culture
        [ObservableProperty]
        public partial ObservableCollection<CultureInfo> Cultures { get; set; } = [];

        #endregion

        #region Thirdparty

        [ObservableProperty]
        public partial PrintServer DefaultPrinterServer { get; set; } = PrintServer.RepetierServerPro;

        partial void OnDefaultPrinterServerChanged(PrintServer value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.General_PrintServer, value);
            }
        }

        #endregion

        #endregion

        #region Constructor, LoadSettings
        public SettingsGeneralViewModel(IDialogCoordinator instance)
        {
            _dialogCoordinator = instance;
#if OpenSource
            IsLicenseValid = true;
#else
            IsLicenseValid = LicenseManager.LicensesIsValid;
            //LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
#endif
            Cultures = [with([.. CultureInfo.GetCultures(CultureTypes.AllCultures).Where(c => !c.IsNeutralCulture)])];
        }
        void General_ApplicationList_CollectionChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            ApplicationsVisible?.Refresh();
            ApplicationsHidden?.Refresh();
        }
        void InitApplicationList()
        {
            Applications = new CollectionViewSource { Source = AvailableApplications }.View;
            LogHelper.LogInfoThreadSave(logger, $"Application view created: {Applications.Cast<ApplicationViewInfo>()?.Count()}");
            ApplicationsVisible = new CollectionViewSource { Source = AvailableApplications }.View;
            //ApplicationsHidden = new CollectionViewSource { Source = AvailableApplications }.View;
            ApplicationsVisible.Filter = o =>
            {
                if (o is not ApplicationViewInfo info)
                    return false;

                return info.IsVisible;
            };
            LogHelper.LogInfoThreadSave(logger, $"Application view created: visible = {ApplicationsVisible.Cast<ApplicationViewInfo>()?.Count()}");

            ApplicationsHidden = new CollectionViewSource { Source = AvailableApplications }.View;
            ApplicationsHidden.Filter = o =>
            {
                if (o is not ApplicationViewInfo info)
                    return false;

                return !info.IsVisible;
            };
            LogHelper.LogInfoThreadSave(logger, $"Application view created: hidden = {ApplicationsHidden.Cast<ApplicationViewInfo>()?.Count()}");
            ValidateHideVisibleApplications();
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
                        ApplicationSettingsKey.General_ApplicationList,
                        ApplicationSettingsKey.General_DefaultApplicationViewName,
                        ApplicationSettingsKey.General_BackgroundJobInterval,
                        ApplicationSettingsKey.General_HistoryListEntries,
                        ApplicationSettingsKey.General_PrintServer,

                        ApplicationSettingsKey.General_OverwriteCurrencySymbol,
                        ApplicationSettingsKey.General_CurrencySymbol,

                        ApplicationSettingsKey.General_OverwriteCultureCode,
                        ApplicationSettingsKey.General_OverwriteNumberFormats,

                    ]);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            AvailableApplications = DatabaseHandler.GetSettingsObject<ObservableCollection<ApplicationViewInfo>>(settings, ApplicationSettingsKey.General_ApplicationList, new(ApplicationViewManager.GetList()));
                            LogHelper.LogInfoThreadSave(logger, $"ApplicationList.Count = {AvailableApplications?.Count}");
                            InitApplicationList();

                            AvailableApplications.CollectionChanged += General_ApplicationList_CollectionChanged;

                            DefaultApplicationSelectedName = DatabaseHandler.GetSettingsObject(settings, ApplicationSettingsKey.General_DefaultApplicationViewName, ApplicationName.Dashboard);
                            DefaultApplicationSelectedItem = AvailableApplications?.FirstOrDefault(app => app.Name == DefaultApplicationSelectedName);

                            BackgroundJobInterval = DatabaseHandler.GetSettingsObject<int>(settings, ApplicationSettingsKey.General_BackgroundJobInterval);
                            HistoryListEntries = DatabaseHandler.GetSettingsObject<int>(settings, ApplicationSettingsKey.General_HistoryListEntries);
                            DefaultPrinterServer = DatabaseHandler.GetSettingsObject<PrintServer>(settings, ApplicationSettingsKey.General_PrintServer);

                            OverwriteCurrencySymbol = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.General_OverwriteCurrencySymbol, false);
                            CurrencySymbol = DatabaseHandler.GetSettingsObject<string>(settings, ApplicationSettingsKey.General_CurrencySymbol);

                            OverwriteNumberFormats = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.General_OverwriteNumberFormats, false);
                            OverwriteCultureCode = DatabaseHandler.GetSettingsObject<string>(settings, ApplicationSettingsKey.General_OverwriteCultureCode, string.Empty);

                            if (!string.IsNullOrEmpty(OverwriteCultureCode))
                            {
                                SelectedCulture = Cultures.FirstOrDefault(ci => ci.Name == OverwriteCultureCode);
                            }

                            IsLoading = false;
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(SettingsGeneralViewModel));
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

        //public ICommand VisibleToHideApplicationCommand => new RelayCommand(p => VisibleToHideApplication());
        [RelayCommand]
        void VisibleToHideApplication()
        {
            int index = 0;
            bool newDefaultApplication = DefaultApplicationSelectedItem.Name == VisibleApplicationSelectedItem.Name;
            for (int i = 0; i < AvailableApplications.Count; i++)
            {
                if (AvailableApplications[i].Name != VisibleApplicationSelectedItem.Name)
                {
                    continue;
                }
                index = i;
                break;
            }

            // Remove and add will fire a collection changed event --> detected in MainWindow
            ApplicationViewInfo info = AvailableApplications[index];
            info.IsVisible = false;

            AvailableApplications.RemoveAt(index);
            AvailableApplications.Insert(index, info);

            if (newDefaultApplication)
            {
                DefaultApplicationSelectedItem = ApplicationsVisible.Cast<ApplicationViewInfo>().FirstOrDefault();
            }
            ValidateHideVisibleApplications();
        }

        //public ICommand HideToVisibleApplicationCommand => new RelayCommand(p => HideToVisibleApplication());
        [RelayCommand]
        void HideToVisibleApplication()
        {
            int index = 0;
            for (int i = 0; i < AvailableApplications?.Count; i++)
            {
                if (AvailableApplications[i].Name == HiddenApplicationSelectedItem.Name)
                {
                    index = i;
                    break;
                }
            }

            ApplicationViewInfo info = AvailableApplications[index];

            info.IsVisible = true;

            AvailableApplications.RemoveAt(index);
            AvailableApplications.Insert(index, info);

            ValidateHideVisibleApplications();
        }
        #endregion

        #region Methods
        void ValidateHideVisibleApplications()
        {
            IsVisibleToHideApplicationEnabled = ApplicationsVisible?.Cast<ApplicationViewInfo>().Count() > 1 && VisibleApplicationSelectedItem is not null;
            IsHideToVisibleApplicationEnabled = (ApplicationsHidden?.Cast<ApplicationViewInfo>().Any() ?? false) && HiddenApplicationSelectedItem is not null;

            DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.General_ApplicationList, AvailableApplications);
        }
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
