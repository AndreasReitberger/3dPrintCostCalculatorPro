using MahApps.Metro.Controls.Dialogs;
using MahApps.Metro.SimpleChildWindow;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Dispatch;
using PrintCostCalculator3d.Models.Files;
using PrintCostCalculator3d.Models.Syncfusion;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using PrintCostCalculator3d.ViewModels.Dialogs;
using PrintCostCalculator3d.Views.Dialogs;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using EventManager = PrintCostCalculator3d.Models.EventLogger.EventManager;

namespace PrintCostCalculator3d.ViewModels.Printing3d
{
    public class CustomerViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

        ObservableCollection<Customer3d> _customers = new();
        public ObservableCollection<Customer3d> Customers
        {
            get => _customers;
            set
            {
                if (_customers == value) return;
                _customers = value;
                OnPropertyChanged();
            }
        }

        public ICollectionView CustomerViews
        {
            get => _customerViews;
            set
            {
                if (_customerViews != value)
                {
                    _customerViews = value;
                    OnPropertyChanged();
                }
            }
        }
        ICollectionView _customerViews;

        Customer3d _selectedCustomer;
        public Customer3d SelectedCustomer
        {
            get => _selectedCustomer;
            set
            {
                if (_selectedCustomer != value)
                {
                    _selectedCustomer = value;
                    OnPropertyChanged();
                }
            }
        }

        IList _selectedCustomers = new ArrayList();
        public IList SelectedCustomers
        {
            get => _selectedCustomers;
            set
            {
                if (Equals(value, _selectedCustomers))
                {
                    return;
                }
                _selectedCustomers = value;
                OnPropertyChanged();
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

        #region Search
        string _searchText = string.Empty;
        public string SearchText
        {
            get => _searchText;
            set
            {
                if (_searchText == value) return;
                _searchText = value;
                UpdateSearchFilter();
                OnPropertyChanged();
            }
        }
        #endregion

        #region Constructor, LoadSettings
        public CustomerViewModel(IDialogCoordinator dialog)
        {
            _dialogCoordinator = dialog;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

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
                    LoadCustomersAction(),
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
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(CustomerViewModel));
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

        public ICommand LoadCustomersCommand => new RelayCommand(async (p) => await LoadCustomersAction());
        async Task LoadCustomersAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                await Task.Run(async () =>
                {
                    List<Customer3d> customers = await DatabaseHandler.Instance.GetCustomersWithChildrenAsync();
                    //var addresses = await DatabaseHandler.Instance.GetAddressesAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Customers = new ObservableCollection<Customer3d>(customers) ?? new();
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

        public ICommand AddNewCustomerCommand => new RelayCommand(async (p) => await AddNewCustomerAction());
        async Task AddNewCustomerAction()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.NewCustomer };
                NewCustomerDialogViewModel dialogViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    Customer3d customer = InstanceConverter.GetCustomerFromInstance(instance);

                    await DatabaseHandler.Instance.SetCustomerWithChildrenAsync(customer);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, customer?.Name));

                    // Refresh list
                    await Task.Run(async () => await LoadCustomersAction());

                }, instance =>
                {
                    _ = _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                _dialogCoordinator
                );

                _dialog.Content = new NewCustomerDialog()
                {
                    DataContext = dialogViewModel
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

        public ICommand ExportAllCustomersCommand => new RelayCommand(async (p) => await ExportAllCustomersAction(p));
        async Task ExportAllCustomersAction(object parameter)
        {
            try
            {
                string targetFile = Strings.ExcelFile;
                bool asPdf = false;
                if (parameter is string target)
                {
                    switch (target)
                    {
                        case "excel":
                            targetFile = Strings.ExcelFile;
                            asPdf = false;
                            break;
                        case "pdf":
                            targetFile = Strings.PdfFile;
                            asPdf = true;
                            break;
                        default:
                            break;
                    }
                }
                MessageDialogResult result = await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogExportCustomersHeadline,
                    string.Format(Strings.DialogExportToFileSucceededForamtedContent, targetFile),
                    MessageDialogStyle.AffirmativeAndNegative,
                    new MetroDialogSettings()
                    {
                        AffirmativeButtonText = Strings.Export,
                        NegativeButtonText = Strings.Cancel,
                    });
                if (result == MessageDialogResult.Affirmative)
                {
                    string path = FileManager.SaveFile(StaticStrings.FilterExcelFile);
                    if (!string.IsNullOrEmpty(path))
                    {
                        bool completed = ExcelHandler.ExportCustomers(Customers, path, CultureInfo.CurrentCulture, asPdf);
                        if (completed)
                        {
                            var res = await _dialogCoordinator.ShowMessageAsync(this,
                                Strings.DialogExportToFileSucceededHeadline,
                                string.Format(Strings.DialogExportToFileSucceededForamtedContent, path),
                                MessageDialogStyle.AffirmativeAndNegativeAndSingleAuxiliary,
                                new MetroDialogSettings()
                                {
                                    AffirmativeButtonText = Strings.OpenFile,
                                    FirstAuxiliaryButtonText = Strings.OpenFolder,
                                    NegativeButtonText = Strings.Close
                                });
                            if (res == MessageDialogResult.Affirmative)
                            {
                                FileManager.OpenFileOrParentFolder(path);
                            }
                            else if (res == MessageDialogResult.FirstAuxiliary)
                            {
                                FileManager.OpenFileOrParentFolder(path, true);
                            }
                        }
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand AddNewCustomerChildWindowCommand => new RelayCommand(async (p) => await AddNewCustomerChildWindowAction());
        async Task AddNewCustomerChildWindowAction()
        {
            try
            {
                ChildWindow _childWindow = new()
                {
                    Title = Strings.NewCustomer,
                    AllowMove = true,
                    ShowCloseButton = false,
                    CloseByEscape = false,
                    IsModal = true,
                    OverlayBrush = new SolidColorBrush() { Opacity = 0.7, Color = (Color)Application.Current.Resources["MahApps.Colors.Gray2"] },
                    Padding = new(50),
                };
                NewCustomerDialogViewModel dialogViewModel = new(async instance =>
                {
                    _ = _childWindow.Close();
                    await DatabaseHandler.Instance
                        .SetCustomerWithChildrenAsync(InstanceConverter.GetCustomerFromInstance(instance));
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, Customers[Customers.Count - 1].Name));

                    // Refresh list
                    await Task.Run(async () => await LoadCustomersAction());
                }, instance =>
                {
                    _ = _childWindow.Close();
                },
                    _dialogCoordinator
                );

                _childWindow.Content = new NewCustomerDialog()
                {
                    DataContext = dialogViewModel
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

        public ICommand DeleteCustomerCommand => new RelayCommand(async (p) => await DeleteCustomerAction(p));
        async Task DeleteCustomerAction(object parameter)
        {
            try
            {
                if (parameter is Customer3d customer)
                {
                    MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogDeleteHeadline,
                        string.Format(Strings.DialogDeleteSelectionFormatedContent, customer),
                        MessageDialogStyle.AffirmativeAndNegative
                        );
                    if (res == MessageDialogResult.Affirmative)
                    {
                        await DatabaseHandler.Instance.DeleteCustomerAsync(customer);
                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, customer.Name));
                        // Refresh customers
                        await Task.Run(async () => await LoadCustomersAction());
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand DeleteCustomersCommand => new RelayCommand(async (p) => await DeleteCustomersAction(p));
        async Task DeleteCustomersAction(object parameters)
        {
            try
            {
                //var type = items.GetType();
                if (parameters is IList<Customer3d> customers)
                {
                    MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogDeletePrinterHeadline, Strings.DialogDeletePrinterContent,
                        MessageDialogStyle.AffirmativeAndNegative
                        );
                    if (res == MessageDialogResult.Affirmative)
                    {
                        //foreach (_3dPrinterModel printer in printers)
                        await DatabaseHandler.Instance.DeleteCustomersAsync(customers?.ToList());
                        for (int i = 0; i < customers.Count; i++)
                        {
                            Customer3d printer = customers[i];
                            LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, printer.Name));
                        }
                        // Refresh customers
                        await Task.Run(async () => await LoadCustomersAction());
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand DeleteSelectedCustomersCommand => new RelayCommand(async (p) => await DeleteSelectedCustomersAction(), p => DeleteSelectedCustomersCommand_CanExecute());
        bool DeleteSelectedCustomersCommand_CanExecute() => SelectedCustomers != null;
        async Task DeleteSelectedCustomersAction()
        {
            try
            {
                MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                       Strings.DialogDeleteSelectedPrintersHeadline, Strings.DialogDeleteSelectedPrintersContent,
                       MessageDialogStyle.AffirmativeAndNegative
                       );
                if (res == MessageDialogResult.Affirmative)
                {
                    IList collection = new ArrayList(SelectedCustomers);
                    for (int i = 0; i < collection.Count; i++)
                    {
                        if (collection[i] is not Customer3d obj)
                        {
                            continue;
                        }
                        await DatabaseHandler.Instance.DeleteCustomerAsync(obj);
                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, obj.Name));
                    }
                    // Refresh customers
                    await Task.Run(async () => await LoadCustomersAction());
                    OnPropertyChanged(nameof(Customers));
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand EditSelectedCustomerCommand => new RelayCommand(async (p) => await EditSelectedCustomerAction(), p => EditSelectedCustomerCommand_CanExecute());
        bool EditSelectedCustomerCommand_CanExecute() => SelectedCustomer != null;
        async Task EditSelectedCustomerAction()
        {
            try
            {
                Customer3d selectedCustomer = SelectedCustomer;
                CustomDialog _dialog = new() { Title = Strings.EditCustomer };
                NewCustomerDialogViewModel dialogViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);

                    Customer3d customer = InstanceConverter.GetCustomerFromInstance(instance);
                    await DatabaseHandler.Instance.SetCustomerWithChildrenAsync(customer);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, selectedCustomer, customer?.Name));
                    // Refresh
                    await Task.Run(async () => await LoadCustomersAction());

                }, instance =>
                {
                    _ = _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                _dialogCoordinator,
                selectedCustomer
                );

                _dialog.Content = new NewCustomerDialog()
                {
                    DataContext = dialogViewModel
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
        public ICommand EditCustomerCommand => new RelayCommand(async (p) => await EditCustomerAction(p));
        async Task EditCustomerAction(object parameter)
        {
            try
            {
                if (parameter is not Customer3d selectedCustomer)
                {
                    return;
                }
                CustomDialog _dialog = new() { Title = Strings.EditPrinter };
                NewCustomerDialogViewModel dialogViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);

                    Customer3d customer = InstanceConverter.GetCustomerFromInstance(instance);
                    await DatabaseHandler.Instance.SetCustomerWithChildrenAsync(customer);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, selectedCustomer, customer?.Name));
                    // Refresh
                    await Task.Run(async () => await LoadCustomersAction());

                }, instance =>
                {
                    _ = _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                _dialogCoordinator,
                selectedCustomer
                );
                _dialog.Content = new NewCustomerDialog()
                {
                    DataContext = dialogViewModel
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

        #region Methods

        void UpdateSearchFilter()
        {
            try
            {
                if (CustomerViews == null) return;
                CustomerViews.Refresh();

                ICollectionView view = CollectionViewSource.GetDefaultView(CustomerViews);
                IEqualityComparer<string> comparer = StringComparer.InvariantCultureIgnoreCase;
                view.Filter = o =>
                {
                    Customer3d current = o as Customer3d;
                    List<bool> matches = new();
                    if (!string.IsNullOrEmpty(SearchText))
                    {
                        string[] patterns = _searchText.ToLower().Split(new string[] { ";" }, StringSplitOptions.RemoveEmptyEntries);
                        if (patterns.Length == 1 || patterns.Length == 0)
                        {
                            string cleanedSearchText = patterns.FirstOrDefault() ?? _searchText;
                            matches.Add(current.Id.ToString().ToLower().Contains(cleanedSearchText.ToLower())
                                || current.Name.ToLower().Contains(cleanedSearchText.ToLower())
                                || current.LastName.ToLower().Contains(cleanedSearchText.ToLower())
                                || current.CustomerId.ToLower().Contains(cleanedSearchText.ToLower())
                                || current.MainAddress.ToLower().Contains(cleanedSearchText.ToLower())
                                );
                        }
                        else
                        {
                            matches.Add(patterns.Any(current.Id.ToString().ToLower().Contains)
                                || patterns.Any(current.Name.ToLower().Contains)
                                || patterns.Any(current.LastName.ToLower().Contains)
                                || patterns.Any(current.CustomerId.ToLower().Contains)
                                || patterns.Any(current.MainAddress.ToLower().Contains)
                                );
                        }
                    }
                    // If no filter is applied, all results are true
                    if (matches.Count == 0) return true;
                    // Return true if all cases are matching
                    return matches.All(match => match is true);
                };
                //FilteredCount = view.Cast<object>().Count();
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        void CreateViewInfos()
        {
            DispatchManager.UpdateUIThreadSave(() =>
            {
                //Canvas c = new();
                //_ = c.Children.Add(new PackIconMaterialDesign { Kind = PackIconMaterialDesignKind.PersonOutline });
                CustomerViews = new CollectionViewSource
                {
                    Source = Customers.ToList()
                }.View;
                CustomerViews.SortDescriptions.Add(new SortDescription(nameof(Customer3d.FullName), ListSortDirection.Ascending));
                //CustomerViews.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Customer3d.IsCompany)));
            });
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
