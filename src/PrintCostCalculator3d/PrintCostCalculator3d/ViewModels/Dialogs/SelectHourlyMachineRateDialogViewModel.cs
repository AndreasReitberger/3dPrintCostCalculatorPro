using AndreasReitberger.Print3d.SQLite;
using MahApps.Metro.Controls.Dialogs;
using MahApps.Metro.IconPacks;
using PrintCostCalculator3d.Models.Database;
using PrintCostCalculator3d.Models.Dispatch;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using PrintCostCalculator3d.Views.Dialogs;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using EventManager = PrintCostCalculator3d.Models.EventLogger.EventManager;
//using DatabaseHandler = PrintCostCalculator3d.Models.Database.DatabaseHandler;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public class SelectHourlyMachineRateDialogViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties
        MachineHourRateViewInfo _machineView;
        public MachineHourRateViewInfo MachineView
        {
            get => _machineView;
            set
            {
                if (_machineView != value)
                {
                    _machineView = value;
                    OnPropertyChanged(nameof(MachineView));
                }
            }
        }

        ICollectionView _mhrViews;
        public ICollectionView MHRViews
        {
            get => _mhrViews;
            set
            {
                if (_mhrViews != value)
                {
                    _mhrViews = value;
                    OnPropertyChanged(nameof(MHRViews));
                }
            }
        }

        #endregion

        #region Settings
        ObservableCollection<HourlyMachineRate> _hourlyMachineRates = new();
        public ObservableCollection<HourlyMachineRate> HourlyMachineRates
        {
            get => _hourlyMachineRates;
            set
            {
                if (_hourlyMachineRates == value) return;
                _hourlyMachineRates = value;
            }
        }
        #endregion

        #region Search
        string _searchMachineRate = string.Empty;
        public string SearchMachineRate
        {
            get => _searchMachineRate;
            set
            {
                if (_searchMachineRate != value)
                {
                    _searchMachineRate = value;

                    MHRViews.Refresh();

                    ICollectionView view = CollectionViewSource.GetDefaultView(MHRViews);
                    IEqualityComparer<String> comparer = StringComparer.InvariantCultureIgnoreCase;
                    view.Filter = o =>
                    {
                        MachineHourRateViewInfo p = o as MachineHourRateViewInfo;
                        string[] patterns = _searchMachineRate.ToLower().Split(new string[] { " " }, StringSplitOptions.RemoveEmptyEntries);
                        if (patterns.Length == 1 || patterns.Length == 0)
                            return p.Name.ToLower().Contains(_searchMachineRate.ToLower());
                        else
                        {
                            return patterns.Any(p.Name.ToLower().Contains) || patterns.Any(p.MachineHourRate.Name.ToLower().Contains);
                        }
                    };
                    OnPropertyChanged();
                }
            }
        }
        #endregion

        #region Constructor, LoadSettings
        public SelectHourlyMachineRateDialogViewModel(
            Action<SelectHourlyMachineRateDialogViewModel> saveCommand,
            Action<SelectHourlyMachineRateDialogViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator
            )
        {
            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));
            _dialogCoordinator = dialogCoordinator;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            Task.Run(async () => await OnDialogVisibleAsync());
            LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventViewInitFormated, this.GetType().Name));
        }
        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
        }
        #endregion

        #region Methods
        void CreateViewInfos()
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                Canvas c = new();
                c.Children.Add(new PackIconMaterial { Kind = PackIconMaterialKind.CalculatorVariant });
                MHRViews = new CollectionViewSource
                {
                    Source = (HourlyMachineRates.Select(mhr => new MachineHourRateViewInfo()
                    {
                        Name = mhr.Name,
                        MachineHourRate = mhr,
                        Icon = c,
                        Group = MachineHourRateViewManager.Group.MISC,
                    })).ToList()
                }.View;
                MHRViews.SortDescriptions.Add(new SortDescription(nameof(MachineHourRateViewManager.Group), ListSortDirection.Ascending));
                MHRViews.GroupDescriptions.Add(new PropertyGroupDescription(nameof(MachineHourRateViewManager.Group)));
            });
        }

        #endregion

        #region Commands & Actions
        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }


        #region Database

        public ICommand LoadDatabaseSettingsCommand => new RelayCommand(async (p) => await LoadDatabaseSettingsAction());
        async Task LoadDatabaseSettingsAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                List<Task> tasks = new()
                {
                    LoadHourlyMachineRatesAction(),
                };
                await Task.WhenAll(tasks);
                LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(SelectHourlyMachineRateDialogViewModel));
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

        public ICommand LoadHourlyMachineRatesCommand => new RelayCommand(async (p) => await LoadHourlyMachineRatesAction());
        async Task LoadHourlyMachineRatesAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                await Task.Run(async () =>
                {
                    List<HourlyMachineRate> hourlyMachineRates = await DatabaseHandler.Instance.GetHourlyMachineRatesWithChildrenAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        HourlyMachineRates = new ObservableCollection<HourlyMachineRate>(hourlyMachineRates) ?? new();
                        CreateViewInfos();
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

        #region Template Commands
        public ICommand EditMHRCommand => new RelayCommand(async (p) => await EditHourlyMachineRateAction(p));
        async Task EditHourlyMachineRateAction(object mhr)
        {
            try
            {
                if (mhr is not HourlyMachineRate selectedHourlyMachineRate)
                {
                    return;
                }
                CustomDialog _dialog = new() { Title = Strings.EditMHR };
                NewHourlyMachineRateViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);

                    HourlyMachineRate hourlyMachineRate = InstanceConverter.GetMachineHourRateFromInstance(instance);
                    await DatabaseHandler.Instance.SetHourlyMachineRateWithChildrenAsync(hourlyMachineRate);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventEditedItemFormated, selectedHourlyMachineRate?.Name, hourlyMachineRate?.Name));

                    // Refresh list
                    await Task.Run(async () => await LoadHourlyMachineRatesAction());
                }, instance =>
                {
                    _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                _dialogCoordinator,
                selectedHourlyMachineRate
                );

                _dialog.Content = new NewHourlyMachineRateDialogView()
                {
                    DataContext = newViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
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
        }

        public ICommand DuplicateMHRCommand => new RelayCommand(async (p) => await DuplicateMHRAction(p));
        async Task DuplicateMHRAction(object obj)
        {
            try
            {
                if (obj is HourlyMachineRate mhr)
                {
                    IEnumerable<HourlyMachineRate> duplicates = HourlyMachineRates.Where(m => m.Name.StartsWith(m.Name.Split('_')[0]));

                    HourlyMachineRate newHourlyMachineRate = (HourlyMachineRate)mhr.Clone();
                    newHourlyMachineRate.Id = Guid.NewGuid();
                    newHourlyMachineRate.Name = string.Format("{0}_{1}", newHourlyMachineRate.Name.Split('_')[0], duplicates.Count());

                    await DatabaseHandler.Instance.SetHourlyMachineRateWithChildrenAsync(newHourlyMachineRate);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, newHourlyMachineRate.Name));

                    // Refresh list
                    await Task.Run(async () => await LoadHourlyMachineRatesAction());
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand DeleteMHRCommand => new RelayCommand(async (p) => await DeleteHourlyMachineRateAction(p));
        async Task DeleteHourlyMachineRateAction(object p)
        {
            try
            {
                if (p is HourlyMachineRate mhr)
                {
                    MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogDeleteMachineHourRateHeadline, Strings.DialogDeleteMachineHourRateContent,
                        MessageDialogStyle.AffirmativeAndNegative
                        );
                    if (res == MessageDialogResult.Affirmative)
                    {
                        await DatabaseHandler.Instance.DeleteHourlyMachineRateAsync(mhr);
                        LogHelper.LogErrorFormatThreadSave(logger, Strings.EventDeletedItemFormated, mhr.Name);

                        // Refresh list
                        await Task.Run(async () => await LoadHourlyMachineRatesAction());
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        #endregion

        #endregion

        #region LifeCycle
        async Task OnDialogVisibleAsync()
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
        #endregion
    }
}
