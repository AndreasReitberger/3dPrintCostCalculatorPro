using CommunityToolkit.Mvvm.Input;
using MahApps.Metro.Controls.Dialogs;
using MahApps.Metro.IconPacks;
using MahApps.Metro.Controls;
using PrintCostCalculator3d.Enums;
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
using System.Windows.Input;
using System.Windows.Media;
using EventManager = PrintCostCalculator3d.Models.EventLogger.EventManager;

namespace PrintCostCalculator3d.ViewModels.Printing3d
{
    public partial class PrinterViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

        [ObservableProperty]
        public partial ICollectionView? PrinterViews { get; set; }

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(EditSelectedPrinterCommand))]
        public partial PrinterViewInfo? SelectedPrinterView { get; set; }

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(DeleteSelectedPrintersCommand))]
        public partial IList SelectedPrintersView { get; set; } = new ArrayList();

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

        #region Search

        [ObservableProperty]
        public partial string SearchPrinter { get; set; } = string.Empty;

        partial void OnSearchPrinterChanged(string value)
        {
            PrinterViews?.Refresh();

            ICollectionView view = CollectionViewSource.GetDefaultView(PrinterViews);
            IEqualityComparer<String> comparer = StringComparer.InvariantCultureIgnoreCase;
            view.Filter = o =>
            {
                if (o is not PrinterViewInfo p) return false;
                string[] patterns = value.ToLower().Split(new string[] { " " }, StringSplitOptions.RemoveEmptyEntries);
                if (patterns.Length == 1 || patterns.Length == 0)
                    return p.Name.ToLower().Contains(value.ToLower());
                else
                {
                    return patterns.Any(p.Name.ToLower().Contains) || patterns.Any(p.Printer.Manufacturer.Name.ToLower().Contains);
                }
            };
        }

        #endregion

        #region Constructor, LoadSettings
        public PrinterViewModel(IDialogCoordinator dialog)
        {
            _dialogCoordinator = dialog;
#if OpenSource
            IsLicenseValid = true;
#else
            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
#endif
            DatabaseHandler.Instance.Delegates.Add(async () => await LoadDatabaseSettings());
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
                    LoadPrintersView(),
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
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(PrinterViewModel));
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

        //new public ICommand LoadPrintersCommand => new RelayCommand(async (p) => await LoadPrintersView());
        [RelayCommand]
        async Task LoadPrintersView()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                if (IsLoadingPrinters)
                    return;
                await Task.Run(async () =>
                {
                    await DispatchManager.UpdateUIThreadSaveAsync(() => IsLoadingPrinters = true);
                    List<Printer3d> printers = await DatabaseHandler.Instance.GetPrintersWithChildrenAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Printers = new ObservableCollection<Printer3d>(printers) ?? [];
                        CreateViewInfos();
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

        #endregion

        #region Dialogs
        //public ICommand AddNewPrinterCommand => new RelayCommand(async (p) => await AddNewPrinter());
        [RelayCommand]
        async Task AddNewPrinter()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.NewPrinter };
                NewPrinterDialogViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    Printer3d printer = InstanceConverter.GetPrinterFromInstance(instance);

                    await DatabaseHandler.Instance.SetPrinterWithChildrenAsync(printer);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, printer?.Name));
                    await Task.Run(async () => await LoadPrintersView());

                }, instance =>
                {
                    _ = _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                _dialogCoordinator
                );
                _dialog.Content = new NewPrinterDialog()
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

        //public ICommand AddNewPrinterChildWindowCommand => new RelayCommand(async (p) => await AddNewPrinterChildWindow());
        [RelayCommand]
        async Task AddNewPrinterChildWindow()
        {
            try
            {
                ChildWindow _childWindow = new()
                {
                    Title = Strings.NewPrinter,
                    AllowMove = true,
                    ShowTitleBarCloseButton = false,
                    CloseByEscape = false,
                    IsModal = true,
                    OverlayBrush = new SolidColorBrush() { Opacity = 0.7, Color = (Color)Application.Current.Resources["MahApps.Colors.Gray2"] },
                    Padding = new Thickness(50),
                };
                NewPrinterDialogViewModel newPrinterViewModel = new(async instance =>
                {
                    _childWindow.Close();
                    Printer3d printer = InstanceConverter.GetPrinterFromInstance(instance);

                    await DatabaseHandler.Instance.SetPrinterWithChildrenAsync(printer);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, printer?.Name));

                    // Refresh list
                    await Task.Run(async () => await LoadPrintersView());
                }, instance =>
                {
                    _childWindow.Close();
                },
                    _dialogCoordinator
                );
                _childWindow.Content = new NewPrinterDialog()
                {
                    DataContext = newPrinterViewModel
                };
                await ChildWindowManager.ShowChildWindowAsync((MetroWindow)Application.Current.MainWindow, _childWindow);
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

        //public ICommand DeletePrinterCommand => new RelayCommand(async (p) => await DeletePrinterAction(p));
        [RelayCommand]
        async Task DeletePrinter(object parameter)
        {
            try
            {
                if (parameter is Printer3d printer)
                {
                    MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogDeletePrinterHeadline, Strings.DialogDeletePrinterContent,
                        MessageDialogStyle.AffirmativeAndNegative
                        );
                    if (res == MessageDialogResult.Affirmative)
                    {
                        await DatabaseHandler.Instance.DeletePrinterAsync(printer);
                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, printer?.Name));
                        // Refresh
                        await Task.Run(LoadPrintersView);
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand DeletePrintersCommand => new RelayCommand(async (p) => await DeletePrintersAction(p));
        [RelayCommand]
        async Task DeletePrinters(object items)
        {
            try
            {
                if (items is IList<Printer3d> printers)
                {
                    MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogDeletePrinterHeadline, Strings.DialogDeletePrinterContent,
                        MessageDialogStyle.AffirmativeAndNegative
                        );
                    if (res == MessageDialogResult.Affirmative)
                    {
                        for (int i = 0; i < printers.Count; i++)
                        {
                            Printer3d printer = printers[i];

                            await DatabaseHandler.Instance.DeletePrinterAsync(printer);
                            LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, printer?.Name));
                        }
                        await Task.Run(LoadPrintersView);
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand DeleteSelectedPrintersCommand => new RelayCommand(async (p) => await DeleteSelectedPrintersAction(), p => DeleteSelectedPrintersCommand_CanExecute());
        bool DeleteSelectedPrintersCommand_CanExecute() => SelectedPrintersView is not null;
        [RelayCommand(CanExecute = nameof(DeleteSelectedPrintersCommand_CanExecute))]
        async Task DeleteSelectedPrinters()
        {
            try
            {
                MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                       Strings.DialogDeleteSelectedPrintersHeadline, Strings.DialogDeleteSelectedPrintersContent,
                       MessageDialogStyle.AffirmativeAndNegative
                       );
                if (res == MessageDialogResult.Affirmative)
                {
                    IList collection = new ArrayList(SelectedPrintersView);
                    for (int i = 0; i < collection.Count; i++)
                    {
                        if (collection[i] is not PrinterViewInfo obj)
                        {
                            continue;
                        }

                        await DatabaseHandler.Instance.DeletePrinterAsync(obj.Printer);
                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, obj?.Printer?.Name));
                        //_ = Printers.Remove(obj.Printer);
                    }
                    //OnPropertyChanged(nameof(Printers));
                    // Refresh
                    await Task.Run(LoadPrintersView);
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand EditSelectedPrinterCommand => new RelayCommand(async (p) => await EditSelectedPrinter(), p => EditSelectedPrinterCommand_CanExecute());
        bool EditSelectedPrinterCommand_CanExecute() => SelectedPrinterView is not null && SelectedPrintersView?.Count == 1;
        [RelayCommand(CanExecute = nameof(EditSelectedPrinterCommand_CanExecute))]
        async Task EditSelectedPrinter()
        {
            try
            {
                Printer3d selectedPrinter = SelectedPrinterView.Printer;
                CustomDialog _dialog = new() { Title = Strings.EditPrinter };
                NewPrinterDialogViewModel newPrinterViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);

                    Printer3d printer = InstanceConverter.GetPrinterFromInstance(instance);
                    await DatabaseHandler.Instance.SetPrinterWithChildrenAsync(printer);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventEditedItemFormated, SelectedPrinterView?.Printer?.Name, printer?.Name));

                    // Refresh
                    await Task.Run(LoadPrintersView);

                }, instance =>
                {
                    _ = _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                _dialogCoordinator,
                selectedPrinter
                );

                _dialog.Content = new NewPrinterDialog()
                {
                    DataContext = newPrinterViewModel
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

        // Edit Action from Template
        //public ICommand EditPrinterCommand => new RelayCommand(async (p) => await EditPrinterAction(p));
        [RelayCommand]
        async Task EditPrinter(object parameter)
        {
            try
            {
                if (parameter is not Printer3d selectedPrinter)
                {
                    return;
                }
                CustomDialog _dialog = new() { Title = Strings.EditPrinter };
                NewPrinterDialogViewModel newPrinterViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);

                    Printer3d printer = InstanceConverter.GetPrinterFromInstance(instance);
                    await DatabaseHandler.Instance.SetPrinterWithChildrenAsync(printer);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventEditedItemFormated, SelectedPrinterView?.Printer?.Name, printer?.Name));

                    // Refresh
                    await Task.Run(async () => await LoadPrintersView());

                }, instance =>
                {
                    _ = _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                _dialogCoordinator,
                selectedPrinter
                );

                _dialog.Content = new NewPrinterDialog()
                {
                    DataContext = newPrinterViewModel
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

        //public ICommand MaintainPrinterCommand => new RelayCommand(async (p) => await MaintainPrinterAction(p));
        [RelayCommand]
        async Task MaintainPrinter(object parameter)
        {
            try
            {
                if (parameter is not Printer3d selectedPrinter)
                {
                    return;
                }
                CustomDialog _dialog = new() { Title = Strings.MaintainPrinter };
                MaintainPrinterDialogViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    Maintenance3d maintenanceRecord = InstanceConverter.GetPrinterMaintenanceFromInstance(instance);
                    if (maintenanceRecord is not null)
                    {
                        selectedPrinter.Maintenances.Add(maintenanceRecord);
                        await DatabaseHandler.Instance.SetPrinterWithChildrenAsync(selectedPrinter);
                    }
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, maintenanceRecord?.Description));
                }, instance =>
                {
                    _ = _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                _dialogCoordinator,
                selectedPrinter
                );

                _dialog.Content = new MaintainPrinterDialogView()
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

        //public ICommand ReorderPrinterCommand => new RelayCommand(async (p) => await ReorderPrinterAction(p));
        [RelayCommand]
        async Task ReorderPrinter(object parameter)
        {
            try
            {
                string? uri = parameter as string;
                await ConfirmExternalUriHelper.OpenExternalUriAsync(uri, this, _dialogCoordinator);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand DuplicatePrinterCommand => new RelayCommand(async (p) => await DuplicatePrinterAction(p));
        [RelayCommand]
        async Task DuplicatePrinter(object p)
        {
            try
            {
                if (p is Printer3d printer)
                {
                    IEnumerable<Printer3d> duplicates = Printers.Where(prt => prt.Model.StartsWith(prt.Model.Split('_')[0]));

                    Printer3d newPrinter = (Printer3d)printer.Clone();
                    newPrinter.Id = Guid.NewGuid();
                    newPrinter.Model = string.Format("{0}_{1}", newPrinter.Model.Split('_')[0], duplicates.Count());

                    await DatabaseHandler.Instance.SetPrinterWithChildrenAsync(printer);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, printer?.Name));
                    // Refresh
                    await Task.Run(LoadPrintersView);
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        #endregion

        #region Methods
        void CreateViewInfos()
        {
            //Application.Current.Dispatcher.Invoke(() =>
            DispatchManager.UpdateUIThreadSave(() =>
            {
                Canvas c = new();
                _ = c.Children.Add(new PackIconMaterial { Kind = PackIconMaterialKind.Printer3d });
                PrinterViews = new CollectionViewSource
                {
                    Source = Printers.Select(p => new PrinterViewInfo()
                    {
                        Name = p.Name,
                        Printer = p,
                        Icon = c,
                        Group = (Printer3dType)Enum.Parse(typeof(Printer3dType), p.Type.ToString()),
                    }).ToList()
                }.View;
                PrinterViews.SortDescriptions.Add(new SortDescription(nameof(PrinterViewInfo.Group), ListSortDirection.Ascending));
                PrinterViews.GroupDescriptions.Add(new PropertyGroupDescription(nameof(PrinterViewInfo.Group)));
            });
        }

        public async Task OnViewVisibleAsync()
        {
            await Task.Run(async () =>
            {
                //await LoadPrintersAction();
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
