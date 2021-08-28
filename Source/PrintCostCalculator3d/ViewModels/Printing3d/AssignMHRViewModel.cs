using AndreasReitberger.Models;
using MahApps.Metro.Controls.Dialogs;
using MahApps.Metro.IconPacks;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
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

namespace PrintCostCalculator3d.ViewModels._3dPrinting
{
    class AssignMHRViewModel : ViewModelBase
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
        ObservableCollection<HourlyMachineRate> _machineHourRates = new ObservableCollection<HourlyMachineRate>();
        public ObservableCollection<HourlyMachineRate> MachineHourRates
        {
            get => _machineHourRates;
            set
            {
                if (_machineHourRates == value) return;
                if (!IsLoading)
                    SettingsManager.Current.HourlyMachineRates = value;
                _machineHourRates = value;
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
        public AssignMHRViewModel(Action<AssignMHRViewModel> saveCommand, Action<AssignMHRViewModel> cancelHandler, IDialogCoordinator dialogCoordinator)
        {
            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));
            this._dialogCoordinator = dialogCoordinator;

            IsLoading = true;
            LoadSettings();
            IsLoading = false;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            MachineHourRates.CollectionChanged += MachineHourRates_CollectionChanged;

            CreateMachineHourRateViewInfos();

            logger.Info(string.Format(Strings.EventViewInitFormated, this.GetType().Name));
        }

        void LoadSettings()
        {
            MachineHourRates = SettingsManager.Current.HourlyMachineRates;
        }

        void MachineHourRates_CollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            CreateMachineHourRateViewInfos();
            SettingsManager.Save();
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
        HourlyMachineRate getMachineHourRateFromInstance(NewMachineHourRatingViewModel instance)
        {
            HourlyMachineRate temp = new HourlyMachineRate();
            try
            {
                temp = new HourlyMachineRate()
                {
                    Id = instance.Id,
                    Name = instance.Name,
                    PerYear = instance.IsPerYear,
                    MachineHours = instance.MachineHours,
                    ReplacementCosts = instance.ReplacementCosts,
                    UsefulLifeYears = instance.UsefulLifeYears,
                    InterestRate = instance.InterestRate,
                    MaintenanceCosts = instance.MaintenanceCosts,
                    LocationCosts = instance.LocationCosts,
                    EnergyCosts = instance.EnergyCosts,
                    AdditionalCosts = instance.AdditionalCosts,
                    MaintenanceCostsVariable = instance.MaintenanceCostsVariable,
                    EnergyCostsVariable = instance.EnergyCostsVariable,
                    AdditionalCostsVariable = instance.AdditionalCostsVariable,

                };
            }
            catch (Exception exc)
            {
                logger.ErrorFormat(Strings.DialogExceptionFormatedContent, exc.Message, exc.TargetSite);
            }
            return temp;
        }
        void updateMachineHourRateFromInstance(NewMachineHourRatingViewModel instance, HourlyMachineRate machineRate)
        {
            try
            {
                machineRate.Id = instance.Id;
                machineRate.Name = instance.Name;
                machineRate.PerYear = instance.IsPerYear;
                machineRate.MachineHours = instance.MachineHours;
                machineRate.ReplacementCosts = instance.ReplacementCosts;
                machineRate.UsefulLifeYears = instance.UsefulLifeYears;
                machineRate.InterestRate = instance.InterestRate;
                machineRate.MaintenanceCosts = instance.MaintenanceCosts;
                machineRate.LocationCosts = instance.LocationCosts;
                machineRate.EnergyCosts = instance.EnergyCosts;
                machineRate.AdditionalCosts = instance.AdditionalCosts;
                machineRate.MaintenanceCostsVariable = instance.MaintenanceCostsVariable;
                machineRate.EnergyCostsVariable = instance.EnergyCostsVariable;
                machineRate.AdditionalCostsVariable = instance.AdditionalCostsVariable;

                SettingsManager.Current.HourlyMachineRates = MachineHourRates;
                SettingsManager.Save();

                OnPropertyChanged(nameof(MachineHourRates));
                CreateMachineHourRateViewInfos();
            }
            catch (Exception exc)
            {
                logger.ErrorFormat(Strings.DialogExceptionFormatedContent, exc.Message, exc.TargetSite);
            }
        }
        void CreateMachineHourRateViewInfos()
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                Canvas c = new Canvas();
                c.Children.Add(new PackIconMaterial { Kind = PackIconMaterialKind.CalculatorVariant });
                MHRViews = new CollectionViewSource
                {
                    Source = (MachineHourRates.Select(mhr => new MachineHourRateViewInfo()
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

        #region iCommands & Actions
        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }

        #region Template Commands
        public ICommand EditMHRCommand
        {
            get => new RelayCommand(async(p) => await EditMHRAction(p));
        }
        async Task EditMHRAction(object mhr)
        {
            try
            {
                if (mhr is not HourlyMachineRate selectedMhr)
                {
                    return;
                }
                CustomDialog _dialog = new() { Title = Strings.EditMHR };
                NewMachineHourRatingViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    updateMachineHourRateFromInstance(instance, selectedMhr);
                    logger.Info(string.Format(Strings.EventAddedItemFormated, selectedMhr, MachineHourRates[MachineHourRates.Count - 1].Name));
                }, instance =>
                {
                    _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                _dialogCoordinator,
                selectedMhr
                );

                _dialog.Content = new Views.NewMachineHourRateDialogView()
                {
                    DataContext = newViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogExceptionHeadline,
                    string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                    );
            }
        }

        public ICommand DuplicateMHRCommand
        {
            get => new RelayCommand((p) => DuplicateMHRAction(p));
        }
        void DuplicateMHRAction(object obj)
        {
            try
            {
                if (obj is HourlyMachineRate mhr)
                {
                    IEnumerable<HourlyMachineRate> duplicates = MachineHourRates.Where(m => m.Name.StartsWith(m.Name.Split('_')[0]));

                    HourlyMachineRate newMhr = (HourlyMachineRate)mhr.Clone();
                    newMhr.Id = Guid.NewGuid();
                    newMhr.Name = string.Format("{0}_{1}", newMhr.Name.Split('_')[0], duplicates.Count());
                    MachineHourRates.Add(newMhr);
                    MHRViews.Refresh();

                    logger.Info(string.Format(Strings.EventAddedItemFormated, newMhr.Name));
                }
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }

        public ICommand DeleteMHRCommand
        {
            get => new RelayCommand(async(p) => await DeleteMHRAction(p));
        }
        async Task DeleteMHRAction(object p)
        {
            try
            {
                HourlyMachineRate mhr = p as HourlyMachineRate;
                if (mhr != null)
                {
                    var res = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogDeleteMachineHourRateHeadline, Strings.DialogDeleteMachineHourRateContent,
                        MessageDialogStyle.AffirmativeAndNegative
                        );
                    if (res == MessageDialogResult.Affirmative)
                    {
                        MachineHourRates.Remove(mhr);
                        logger.Error(string.Format(Strings.EventDeletedItemFormated, mhr.Name));
                    }
                }
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }

        #endregion
        #endregion
    }
}
