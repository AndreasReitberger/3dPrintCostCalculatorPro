using AndreasReitberger.Print3d.SQLite;
using MahApps.Metro.Controls.Dialogs;
using MahApps.Metro.IconPacks;
using MahApps.Metro.SimpleChildWindow;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Database;
using PrintCostCalculator3d.Models.Dispatch;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using PrintCostCalculator3d.ViewModels.Dialogs;
using PrintCostCalculator3d.Views.Dialogs;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using EventManager = PrintCostCalculator3d.Models.EventLogger.EventManager;

namespace PrintCostCalculator3d.ViewModels
{
    public class CalculateMachineHourRateViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

        ObservableCollection<HourlyMachineRate> _hourlyMachineRates = new();
        public ObservableCollection<HourlyMachineRate> HourlyMachineRates
        {
            get => _hourlyMachineRates;
            set
            {
                if (_hourlyMachineRates == value) return;
                _hourlyMachineRates = value;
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

        ObservableCollection<Printer3d> _printers = new();
        public ObservableCollection<Printer3d> Printers
        {
            get => _printers;
            set
            {
                if (_printers == value) return;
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
                if (_printer != value)
                {
                    _printer = value;
                    OnPropertyChanged(nameof(Printer));
                }
            }
        }

        HourlyMachineRate _machine = new();
        public HourlyMachineRate Machine
        {
            get => _machine;
            set
            {
                if (_machine != value)
                {
                    _machine = value;
                    OnPropertyChanged(nameof(Machine));
                }
            }
        }

        #endregion

        #region Settings
        bool _listViewItemTemplate = true;
        public bool ListViewItemTemplate
        {
            get => _listViewItemTemplate;
            set
            {
                if (_listViewItemTemplate == value) return;

                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_ListViewItemTemplate, value);
                }
                _listViewItemTemplate = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Constructor, LoadSettings
        public CalculateMachineHourRateViewModel(IDialogCoordinator instance)
        {
            _dialogCoordinator = instance;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            CreateViewInfos();
            LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventViewInitFormated, GetType().Name));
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
        void CreateViewInfos()
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                Canvas c = new();
                _ = c.Children.Add(new PackIconMaterial { Kind = PackIconMaterialKind.CalculatorVariant });
                MachineHourRateViews = new CollectionViewSource
                {
                    Source = HourlyMachineRates.Select(mhr => new MachineHourRateViewInfo()
                    {
                        Name = mhr.Name,
                        MachineHourRate = mhr,
                        Icon = c,
                        Group = MachineHourRateViewManager.Group.MISC,
                    }).ToList()
                }.View;
                MachineHourRateViews.SortDescriptions.Add(new SortDescription(nameof(MachineHourRateViewManager.Group), ListSortDirection.Ascending));
                MachineHourRateViews.GroupDescriptions.Add(new PropertyGroupDescription(nameof(MachineHourRateViewManager.Group)));
            });
        }

        #endregion

        #region ICommand & Actions

        #region Database

        public ICommand LoadDatabaseSettingsCommand => new RelayCommand(async (p) => await LoadDatabaseSettingsAction());
        async Task LoadDatabaseSettingsAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                List<Task> tasks = new()
                {
                    LoadPrintersAction(),
                    LoadHourlyMachineRatesAction(),
                };
                await Task.WhenAll(tasks);
                await Task.Run(async () =>
                {
                    Dictionary<ApplicationSettingsKey, object> settings = await DatabaseHandler.Instance.GetSettingsDictionaryAsync(new()
                    {
                        ApplicationSettingsKey.Calculation_ListViewItemTemplate,
                    });
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;
                            ListViewItemTemplate = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_ListViewItemTemplate, true);
                            IsLoading = false;

                            LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventPageRefreshedFormated, nameof(CalculateMachineHourRateViewModel)));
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

        public ICommand LoadPrintersCommand => new RelayCommand(async (p) => await LoadPrintersAction());
        async Task LoadPrintersAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                if (IsLoadingPrinters)
                    return;

                await Task.Run(async () =>
                {
                    await DispatchManager.UpdateINewTaskAsync(() => IsLoadingPrinters = true);
                    List<Printer3d> printers = await DatabaseHandler.Instance.GetPrintersWithChildrenAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Printers = new ObservableCollection<Printer3d>(printers) ?? new();
                        IsLoadingPrinters = false;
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

        #region Pro Version
        public ICommand GoProCommand => new RelayCommand(async (p) => await GoProAction());
        async Task GoProAction()
        {
            try
            {
                string uri = GlobalStaticConfiguration.GoProUri;
                await ConfirmExternalUriHelper.OpenExternalUriAsync(uri, this, _dialogCoordinator, title: Strings.DialogGoProHeadline, content: Strings.DialogGoProContent);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        #endregion

        public ICommand SaveCalculateCommand => new RelayCommand(async (p) => await SaveCalculateAction());

        async Task SaveCalculateAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => HourlyMachineRates.Add(Machine));
                if (Printer != null)
                {
                    MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogSaveMachineHourRateHeadline,
                    Strings.DialogSaveMachineHourRateContent,
                    MessageDialogStyle.AffirmativeAndNegative
                    );
                    if (res == MessageDialogResult.Affirmative)
                    {
                        IEnumerable<Printer3d> printers = Printers.Where(p => p.Equals(Printer));
                        foreach (Printer3d printer in printers)
                        {
                            printer.HourlyMachineRate = Machine;
                            await DatabaseHandler.Instance.SetPrinterWithChildrenAsync(printer);
                        }
                    }
                }
                SettingsManager.Save();
                LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, Machine.Name));
                _ = await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogMHRSavedSuccessfullyHeadline,
                    Strings.DialogMHRSavedSuccessfullyContent
                    );
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        #region Add, Edit, Delete
        public ICommand AddNewMachineHourRateCommand => new RelayCommand(async (p) => await AddNewMachineHourRateAction());
        async Task AddNewMachineHourRateAction()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.NewMachineHourRate };
                NewHourlyMachineRateViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);

                    HourlyMachineRate hourlyMachineRate = InstanceConverter.GetMachineHourRateFromInstance(instance);
                    await DatabaseHandler.Instance.SetHourlyMachineRateWithChildrenAsync(hourlyMachineRate);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, hourlyMachineRate?.Name));

                    // Refresh list
                    await Task.Run(async () => await LoadHourlyMachineRatesAction());

                }, instance =>
                {
                    _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                _dialogCoordinator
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

        public ICommand AddNewMachineHourRateChildWindowCommand => new RelayCommand(async (p) => await AddNewMachineHourRateChildWindowAction());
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
                NewHourlyMachineRateViewModel newViewModel = new(async instance =>
                {
                    _ = _childWindow.Close();

                    HourlyMachineRate hourlyMachineRate = InstanceConverter.GetMachineHourRateFromInstance(instance);
                    await DatabaseHandler.Instance.SetHourlyMachineRateWithChildrenAsync(hourlyMachineRate);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, hourlyMachineRate?.Name));

                    // Refresh list
                    await Task.Run(async () => await LoadHourlyMachineRatesAction());
                }, instance =>
                {
                    _childWindow.Close();
                },
                    _dialogCoordinator
                );

                _childWindow.Content = new NewHourlyMachineRateDialogView()
                {
                    DataContext = newViewModel
                };
                await ChildWindowManager.ShowChildWindowAsync(Application.Current.MainWindow, _childWindow);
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

        public ICommand DeleteSelectedMachineHourRatesCommand =>
            new RelayCommand(async (p) => await DeleteSelectedMachineHourRatesAction(), p => DeleteSelectedMachineHourRatesCommand_CanExcecute());
        bool DeleteSelectedMachineHourRatesCommand_CanExcecute() => SelectedMachineHourRatesView?.Count > 0;
        async Task DeleteSelectedMachineHourRatesAction()
        {
            try
            {
                MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                       Strings.DialogDeleteSelectedCalculationsHeadline, Strings.DialogDeleteSelectedCalculationsContent,
                       MessageDialogStyle.AffirmativeAndNegative
                       );
                if (res == MessageDialogResult.Affirmative)
                {
                    IList collection = new ArrayList(SelectedMachineHourRatesView);
                    for (int i = 0; i < collection.Count; i++)
                    {
                        if (collection[i] is not MachineHourRateViewInfo obj)
                        {
                            continue;
                        }
                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, obj.Name));
                        await DatabaseHandler.Instance.DeleteHourlyMachineRateAsync(obj.MachineHourRate);
                    }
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

        public ICommand EditSelectedMachineHourRateCommand =>
            new RelayCommand(async (p) => await EditSelectedMachineHourRateAction(), p => EditSelectedMachineHourRateCommand_CanExecute());
        bool EditSelectedMachineHourRateCommand_CanExecute() => SelectedMachineHourRatesView?.Count == 1;
        async Task EditSelectedMachineHourRateAction()
        {
            try
            {
                HourlyMachineRate selectedHourlyMachineRate = SelectedMachineHourRateView.MachineHourRate;
                CustomDialog _dialog = new() { Title = Strings.EditMHR };
                NewHourlyMachineRateViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);

                    HourlyMachineRate hourlyMachineRate = InstanceConverter.GetMachineHourRateFromInstance(instance);
                    await DatabaseHandler.Instance.SetHourlyMachineRateWithChildrenAsync(hourlyMachineRate);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventEditedItemFormated, selectedHourlyMachineRate.Name, hourlyMachineRate?.Name));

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
        #endregion

        #region Template Commands
        public ICommand EditHourlyMachineRateCommand => new RelayCommand(async (p) => await EditHourlyMachineRateAction(p));
        async Task EditHourlyMachineRateAction(object parameter)
        {
            try
            {
                if (parameter is not HourlyMachineRate selectedHourlyMachineRate)
                {
                    return;
                }
                CustomDialog _dialog = new() { Title = Strings.EditMHR };
                NewHourlyMachineRateViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);

                    // Get list of printers using this hourly machine rate calculation
                    List<Printer3d>? printers = Printers?.Where(printer => printer?.HourlyMachineRate?.Id == selectedHourlyMachineRate?.Id
                    )?.ToList();
                    HourlyMachineRate hourlyMachineRate = InstanceConverter.GetMachineHourRateFromInstance(instance);
                    await DatabaseHandler.Instance.SetHourlyMachineRateWithChildrenAsync(hourlyMachineRate);

                    if (printers?.Count > 0)
                    {
                        MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                            Strings.DialogUpdateMachineHourRateToPrintersHeadline,
                            string.Format(Strings.DialogUpdateMachineHourRateToPrintersFormatedContent, selectedHourlyMachineRate.Name),
                            MessageDialogStyle.AffirmativeAndNegative
                            );
                        if (res == MessageDialogResult.Affirmative)
                        {
                            for (int i = 0; i < printers?.Count; i++)
                            {
                                Printer3d printer = printers[i];
                                printer.HourlyMachineRate = hourlyMachineRate;
                                await DatabaseHandler.Instance.SetPrinterWithChildrenAsync(printer);
                            }
                        }
                    }
                    await Task.Run(async () => await LoadHourlyMachineRatesAction());
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventEditedItemFormated, selectedHourlyMachineRate.Name, hourlyMachineRate?.Name));
                }, instance =>
                {
                    _ = _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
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

        public ICommand DuplicateHourlyMachineRateCommand => new RelayCommand(async (p) => await DuplicateHourlyMachineRateAction(p));
        async Task DuplicateHourlyMachineRateAction(object obj)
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

        public ICommand DeleteHourlyMachineRateCommand => new RelayCommand(async (p) => await DeleteHourlyMachineRateAction(p));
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
                        _ = HourlyMachineRates.Remove(mhr);
                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, mhr.Name));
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

        #region Methods

        void UpdateMachineHourRateFromInstance(NewHourlyMachineRateViewModel instance, HourlyMachineRate machineRate)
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
                LogHelper.LogInfoThreadSave(logger, string.Format(Strings.DialogExceptionFormatedContent, exc.Message, exc.TargetSite));
            }
        }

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
