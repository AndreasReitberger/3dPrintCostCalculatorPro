using PrintCostCalculator3d.Models.Files;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using PrintCostCalculator3d.Views;
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels
{
    public class SettingsViewModel : ViewModelBase
    {
        #region Properties
        public ICollectionView SettingsViews { get; set; }

        string _search;
        public string Search
        {
            get => _search;
            set
            {
                if (value == _search)
                    return;

                _search = value;
                SettingsViews.Refresh();
                // Show note when there was nothing found
                SearchNothingFound = !SettingsViews.Cast<SettingsViewInfo>().Any();
                OnPropertyChanged();
            }
        }

        bool _searchNothingFound;
        public bool SearchNothingFound
        {
            get => _searchNothingFound;
            set
            {
                if (value == _searchNothingFound)
                    return;
                _searchNothingFound = value;
                OnPropertyChanged();
            }
        }

        UserControl _settingsContent;
        public UserControl SettingsContent
        {
            get => _settingsContent;
            set
            {
                if (Equals(value, _settingsContent))
                    return;
                _settingsContent = value;
                OnPropertyChanged();
            }
        }

        SettingsViewInfo _selectedSettingsView;
        public SettingsViewInfo SelectedSettingsView
        {
            get => _selectedSettingsView;
            set
            {
                if (value == _selectedSettingsView)
                    return;

                if (value != null)
                    ChangeSettingsContent(value);
                _selectedSettingsView = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Views
        SettingsGeneralView _settingsGerneralView;
        SettingsWindowView _settingsWindowView;
        SettingsAppearanceView _settingsApperanceView;
        SettingsLanguageView _settingsLanguageView;
        SettingsUpdateView _settingsUpdateView;
        SettingsSettingsView _settingsSettingsView;
        SettingsGlobalConfigurationView _settingsGlobalConfigurationView;
        SettingsCalculationView _settingsCalculationsView;
        SettingsPrintersView _settingsPrintersView;
        SettingsCustomersView _settingsCustomersView;
        //SettingsHotKeysView _settingsHotKeysView;
        //SettingsAutostartView _settingsAutostartView;
        SettingsRepetierServerView _settingsRepetier;
        SettingsOctoPrintView _settingsOctoPrint;
        SettingsSlicerView _settingsSlicer;
        SettingsExcelExporterView _settingsExporterExcel;
        SettingsPdfExporterView _settingsPdfExcel;
        SettingsGcodeParserView _settingsGcode;
        SettingsLicenseView _settingsLicense;
        SettingsEULAView _settingsEULA;
        SettingsEventLoggerView _settingsEventLogger;
        SettingsPrivacyPolicyView _settingsPrivacy;
        SettingsCompanyInfoView _settingsCompany;
        SettingsDatabaseView _settingsDatabase;
        SettingsFirebaseSyncDataView _settingsFirebaseData;

        #endregion

        #region Contructor, load settings
        public SettingsViewModel()
        { }
        public SettingsViewModel(ApplicationName applicationName)
        {
            IsLoading = true;
            LoadSettingsApplicationList();
            IsLoading = false;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            ChangeSettingsView(applicationName);
        }
        public SettingsViewModel(SettingsViewName settingsName)
        {
            IsLoading = true;
            LoadSettingsApplicationList();
            IsLoading = false;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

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
        public ICommand ClearSearchCommand => new RelayCommand(p => ClearSearchAction());

        void ClearSearchAction()
        {
            Search = string.Empty;
        }
        public ICommand OpenSettingsLocationCommand => new RelayCommand(p => OpenSettingsLocationAction());

        void OpenSettingsLocationAction()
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
        public void ChangeSettingsView(ApplicationName applicationName)
        {
            // Don't change the view, if the user has filtered the settings...
            if (!string.IsNullOrEmpty(Search))
                return;

            SelectedSettingsView = Enum.GetNames(typeof(SettingsViewName)).Contains(applicationName.ToString()) && ApplicationName.None.ToString() != applicationName.ToString()
                ? SettingsViews.SourceCollection.Cast<SettingsViewInfo>().FirstOrDefault(x => x.Name.ToString() == applicationName.ToString())
                : SettingsViews.SourceCollection.Cast<SettingsViewInfo>().FirstOrDefault(x => x.Name == SettingsViewName.General);
        }
        public void ChangeSettingsView(SettingsViewName settingsName)
        {
            // Don't change the view, if the user has filtered the settings...
            if (!string.IsNullOrEmpty(Search))
                return;

            SelectedSettingsView = Enum.GetNames(typeof(SettingsViewName)).Contains(settingsName.ToString())
                ? SettingsViews.SourceCollection.Cast<SettingsViewInfo>().FirstOrDefault(x => x.Name.ToString() == settingsName.ToString())
                : SettingsViews.SourceCollection.Cast<SettingsViewInfo>().FirstOrDefault(x => x.Name == SettingsViewName.General);
        }

        void ChangeSettingsContent(SettingsViewInfo settingsViewInfo)
        {
            switch (settingsViewInfo.Name)
            {
                case SettingsViewName.General:
                    if (_settingsGerneralView == null)
                        _settingsGerneralView = new();
                    Task.Run(async () => await _settingsGerneralView?.OnViewVisibleAsync());
                    SettingsContent = _settingsGerneralView;
                    break;

                case SettingsViewName.Window:
                    if (_settingsWindowView == null)
                        _settingsWindowView = new();
                    Task.Run(async () => await _settingsWindowView?.OnViewVisibleAsync());
                    SettingsContent = _settingsWindowView;
                    break;

                case SettingsViewName.Appearance:
                    if (_settingsApperanceView == null)
                        _settingsApperanceView = new();
                    Task.Run(async () => await _settingsApperanceView?.OnViewVisibleAsync());
                    SettingsContent = _settingsApperanceView;
                    break;

                case SettingsViewName.Language:
                    if (_settingsLanguageView == null)
                        _settingsLanguageView = new();
                    Task.Run(async () => await _settingsLanguageView?.OnViewVisibleAsync());
                    SettingsContent = _settingsLanguageView;
                    break;
                case SettingsViewName.Update:
                    if (_settingsUpdateView == null)
                        _settingsUpdateView = new();
                    Task.Run(async () => await _settingsUpdateView?.OnViewVisibleAsync());
                    SettingsContent = _settingsUpdateView;
                    break;
                case SettingsViewName.Settings:
                    if (_settingsSettingsView == null)
                        _settingsSettingsView = new();
                    //Task.Run(async () => await _settingsSettingsView?.OnViewVisibleAsync());
                    SettingsContent = _settingsSettingsView;
                    break;
                case SettingsViewName.GlobalConfiguration:
                    if (_settingsGlobalConfigurationView == null)
                        _settingsGlobalConfigurationView = new();
                    Task.Run(async () => await _settingsGlobalConfigurationView?.OnViewVisibleAsync());
                    SettingsContent = _settingsGlobalConfigurationView;
                    break;
                case SettingsViewName.Calculation:
                    if (_settingsCalculationsView == null)
                        _settingsCalculationsView = new();
                    Task.Run(async () => await _settingsCalculationsView?.OnViewVisibleAsync());
                    SettingsContent = _settingsCalculationsView;
                    break;
                case SettingsViewName.Printer:
                    if (_settingsPrintersView == null)
                        _settingsPrintersView = new();
                    Task.Run(async () => await _settingsPrintersView.OnViewVisibleAsync());
                    SettingsContent = _settingsPrintersView;
                    break;
                case SettingsViewName.Customer:
                    if (_settingsCustomersView == null)
                        _settingsCustomersView = new();
                    Task.Run(async () => await _settingsCustomersView.OnViewVisibleAsync());
                    SettingsContent = _settingsCustomersView;
                    break;
                case SettingsViewName.Repetier:
                    if (_settingsRepetier == null)
                        _settingsRepetier = new();
                    Task.Run(async () => await _settingsRepetier.OnViewVisibleAsync());
                    SettingsContent = _settingsRepetier;
                    break;
                case SettingsViewName.OctoPrint:
                    if (_settingsOctoPrint == null)
                        _settingsOctoPrint = new();
                    Task.Run(async () => await _settingsOctoPrint.OnViewVisibleAsync());
                    SettingsContent = _settingsOctoPrint;
                    break;
                case SettingsViewName.Slicer:
                    if (_settingsSlicer == null)
                        _settingsSlicer = new();
                    Task.Run(async () => await _settingsSlicer.OnViewVisibleAsync());
                    SettingsContent = _settingsSlicer;
                    break;
                case SettingsViewName.Gcode:
                    if (_settingsGcode == null)
                        _settingsGcode = new();
                    Task.Run(async () => await _settingsGcode.OnViewVisibleAsync());
                    SettingsContent = _settingsGcode;
                    break;
                case SettingsViewName.ExcelExporter:
                    if (_settingsExporterExcel == null)
                        _settingsExporterExcel = new();
                    Task.Run(async () => await _settingsExporterExcel.OnViewVisibleAsync());
                    SettingsContent = _settingsExporterExcel;
                    break;
                case SettingsViewName.PdfExporter:
                    if (_settingsPdfExcel == null)
                        _settingsPdfExcel = new();
                    Task.Run(async () => await _settingsPdfExcel.OnViewVisibleAsync());
                    SettingsContent = _settingsPdfExcel;
                    break;
                case SettingsViewName.License:
                    if (_settingsLicense == null)
                        _settingsLicense = new();
                    Task.Run(async () => await _settingsLicense.OnViewVisibleAsync());
                    SettingsContent = _settingsLicense;
                    break;
                case SettingsViewName.EULA:
                    if (_settingsEULA == null)
                        _settingsEULA = new();
                    Task.Run(async () => await _settingsEULA.OnViewVisibleAsync());
                    SettingsContent = _settingsEULA;
                    break;
                case SettingsViewName.EventLogger:
                    if (_settingsEventLogger == null)
                        _settingsEventLogger = new();
                    Task.Run(async () => await _settingsEventLogger.OnViewVisibleAsync());
                    SettingsContent = _settingsEventLogger;
                    break;
                case SettingsViewName.PrivacyPolicy:
                    if (_settingsPrivacy == null)
                        _settingsPrivacy = new();
                    //Task.Run(async () => await _settingsPrivacy.OnViewVisibleAsync());
                    SettingsContent = _settingsPrivacy;
                    break;
                case SettingsViewName.Company:
                    if (_settingsCompany == null)
                        _settingsCompany = new();
                    Task.Run(async () => await _settingsCompany.OnViewVisibleAsync());
                    SettingsContent = _settingsCompany;
                    break;
                case SettingsViewName.Database:
                    if (_settingsDatabase == null)
                        _settingsDatabase = new();
                    Task.Run(async () => await _settingsDatabase.OnViewVisibleAsync());
                    SettingsContent = _settingsDatabase;
                    break;
                case SettingsViewName.FirebaseData:
                    if (_settingsFirebaseData == null)
                        _settingsFirebaseData = new();
                    Task.Run(async () => await _settingsFirebaseData.OnViewVisibleAsync());
                    SettingsContent = _settingsFirebaseData;
                    break;
                default:
                    throw new ArgumentOutOfRangeException($"Settings item '{settingsViewInfo.Name} not found!");
                    //break;

            }
        }
        #endregion

        #region Methods
        public void OnViewVisible()
        {

        }

        public void OnViewHide()
        {

        }
        #endregion

    }
}
