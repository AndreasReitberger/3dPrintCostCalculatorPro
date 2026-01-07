using CommunityToolkit.Mvvm.Input;
using MahApps.Metro.Controls.Dialogs;
using MahApps.Metro.IconPacks;
using MahApps.Metro.SimpleChildWindow;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.ViewModels.Dialogs;
using PrintCostCalculator3d.Views.Dialogs;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using EventManager = PrintCostCalculator3d.Models.EventLogger.EventManager;

namespace PrintCostCalculator3d.ViewModels
{
    public partial class CalculateMachineHourRateViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

        #region ViewInfos 

        [ObservableProperty]
        public partial ICollectionView? MachineHourRateViews { get; set; }

        [ObservableProperty]
        public partial MachineHourRateViewInfo? SelectedMachineHourRateView { get; set; }

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(DeleteSelectedMachineHourRatesCommand))]
        [NotifyCanExecuteChangedFor(nameof(EditSelectedMachineHourRateCommand))]
        public partial IList SelectedMachineHourRatesView { get; set; } = new ArrayList();

        #endregion

        #region Search

        [ObservableProperty]
        public partial string SearchMachineHourRate { get; set; } = string.Empty;

        partial void OnSearchMachineHourRateChanged(string value)
        {
            MachineHourRateViews?.Refresh();

            ICollectionView view = CollectionViewSource.GetDefaultView(MachineHourRateViews);
            IEqualityComparer<String> comparer = StringComparer.InvariantCultureIgnoreCase;
            view.Filter = o =>
            {
                if (o is not MachineHourRateViewInfo p) return false;

                string[] patterns = value.ToLower().Split(new string[] { " " }, StringSplitOptions.RemoveEmptyEntries);
                if (patterns.Length == 1 || patterns.Length == 0)
                    return p?.Name?.ToLower().Contains(value.ToLower()) is true;
                else
                {
                    return patterns.Any(p.Name.ToLower().Contains) || patterns.Any(p.MachineHourRate.Name.ToLower().Contains);
                }
            };
        }

        #endregion

        [ObservableProperty]
        public partial Printer3d? Printer { get; set; }

        [ObservableProperty]
        public partial HourlyMachineRate Machine { get; set; } = new();

        #endregion

        #region Settings

        [ObservableProperty]
        public partial bool ListViewItemTemplate { get; set; } = true;

        partial void OnListViewItemTemplateChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_ListViewItemTemplate, value);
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
        void LicenseManager_OnLicenseStateChanged(object? sender, Models.Events.LicenseStateChangedEventArgs e)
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

        //public ICommand LoadDatabaseSettingsCommand => new RelayCommand(async (p) => await LoadDatabaseSettings());
        [RelayCommand]
        async Task LoadDatabaseSettings()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                List<Task> tasks =
                [
                    LoadPrinters(),
                    LoadHourlyMachineRates(),
                ];
                await Task.WhenAll(tasks);
                await Task.Run(async () =>
                {
                    Dictionary<ApplicationSettingsKey, object> settings = await DatabaseHandler.Instance.GetSettingsDictionaryAsync(
                    [
                        ApplicationSettingsKey.Calculation_ListViewItemTemplate,
                    ]);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;
                            ListViewItemTemplate = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_ListViewItemTemplate, true);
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

        //public new ICommand LoadPrintersCommand => new RelayCommand(async (p) => await LoadPrinters());
        /*
        [RelayCommand]
        new async Task LoadPrinters()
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
                        Printers = new ObservableCollection<Printer3d>(printers) ?? [];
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
        */
        //public ICommand LoadHourlyMachineRatesCommand => new RelayCommand(async (p) => await LoadHourlyMachineRates());
        [RelayCommand]
        async Task LoadHourlyMachineRates()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                await Task.Run(async () =>
                {
                    List<HourlyMachineRate> hourlyMachineRates = await DatabaseHandler.Instance.GetHourlyMachineRatesWithChildrenAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        HourlyMachineRates = new ObservableCollection<HourlyMachineRate>(hourlyMachineRates) ?? [];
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
        //public ICommand GoProCommand => new RelayCommand(async (p) => await GoPro());
        [RelayCommand]
        async Task GoPro()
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

        //public ICommand SaveCalculateCommand => new RelayCommand(async (p) => await SaveCalculate());
        [RelayCommand]
        async Task SaveCalculate()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => HourlyMachineRates.Add(Machine));
                if (Printer is not null)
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
        //public ICommand AddNewMachineHourRateCommand => new RelayCommand(async (p) => await AddNewMachineHourRate());
        [RelayCommand]
        async Task AddNewMachineHourRate()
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
                    await Task.Run(async () => await LoadHourlyMachineRates());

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

        //public ICommand AddNewMachineHourRateChildWindowCommand => new RelayCommand(async (p) => await AddNewMachineHourRateChildWindow());
        [RelayCommand]
        async Task AddNewMachineHourRateChildWindow()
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
                    await Task.Run(async () => await LoadHourlyMachineRates());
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

        //public ICommand DeleteSelectedMachineHourRatesCommand =>  new RelayCommand(async (p) => await DeleteSelectedMachineHourRatesAction(), p => DeleteSelectedMachineHourRatesCommand_CanExcecute());
        bool DeleteSelectedMachineHourRatesCommand_CanExcecute() => SelectedMachineHourRatesView?.Count > 0;
        [RelayCommand(CanExecute = nameof(DeleteSelectedMachineHourRatesCommand_CanExcecute))]
        async Task DeleteSelectedMachineHourRates()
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
                    await Task.Run(async () => await LoadHourlyMachineRates());
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand EditSelectedMachineHourRateCommand => new RelayCommand(async (p) => await EditSelectedMachineHourRate(), p => EditSelectedMachineHourRateCommand_CanExecute());
        bool EditSelectedMachineHourRateCommand_CanExecute() => SelectedMachineHourRatesView?.Count == 1;
        [RelayCommand(CanExecute = nameof(EditSelectedMachineHourRateCommand_CanExecute))]
        async Task EditSelectedMachineHourRate()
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
                    await Task.Run(async () => await LoadHourlyMachineRates());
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
        //public ICommand EditHourlyMachineRateCommand => new RelayCommand(async (p) => await EditHourlyMachineRateAction(p));
        [RelayCommand]
        async Task EditHourlyMachineRate(object parameter)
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
                    await Task.Run(async () => await LoadHourlyMachineRates());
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

        //public ICommand DuplicateHourlyMachineRateCommand => new RelayCommand(async (p) => await DuplicateHourlyMachineRateAction(p));
        [RelayCommand]
        async Task DuplicateHourlyMachineRate(object obj)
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
                    await Task.Run(async () => await LoadHourlyMachineRates());
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand DeleteHourlyMachineRateCommand => new RelayCommand(async (p) => await DeleteHourlyMachineRateAction(p));
        [RelayCommand]
        async Task DeleteHourlyMachineRate(object p)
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
