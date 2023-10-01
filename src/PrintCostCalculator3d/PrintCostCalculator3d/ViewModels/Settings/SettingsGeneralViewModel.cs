using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Applications;
using PrintCostCalculator3d.Models.Database;
using PrintCostCalculator3d.Models.Dispatch;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using System;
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
    class SettingsGeneralViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties
        ObservableCollection<ApplicationViewInfo> _availableApplications = new();
        public ObservableCollection<ApplicationViewInfo> AvailableApplications
        {
            get => _availableApplications;
            set
            {
                if (value == _availableApplications)
                    return;
                _availableApplications = value;
                OnPropertyChanged();
            }
        }

        public ICollectionView Applications { get; set; }

        ApplicationName _defaultApplicationSelectedName;
        public ApplicationName DefaultApplicationSelectedName
        {
            get => _defaultApplicationSelectedName;
            set
            {
                if (value == _defaultApplicationSelectedName)
                    return;

                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.General_DefaultApplicationViewName, value);
                }
                _defaultApplicationSelectedName = value;
                OnPropertyChanged();
            }
        }

        ApplicationViewInfo _defaultApplicationSelectedItem;
        public ApplicationViewInfo DefaultApplicationSelectedItem
        {
            get => _defaultApplicationSelectedItem;
            set
            {
                if (value == _defaultApplicationSelectedItem)
                    return;

                if (value != null && !IsLoading)
                {
                    DefaultApplicationSelectedName = value.Name;
                }
                _defaultApplicationSelectedItem = value;
                OnPropertyChanged();
            }
        }

        ICollectionView _applicationsVisible;
        public ICollectionView ApplicationsVisible
        {
            get => _applicationsVisible;
            set
            {
                if (_applicationsVisible == value) return;
                _applicationsVisible = value;
                OnPropertyChanged();
            }
        }

        ApplicationViewInfo _visibleApplicationSelectedItem;
        public ApplicationViewInfo VisibleApplicationSelectedItem
        {
            get => _visibleApplicationSelectedItem;
            set
            {
                if (value == _visibleApplicationSelectedItem)
                    return;

                _visibleApplicationSelectedItem = value;
                ValidateHideVisibleApplications();
                OnPropertyChanged();
            }
        }

        bool _isVisibleToHideApplicationEnabled;
        public bool IsVisibleToHideApplicationEnabled
        {
            get => _isVisibleToHideApplicationEnabled;
            set
            {
                if (value == _isVisibleToHideApplicationEnabled)
                    return;
                _isVisibleToHideApplicationEnabled = value;
                OnPropertyChanged();
            }
        }

        ICollectionView _applicationsHidden;
        public ICollectionView ApplicationsHidden
        {
            get => _applicationsHidden;
            set
            {
                if (_applicationsHidden == value) return;
                _applicationsHidden = value;
                OnPropertyChanged();
            }
        }

        ApplicationViewInfo _hiddenApplicationSelectedItem;
        public ApplicationViewInfo HiddenApplicationSelectedItem
        {
            get => _hiddenApplicationSelectedItem;
            set
            {
                if (value == _hiddenApplicationSelectedItem)
                    return;

                _hiddenApplicationSelectedItem = value;
                ValidateHideVisibleApplications();
                OnPropertyChanged();
            }
        }

        bool _isHideToVisibleApplicationEnabled;
        public bool IsHideToVisibleApplicationEnabled
        {
            get => _isHideToVisibleApplicationEnabled;
            set
            {
                if (value == _isHideToVisibleApplicationEnabled)
                    return;

                _isHideToVisibleApplicationEnabled = value;
                OnPropertyChanged();
            }
        }

        int _backgroundJobInterval;
        public int BackgroundJobInterval
        {
            get => _backgroundJobInterval;
            set
            {
                if (value == _backgroundJobInterval)
                    return;

                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.General_BackgroundJobInterval, value);
                }
                _backgroundJobInterval = value;
                OnPropertyChanged();
            }
        }

        int _historyListEntries;
        public int HistoryListEntries
        {
            get => _historyListEntries;
            set
            {
                if (value == _historyListEntries)
                    return;

                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.General_HistoryListEntries, value);
                }
                _historyListEntries = value;
                OnPropertyChanged();
            }
        }

        bool _overwriteCurrencySymbol;
        public bool OverwriteCurrencySymbol
        {
            get => _overwriteCurrencySymbol;
            set
            {
                if (value == _overwriteCurrencySymbol)
                    return;

                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.General_OverwriteCurrencySymbol, value);
                    RestartRequired = (value != _overwriteCurrencySymbol);
                }

                _overwriteCurrencySymbol = value;
                OnPropertyChanged();
            }
        }

        bool _overwriteNumberFormats;
        public bool OverwriteNumberFormats
        {
            get => _overwriteNumberFormats;
            set
            {
                if (value == _overwriteNumberFormats)
                    return;

                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.General_OverwriteNumberFormats, value);
                    RestartRequired = (value != _overwriteNumberFormats);
                }
                _overwriteNumberFormats = value;
                OnPropertyChanged();
            }
        }

        string _CurrencySymbol;
        public string CurrencySymbol
        {
            get => _CurrencySymbol;
            set
            {
                if (value == _CurrencySymbol)
                    return;

                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.General_CurrencySymbol, value);
                }
                _CurrencySymbol = value;
                OnPropertyChanged();
            }
        }

        string _OverwriteCultureCode;
        public string OverwriteCultureCode
        {
            get => _OverwriteCultureCode;
            set
            {
                if (value == _OverwriteCultureCode)
                    return;

                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.General_OverwriteCultureCode, value);
                    RestartRequired = (value != _OverwriteCultureCode);
                }
                _OverwriteCultureCode = value;
                OnPropertyChanged();
            }
        }

        bool _restartRequired;
        public bool RestartRequired
        {
            get => _restartRequired;
            set
            {
                if (value == _restartRequired)
                    return;
                _restartRequired = value;
                OnPropertyChanged();
            }
        }


        double _exampleValue = 5;
        public double ExampleValue
        {
            get => _exampleValue;
            set
            {
                if (value == _exampleValue)
                    return;

                _exampleValue = value;
                OnPropertyChanged();
            }
        }

        DateTime _exampleDateTime = DateTime.Now;
        public DateTime ExampleDateTime
        {
            get => _exampleDateTime;
            set
            {
                if (value == _exampleDateTime)
                    return;

                _exampleDateTime = value;
                OnPropertyChanged();
            }
        }

        CultureInfo _currentCulture = LocalizationManager.GetInstance().Culture;
        public CultureInfo CurrentCulture
        {
            get => _currentCulture;
            set
            {
                if (value == _currentCulture)
                    return;

                _currentCulture = value;
                OnPropertyChanged();
            }
        }

        CultureInfo _selectedCulture = LocalizationManager.GetInstance().Culture;
        public CultureInfo SelectedCulture
        {
            get => _selectedCulture;
            set
            {
                if (value == _selectedCulture)
                    return;

                _selectedCulture = value;
                if (_selectedCulture != null)
                {
                    CurrencySymbol = _selectedCulture.NumberFormat.CurrencySymbol;
                    OverwriteCultureCode = SelectedCulture.Name;
                }
                OnPropertyChanged();
            }
        }

        #region Culture
        ObservableCollection<CultureInfo> _cultures = new();
        public ObservableCollection<CultureInfo> Cultures
        {
            get => _cultures;
            set
            {
                if (_cultures == value) return;
                _cultures = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Thirdparty
        PrintServer _defaultPrintServer = PrintServer.RepetierServerPro;
        public PrintServer DefaultPrinterServer
        {
            get => _defaultPrintServer;
            set
            {
                if (_defaultPrintServer == value) return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.General_PrintServer, value);
                }
                _defaultPrintServer = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #endregion

        #region Constructor, LoadSettings
        public SettingsGeneralViewModel(IDialogCoordinator instance)
        {
            _dialogCoordinator = instance;
            Cultures = new ObservableCollection<CultureInfo>(CultureInfo.GetCultures(CultureTypes.AllCultures).Where(c => !c.IsNeutralCulture).ToList());
        }
        void General_ApplicationList_CollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            ApplicationsVisible.Refresh();
            ApplicationsHidden.Refresh();
        }
        void InitApplicationList()
        {
            Applications = new CollectionViewSource { Source = AvailableApplications }.View;
            LogHelper.LogInfoThreadSave(logger, $"Application view created: {Applications.Cast<ApplicationViewInfo>()?.Count()}");
            ApplicationsVisible = new CollectionViewSource { Source = AvailableApplications }.View;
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
        public ICommand LoadDatabaseSettingsCommand => new RelayCommand(async (p) => await LoadDatabaseSettingsAction());
        async Task LoadDatabaseSettingsAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++ );
                await Task.Run(async () =>
                {
                    Dictionary<ApplicationSettingsKey, object> settings = await DatabaseHandler.Instance.GetSettingsDictionaryAsync(new()
                    {
                        ApplicationSettingsKey.General_ApplicationList,
                        ApplicationSettingsKey.General_DefaultApplicationViewName,
                        ApplicationSettingsKey.General_BackgroundJobInterval,
                        ApplicationSettingsKey.General_HistoryListEntries,
                        ApplicationSettingsKey.General_PrintServer,

                        ApplicationSettingsKey.General_OverwriteCurrencySymbol,
                        ApplicationSettingsKey.General_CurrencySymbol,

                        ApplicationSettingsKey.General_OverwriteCultureCode,
                        ApplicationSettingsKey.General_OverwriteNumberFormats,

                    });

                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            AvailableApplications = DatabaseHandler.Instance.GetSettingsObject<ObservableCollection<ApplicationViewInfo>>(settings, ApplicationSettingsKey.General_ApplicationList, new(ApplicationViewManager.GetList()));
                            LogHelper.LogInfoThreadSave(logger, $"ApplicationList.Count = {AvailableApplications?.Count}");
                            InitApplicationList();

                            AvailableApplications.CollectionChanged += General_ApplicationList_CollectionChanged;

                            DefaultApplicationSelectedName = DatabaseHandler.Instance.GetSettingsObject(settings, ApplicationSettingsKey.General_DefaultApplicationViewName, ApplicationName.Dashboard);
                            DefaultApplicationSelectedItem = AvailableApplications?.FirstOrDefault(app => app.Name == DefaultApplicationSelectedName);

                            BackgroundJobInterval = DatabaseHandler.Instance.GetSettingsObject<int>(settings, ApplicationSettingsKey.General_BackgroundJobInterval);
                            HistoryListEntries = DatabaseHandler.Instance.GetSettingsObject<int>(settings, ApplicationSettingsKey.General_HistoryListEntries);
                            DefaultPrinterServer = DatabaseHandler.Instance.GetSettingsObject<PrintServer>(settings, ApplicationSettingsKey.General_PrintServer);

                            OverwriteCurrencySymbol = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.General_OverwriteCurrencySymbol, false);
                            CurrencySymbol = DatabaseHandler.Instance.GetSettingsObject<string>(settings, ApplicationSettingsKey.General_CurrencySymbol);

                            OverwriteNumberFormats = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.General_OverwriteNumberFormats, false);
                            OverwriteCultureCode = DatabaseHandler.Instance.GetSettingsObject<string>(settings, ApplicationSettingsKey.General_OverwriteCultureCode, string.Empty);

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
                        }
                    });
                });
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                _ = await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogExceptionHeadline,
                    string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                    );
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter-- );
        }

        #endregion

        public ICommand VisibleToHideApplicationCommand => new RelayCommand(p => VisibleToHideApplicationAction());
        void VisibleToHideApplicationAction()
        {
            int index = 0;
            bool newDefaultApplication = DefaultApplicationSelectedItem.Name == VisibleApplicationSelectedItem.Name;

            /*
            AvailableApplications = DatabaseHandler.Instance.
                GetSettingsObject<ObservableCollection<ApplicationViewInfo>>(ApplicationSettingsKey.General_ApplicationList, new());
            AvailableApplications.CollectionChanged += General_ApplicationList_CollectionChanged;
            */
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

            //DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.General_ApplicationList, AvailableApplications);
            /*
            AvailableApplications = DatabaseHandler.Instance.
                GetSettingsObject<ObservableCollection<ApplicationViewInfo>>(ApplicationSettingsKey.General_ApplicationList, new());
            */
            //ApplicationsVisible?.Refresh();
            //ApplicationsHidden?.Refresh();

            if (newDefaultApplication)
            {
                DefaultApplicationSelectedItem = ApplicationsVisible.Cast<ApplicationViewInfo>().FirstOrDefault();
            }
            ValidateHideVisibleApplications();
        }

        public ICommand HideToVisibleApplicationCommand => new RelayCommand(p => HideToVisibleApplicationAction());
        void HideToVisibleApplicationAction()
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
            IsVisibleToHideApplicationEnabled = ApplicationsVisible.Cast<ApplicationViewInfo>().Count() > 1 && VisibleApplicationSelectedItem != null;
            IsHideToVisibleApplicationEnabled = ApplicationsHidden.Cast<ApplicationViewInfo>().Any() && HiddenApplicationSelectedItem != null;

            DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.General_ApplicationList, AvailableApplications);
        }
        #endregion


        #region Lifecycle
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
