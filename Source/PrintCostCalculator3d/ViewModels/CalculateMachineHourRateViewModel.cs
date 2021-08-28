using AndreasReitberger.Models;
using MahApps.Metro.Controls.Dialogs;
using MahApps.Metro.IconPacks;
using MahApps.Metro.SimpleChildWindow;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;

namespace PrintCostCalculator3d.ViewModels
{
    public class CalculateMachineHourRateViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

        ObservableCollection<HourlyMachineRate> _calculations = new ObservableCollection<HourlyMachineRate>();
        public ObservableCollection<HourlyMachineRate> Calculations
        {
            get => _calculations;
            set
            {
                if (_calculations == value) return;
                if(!IsLoading)
                    SettingsManager.Current.HourlyMachineRates = value;
                _calculations = value;
                OnPropertyChanged();
                
            }
        }

        #region ViewInfos 

        public ICollectionView MachineHourRateViews
        {
            get => _MachineHourRateViews;
            set
            {
                if (_MachineHourRateViews != value)
                {
                    _MachineHourRateViews = value;
                    OnPropertyChanged();
                }
            }
        }
        ICollectionView _MachineHourRateViews;

        MachineHourRateViewInfo _selectedMachineHourRateView;
        public MachineHourRateViewInfo SelectedMachineHourRateView
        {
            get => _selectedMachineHourRateView;
            set
            {
                if (_selectedMachineHourRateView != value)
                {
                    _selectedMachineHourRateView = value;
                    OnPropertyChanged();
                }
            }
        }

        IList _selectedMachineHourRatesView = new ArrayList();
        public IList SelectedMachineHourRatesView
        {
            get => _selectedMachineHourRatesView;
            set
            {
                if (Equals(value, _selectedMachineHourRatesView))
                    return;

                _selectedMachineHourRatesView = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Search
        string _searchMachineHourRate = string.Empty;
        public string SearchMachineHourRate
        {
            get => _searchMachineHourRate;
            set
            {
                if (_searchMachineHourRate != value)
                {
                    _searchMachineHourRate = value;

                    MachineHourRateViews.Refresh();

                    ICollectionView view = CollectionViewSource.GetDefaultView(MachineHourRateViews);
                    IEqualityComparer<String> comparer = StringComparer.InvariantCultureIgnoreCase;
                    view.Filter = o =>
                    {
                        MachineHourRateViewInfo p = o as MachineHourRateViewInfo;
                        string[] patterns = _searchMachineHourRate.ToLower().Split(new string[] { " " }, StringSplitOptions.RemoveEmptyEntries);
                        if (patterns.Length == 1 || patterns.Length == 0)
                            return p.Name.ToLower().Contains(_searchMachineHourRate.ToLower());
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

        ObservableCollection<Printer3d> _printers = new ObservableCollection<Printer3d>();
        public ObservableCollection<Printer3d> Printers
        {
            get => _printers;
            set
            { 
                if (_printers == value) return;
                if(!IsLoading)
                    SettingsManager.Current.Printers = value;
                _printers = value;
                OnPropertyChanged();
                
            }
        }


        Printer3d _printer;
        public Printer3d Printer
        {
            get => _printer;
            set
            {
                if(_printer != value)
                {
                    _printer = value;
                    OnPropertyChanged(nameof(Printer));
                }
            }
        }

        HourlyMachineRate _machine = new HourlyMachineRate();
        public HourlyMachineRate Machine
        {
            get => _machine;
            set
            {
                if(_machine != value)
                {
                    _machine = value;
                    OnPropertyChanged(nameof(Machine));
                }
            }
        }

        #endregion

        #region Constructor, LoadSettings
        public CalculateMachineHourRateViewModel(IDialogCoordinator instance)
        {
            _dialogCoordinator = instance;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            IsLoading = true;
            LoadSettings();
            IsLoading = false;

            Calculations.CollectionChanged += Calculations_CollectionChanged;
            CreateMachineHourRateViewInfos();
            logger.Info(string.Format(Strings.EventViewInitFormated, this.GetType().Name));
        }

        void LoadSettings()
        {
            Calculations = SettingsManager.Current.HourlyMachineRates;
        }

        void Calculations_CollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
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

        #region Private_Methods
        void CreateMachineHourRateViewInfos()
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                Canvas c = new Canvas();
                c.Children.Add(new PackIconMaterial { Kind = PackIconMaterialKind.CalculatorVariant });
                MachineHourRateViews = new CollectionViewSource
                {
                    Source = (Calculations.Select(mhr => new MachineHourRateViewInfo()
                    {
                        Name = mhr.Name,
                        MachineHourRate = mhr,
                        Icon = c,
                        Group = MachineHourRateViewManager.Group.MISC,
                    })).ToList()
                }.View;
                MachineHourRateViews.SortDescriptions.Add(new SortDescription(nameof(MachineHourRateViewManager.Group), ListSortDirection.Ascending));
                MachineHourRateViews.GroupDescriptions.Add(new PropertyGroupDescription(nameof(MachineHourRateViewManager.Group)));
            });
        }
       
        #endregion

        #region ICommand & Actions

        public ICommand GoProCommand
        {
            get => new RelayCommand(async(p) => await GoProAction());
        }
        async Task GoProAction()
        {
            try
            {
                string uri = GlobalStaticConfiguration.goProUri;
                if (!string.IsNullOrEmpty(uri))
                {
                    var res = await this._dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogGoProHeadline,
                        Strings.DialogGoProContent,
                        MessageDialogStyle.AffirmativeAndNegative
                        );
                    if (res == MessageDialogResult.Affirmative)
                    {
                        Process.Start(uri);
                        logger.Info(string.Format(Strings.EventOpenUri, uri));
                    }
                }
            }
            catch(Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }
        
        public ICommand SaveCalculateCommand
        {
            get { return new RelayCommand(async(p) => await SaveCalculateAction()); }
        }

        async Task SaveCalculateAction()
        {
            try
            {
                Calculations.Add(Machine);
                if (Printer != null)
                {
                    var res = await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogSaveMachineHourRateHeadline,
                    Strings.DialogSaveMachineHourRateContent,
                    MessageDialogStyle.AffirmativeAndNegative
                    );
                    if (res == MessageDialogResult.Affirmative)
                    {
                        var printers = Printers.Where(p => p.Equals(Printer));
                        foreach (Printer3d printer in printers)
                        {
                            printer.HourlyMachineRate = Machine;
                        }
                    }
                }
                SettingsManager.Save();
                logger.Info(string.Format(Strings.EventAddedItemFormated, Machine.Name));
                await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogMHRSavedSuccessfullyHeadline,
                    Strings.DialogMHRSavedSuccessfullyContent
                    );
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }

        #region Add, Edit, Delete
        public ICommand AddNewMachineHourRateCommand
        {
            get { return new RelayCommand(async(p) => await AddNewMachineHourRateAction()); }
        }
        async Task AddNewMachineHourRateAction()
        {
            try
            {
                var _dialog = new CustomDialog() { Title = Strings.NewMachineHourRate };
                var newViewModel = new NewMachineHourRatingViewModel(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    Calculations.Add(getMachineHourRateFromInstance(instance));

                    logger.Info(string.Format(Strings.EventAddedItemFormated, Calculations[Calculations.Count - 1].Name));
                }, instance =>
                {
                    _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                _dialogCoordinator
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

        public ICommand AddNewMachineHourRateChildWindowCommand
        {
            get { return new RelayCommand(async(p) => await AddNewMachineHourRateChildWindowAction()); }
        }
        async Task AddNewMachineHourRateChildWindowAction()
        {
            try
            {
                ChildWindow _childWindow = new()
                {
                    Title = Strings.NewMachineHourRate,
                    AllowMove = true,
                    ShowCloseButton = false,
                    CloseByEscape = false,
                    IsModal = true,
                    OverlayBrush = new SolidColorBrush() { Opacity = 0.7, Color = (Color)Application.Current.Resources["MahApps.Colors.Gray2"] },
                    Padding = new Thickness(50),
                };
                NewMachineHourRatingViewModel newViewModel = new(instance =>
                {
                    _ = _childWindow.Close();
                    Calculations.Add(getMachineHourRateFromInstance(instance));
                    
                    logger.Info(string.Format(Strings.EventAddedItemFormated, Calculations[Calculations.Count - 1].Name));
                }, instance =>
                {
                    _childWindow.Close();
                },
                    _dialogCoordinator
                );

                _childWindow.Content = new Views.NewMachineHourRateDialogView()
                {
                    DataContext = newViewModel
                };
                await ChildWindowManager.ShowChildWindowAsync(Application.Current.MainWindow, _childWindow);
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                _ = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogExceptionHeadline,
                        string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                        );
            }
        }

        public ICommand DeleteSelectedMachineHourRatesCommand
        {
            get => new RelayCommand(async(p) => await DeleteSelectedMachineHourRatesAction());
        }
        async Task DeleteSelectedMachineHourRatesAction()
        {
            try
            {
                var res = await _dialogCoordinator.ShowMessageAsync(this,
                       Strings.DialogDeleteSelectedCalculationsHeadline, Strings.DialogDeleteSelectedCalculationsContent,
                       MessageDialogStyle.AffirmativeAndNegative
                       );
                if (res == MessageDialogResult.Affirmative)
                {
                    IList collection = new ArrayList(SelectedMachineHourRatesView);
                    for (int i = 0; i < collection.Count; i++)
                    {
                        var obj = collection[i] as MachineHourRateViewInfo;
                        if (obj == null)
                            continue;
                        logger.Info(string.Format(Strings.EventDeletedItemFormated, obj.Name));
                        Calculations.Remove(obj.MachineHourRate);
                    }

                    OnPropertyChanged(nameof(Calculations));
                }
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }

        public ICommand EditSelectedMachineHourRateCommand
        {
            get => new RelayCommand(async(p) => await EditSelectedMachineHourRateAction());
        }
        async Task EditSelectedMachineHourRateAction()
        {
            try
            {
                var selectedMhr = SelectedMachineHourRateView.MachineHourRate;
                var _dialog = new CustomDialog() { Title = Strings.EditMHR };
                var newViewModel = new NewMachineHourRatingViewModel(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    updateMachineHourRateFromInstance(instance, selectedMhr);
                    //Calculations.Remove(selectedMhr);
                    //Calculations.Add(getMachineHourRateFromInstance(instance));

                    logger.Info(string.Format(Strings.EventAddedItemFormated, selectedMhr, Calculations[Calculations.Count - 1].Name));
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
        #endregion

        #region Template Commands
        public ICommand EditMHRCommand
        {
            get => new RelayCommand(async(p) => await EditMHRAction(p));
        }
        async Task EditMHRAction(object mhr)
        {
            try
            {
                var selectedMhr = mhr as HourlyMachineRate;
                if (selectedMhr == null)
                {
                    return;
                }
                var _dialog = new CustomDialog() { Title = Strings.EditMHR };
                var newViewModel = new NewMachineHourRatingViewModel(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);

                    // Get list of printers using this hourly machine rate calculation
                    var printers = Printers.Where(printer => printer.HourlyMachineRate != null
                        && printer.HourlyMachineRate.Id == selectedMhr.Id
                    );

                    updateMachineHourRateFromInstance(instance, selectedMhr);
                    //Calculations.Remove(selectedMhr);
                    //MachineHourRate newRate = getMachineHourRateFromInstance(instance);
                    //Calculations.Add(newRate);

                    if(printers.Count() > 0)
                    {
                        MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                            Strings.DialogUpdateMachineHourRateToPrintersHeadline,
                            string.Format(Strings.DialogUpdateMachineHourRateToPrintersFormatedContent, selectedMhr.Name),
                            MessageDialogStyle.AffirmativeAndNegative
                            );
                        if(res == MessageDialogResult.Affirmative)
                        {
                            updatePrinters(selectedMhr);
                        }
                    }

                    logger.Info(string.Format(Strings.EventAddedItemFormated, selectedMhr, Calculations[Calculations.Count - 1].Name));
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
                _ = await _dialogCoordinator.ShowMessageAsync(this,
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
                    IEnumerable<HourlyMachineRate> duplicates = Calculations.Where(m => m.Name.StartsWith(m.Name.Split('_')[0]));

                    HourlyMachineRate newMhr = (HourlyMachineRate)mhr.Clone();
                    newMhr.Id = Guid.NewGuid();
                    newMhr.Name = string.Format("{0}_{1}", newMhr.Name.Split('_')[0], duplicates.Count());
                    Calculations.Add(newMhr);
                    MachineHourRateViews.Refresh();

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
                        Calculations.Remove(mhr);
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

        #region Methods
        void updatePrinters(HourlyMachineRate mhr)
        {
            var col = Printers;
            foreach(var printer in col)
            {
                if (printer.HourlyMachineRate != null && printer.HourlyMachineRate.Id == mhr.Id)
                    printer.HourlyMachineRate = mhr;
            }
            SettingsManager.Save();
        }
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

            }
            catch (Exception exc)
            {
                logger.ErrorFormat(Strings.DialogExceptionFormatedContent, exc.Message, exc.TargetSite);
            }
        }
        public void OnViewVisible()
        {
            CreateMachineHourRateViewInfos();
            OnPropertyChanged(nameof(IsLicenseValid));
        }

        public void OnViewHide()
        {

        }
        #endregion
    }

}
