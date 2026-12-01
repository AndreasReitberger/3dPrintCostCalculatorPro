using CommunityToolkit.Mvvm.Input;
using PrintCostCalculator3d.Models.Files;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Views;
using System.ComponentModel;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels
{
    public partial class SettingsViewModel : ViewModelBase
    {
        #region Properties

        [ObservableProperty]
        public partial ICollectionView? SettingsViews { get; set; }

        [ObservableProperty]
        public partial string Search { get; set; } = string.Empty;
        partial void OnSearchChanged(string value)
        {
            SettingsViews?.Refresh();
            // Show note when there was nothing found
            SearchNothingFound = !SettingsViews?.Cast<SettingsViewInfo>().Any() ?? true;
        }

        [ObservableProperty]
        public partial bool SearchNothingFound { get; set; }

        [ObservableProperty]
        public partial UserControl? SettingsContent { get; set; }

        [ObservableProperty]
        public partial SettingsViewInfo? SelectedSettingsView { get; set; }
        partial void OnSelectedSettingsViewChanged(SettingsViewInfo? value)
        {
            if (value is not null)
                ChangeSettingsContent(value);
        }

        #endregion

        #region Views
        SettingsGeneralView? _settingsGerneralView;
        SettingsWindowView? _settingsWindowView;
        SettingsAppearanceView? _settingsApperanceView;
        SettingsLanguageView? _settingsLanguageView;
        SettingsUpdateView? _settingsUpdateView;
        SettingsSettingsView? _settingsSettingsView;
        SettingsGlobalConfigurationView? _settingsGlobalConfigurationView;
        SettingsCalculationView? _settingsCalculationsView;
        SettingsPrintersView? _settingsPrintersView;
        SettingsCustomersView? _settingsCustomersView;
        SettingsRepetierServerView? _settingsRepetier;
        SettingsOctoPrintView? _settingsOctoPrint;
        SettingsSlicerView? _settingsSlicer;
        SettingsExcelExporterView? _settingsExporterExcel;
        SettingsPdfExporterView? _settingsPdfExcel;
        SettingsGcodeParserView? _settingsGcode;
        SettingsLicenseView? _settingsLicense;
        SettingsEULAView? _settingsEULA;
        SettingsEventLoggerView? _settingsEventLogger;
        SettingsPrivacyPolicyView? _settingsPrivacy;
        SettingsCompanyInfoView? _settingsCompany;
        SettingsDatabaseView? _settingsDatabase;
        SettingsFirebaseSyncDataView? _settingsFirebaseData;

        #endregion

        #region Contructor, load settings
        public SettingsViewModel()
        { }
        public SettingsViewModel(ApplicationName? applicationName)
        {
            IsLoading = true;
            LoadSettingsApplicationList();
            IsLoading = false;
#if OpenSource
            IsLicenseValid = true;
#else
            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
#endif
            ChangeSettingsView(applicationName);
        }
        public SettingsViewModel(SettingsViewName? settingsName)
        {
            IsLoading = true;
            LoadSettingsApplicationList();
            IsLoading = false;
#if OpenSource
            IsLicenseValid = true;
#else
            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
#endif
            ChangeSettingsView(settingsName);
        }

        void LoadSettingsApplicationList()
        {
            SettingsViews = new CollectionViewSource { Source = SettingsViewManager.List }.View;
            SettingsViews.GroupDescriptions.Add(new PropertyGroupDescription(nameof(SettingsViewInfo.TranslatedGroup)));
            SettingsViews.SortDescriptions.Add(new SortDescription(nameof(SettingsViewInfo.Name), ListSortDirection.Ascending));
            SettingsViews.Filter = o =>
            {
                if (string.IsNullOrEmpty(Search))
                    return true;

                if (o is not SettingsViewInfo info)
                    return false;

                Regex regex = new(@" |-");
                string search = regex.Replace(Search, "");
                // Search by TranslatedName and Name
                return
                    regex.Replace(info.TranslatedName, "").IndexOf(search, StringComparison.OrdinalIgnoreCase) > -1
                    || (regex.Replace(info.Name.ToString(), "").IndexOf(search, StringComparison.OrdinalIgnoreCase) > -1);
            };
        }
        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object? sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
        }
        #endregion

        #region ICommands & Actions
        //public ICommand ClearSearchCommand => new RelayCommand(p => ClearSearch());

        [RelayCommand]
        void ClearSearch()
        {
            Search = string.Empty;
        }
        //public ICommand OpenSettingsLocationCommand => new RelayCommand(p => OpenSettingsLocation());

        [RelayCommand]
        void OpenSettingsLocation()
        {
            try
            {
                FileManager.OpenFileOrParentFolder(SettingsManager.GetSettingsLocation(), openFolder: true);
                LogHelper.LogInfoFormatThreadSave(logger, Strings.EventOpenUri, SettingsManager.GetSettingsLocation());
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        #endregion

        #region Methods
        public void ChangeSettingsView(ApplicationName? applicationName)
        {
            // Don't change the view, if the user has filtered the settings...
            if (!string.IsNullOrEmpty(Search))
                return;

            SelectedSettingsView = Enum.GetNames(typeof(SettingsViewName)).Contains(applicationName.ToString()) && ApplicationName.None.ToString() != applicationName.ToString()
                ? SettingsViews?.SourceCollection.Cast<SettingsViewInfo>().FirstOrDefault(x => x.Name.ToString() == applicationName.ToString())
                : SettingsViews?.SourceCollection.Cast<SettingsViewInfo>().FirstOrDefault(x => x.Name == SettingsViewName.General);
        }
        public void ChangeSettingsView(SettingsViewName? settingsName)
        {
            // Don't change the view, if the user has filtered the settings...
            if (!string.IsNullOrEmpty(Search))
                return;

            SelectedSettingsView = Enum.GetNames(typeof(SettingsViewName)).Contains(settingsName.ToString())
                ? SettingsViews?.SourceCollection.Cast<SettingsViewInfo>().FirstOrDefault(x => x.Name.ToString() == settingsName.ToString())
                : SettingsViews?.SourceCollection.Cast<SettingsViewInfo>().FirstOrDefault(x => x.Name == SettingsViewName.General);
        }

        void ChangeSettingsContent(SettingsViewInfo settingsViewInfo)
        {
            switch (settingsViewInfo.Name)
            {
                case SettingsViewName.General:
                    _settingsGerneralView ??= new();
                    Task.Run(async () => await _settingsGerneralView.OnViewVisibleAsync());
                    SettingsContent = _settingsGerneralView;
                    break;

                case SettingsViewName.Window:
                    _settingsWindowView ??= new();
                    Task.Run(async () => await _settingsWindowView.OnViewVisibleAsync());
                    SettingsContent = _settingsWindowView;
                    break;

                case SettingsViewName.Appearance:
                    _settingsApperanceView ??= new();
                    Task.Run(async () => await _settingsApperanceView.OnViewVisibleAsync());
                    SettingsContent = _settingsApperanceView;
                    break;

                case SettingsViewName.Language:
                    _settingsLanguageView ??= new();
                    Task.Run(async () => await _settingsLanguageView.OnViewVisibleAsync());
                    SettingsContent = _settingsLanguageView;
                    break;
                case SettingsViewName.Update:
                    _settingsUpdateView ??= new();
                    Task.Run(async () => await _settingsUpdateView.OnViewVisibleAsync());
                    SettingsContent = _settingsUpdateView;
                    break;
                case SettingsViewName.Settings:
                    _settingsSettingsView ??= new();
                    //Task.Run(async () => await _settingsSettingsView?.OnViewVisibleAsync());
                    SettingsContent = _settingsSettingsView;
                    break;
                case SettingsViewName.GlobalConfiguration:
                    _settingsGlobalConfigurationView ??= new();
                    Task.Run(async () => await _settingsGlobalConfigurationView.OnViewVisibleAsync());
                    SettingsContent = _settingsGlobalConfigurationView;
                    break;
                case SettingsViewName.Calculation:
                    _settingsCalculationsView ??= new();
                    Task.Run(async () => await _settingsCalculationsView.OnViewVisibleAsync());
                    SettingsContent = _settingsCalculationsView;
                    break;
                case SettingsViewName.Printer:
                    _settingsPrintersView ??= new();
                    Task.Run(async () => await _settingsPrintersView.OnViewVisibleAsync());
                    SettingsContent = _settingsPrintersView;
                    break;
                case SettingsViewName.Customer:
                    _settingsCustomersView ??= new();
                    Task.Run(async () => await _settingsCustomersView.OnViewVisibleAsync());
                    SettingsContent = _settingsCustomersView;
                    break;
                case SettingsViewName.Repetier:
                    _settingsRepetier ??= new();
                    Task.Run(async () => await _settingsRepetier.OnViewVisibleAsync());
                    SettingsContent = _settingsRepetier;
                    break;
                case SettingsViewName.OctoPrint:
                    _settingsOctoPrint ??= new();
                    Task.Run(async () => await _settingsOctoPrint.OnViewVisibleAsync());
                    SettingsContent = _settingsOctoPrint;
                    break;
                case SettingsViewName.Slicer:
                    _settingsSlicer ??= new();
                    Task.Run(async () => await _settingsSlicer.OnViewVisibleAsync());
                    SettingsContent = _settingsSlicer;
                    break;
                case SettingsViewName.Gcode:
                    _settingsGcode ??= new();
                    Task.Run(async () => await _settingsGcode.OnViewVisibleAsync());
                    SettingsContent = _settingsGcode;
                    break;
                case SettingsViewName.ExcelExporter:
                    _settingsExporterExcel ??= new();
                    Task.Run(async () => await _settingsExporterExcel.OnViewVisibleAsync());
                    SettingsContent = _settingsExporterExcel;
                    break;
                case SettingsViewName.PdfExporter:
                    _settingsPdfExcel ??= new();
                    Task.Run(async () => await _settingsPdfExcel.OnViewVisibleAsync());
                    SettingsContent = _settingsPdfExcel;
                    break;
                case SettingsViewName.License:
                    _settingsLicense ??= new();
                    Task.Run(async () => await _settingsLicense.OnViewVisibleAsync());
                    SettingsContent = _settingsLicense;
                    break;
                case SettingsViewName.EULA:
                    _settingsEULA ??= new();
                    Task.Run(async () => await _settingsEULA.OnViewVisibleAsync());
                    SettingsContent = _settingsEULA;
                    break;
                case SettingsViewName.EventLogger:
                    _settingsEventLogger ??= new();
                    Task.Run(async () => await _settingsEventLogger.OnViewVisibleAsync());
                    SettingsContent = _settingsEventLogger;
                    break;
                case SettingsViewName.PrivacyPolicy:
                    _settingsPrivacy ??= new();
                    //Task.Run(async () => await _settingsPrivacy.OnViewVisibleAsync());
                    SettingsContent = _settingsPrivacy;
                    break;
                case SettingsViewName.Company:
                    _settingsCompany ??= new();
                    Task.Run(async () => await _settingsCompany.OnViewVisibleAsync());
                    SettingsContent = _settingsCompany;
                    break;
                case SettingsViewName.Database:
                    _settingsDatabase ??= new();
                    Task.Run(async () => await _settingsDatabase.OnViewVisibleAsync());
                    SettingsContent = _settingsDatabase;
                    break;
                case SettingsViewName.FirebaseData:
                    _settingsFirebaseData ??= new();
                    Task.Run(async () => await _settingsFirebaseData.OnViewVisibleAsync());
                    SettingsContent = _settingsFirebaseData;
                    break;
                default:
                    throw new ArgumentOutOfRangeException($"Settings item '{settingsViewInfo.Name} not found!");
                    //break;

            }
        }
        #endregion

        #region LifeCycle
        public void OnViewVisible()
        {

        }

        public void OnViewHide()
        {

        }
        #endregion

    }
}
