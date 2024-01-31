using AndreasReitberger.Print3d.SQLite;
using MahApps.Metro.Controls.Dialogs;
using MahApps.Metro.IconPacks;
using MahApps.Metro.SimpleChildWindow;
using PrintCostCalculator3d.Models.Database;
using PrintCostCalculator3d.Models.Dispatch;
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
    class SettingsPrintersViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

        #region Manufacturer
        ObservableCollection<Manufacturer> _manufacturers = new();
        public ObservableCollection<Manufacturer> Manufacturers
        {
            get => _manufacturers;
            set
            {
                if (value == _manufacturers)
                    return;
                _manufacturers = value;
                OnPropertyChanged();
            }
        }

        Manufacturer _selectedManufacturer;
        public Manufacturer SelectedManufacturer
        {
            get => _selectedManufacturer;
            set
            {
                if (value == _selectedManufacturer)
                    return;

                _selectedManufacturer = value;
                OnPropertyChanged();
            }
        }

        IList _selectedManufacturers = new ArrayList();
        public IList SelectedManufacturers
        {
            get => _selectedManufacturers;
            set
            {
                if (value == _selectedManufacturers)
                    return;
                _selectedManufacturers = value;
                OnPropertyChanged();
            }
        }

        public ICollectionView ManufacturerViews
        {
            get => _ManufacturerViews;
            set
            {
                if (_ManufacturerViews != value)
                {
                    _ManufacturerViews = value;
                    OnPropertyChanged();
                }
            }
        }
        ICollectionView _ManufacturerViews;

        #endregion

        #region Suppliers
        ObservableCollection<Supplier> _suppliers = new();
        public ObservableCollection<Supplier> Suppliers
        {
            get => _suppliers;
            set
            {
                if (value == _suppliers)
                    return;
                _suppliers = value;
                OnPropertyChanged();
            }
        }

        Supplier _selectedSupplier;
        public Supplier SelectedSupplier
        {
            get => _selectedSupplier;
            set
            {
                if (value == _selectedSupplier)
                    return;

                _selectedSupplier = value;
                OnPropertyChanged();
            }
        }

        IList _selectedSuppliers = new ArrayList();
        public IList SelectedSuppliers
        {
            get => _selectedSuppliers;
            set
            {
                if (value == _selectedSuppliers)
                    return;

                _selectedSuppliers = value;
                OnPropertyChanged();
            }
        }

        public ICollectionView SupplierViews
        {
            get => _supplierViews;
            set
            {
                if (_supplierViews != value)
                {
                    _supplierViews = value;
                    OnPropertyChanged();
                }
            }
        }
        ICollectionView _supplierViews;
        #endregion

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
        #endregion   

        #region Search
        string _searchManufacturer = string.Empty;
        public string SearchManufacturer
        {
            get => _searchManufacturer;
            set
            {
                if (_searchManufacturer != value)
                {
                    _searchManufacturer = value;

                    if (ManufacturerViews == null) return;
                    ManufacturerViews.Refresh();

                    ICollectionView view = CollectionViewSource.GetDefaultView(ManufacturerViews);
                    IEqualityComparer<String> comparer = StringComparer.InvariantCultureIgnoreCase;
                    view.Filter = o =>
                    {
                        Manufacturer p = o as Manufacturer;
                        string[] patterns = _searchManufacturer.ToLower().Split(new string[] { " " }, StringSplitOptions.RemoveEmptyEntries);
                        if (patterns.Length == 1 || patterns.Length == 0)
                            return p.Name.ToLower().Contains(_searchManufacturer.ToLower());
                        else
                        {
                            return patterns.Any(p.Name.ToLower().Contains) || patterns.Any(p.DebitorNumber.ToLower().Contains);
                        }
                    };
                    OnPropertyChanged();
                }
            }
        }

        string _searchSupplier = string.Empty;
        public string SearchSupplier
        {
            get => _searchSupplier;
            set
            {
                if (_searchSupplier != value)
                {
                    _searchSupplier = value;

                    if (SupplierViews == null) return;

                    SupplierViews.Refresh();

                    ICollectionView view = CollectionViewSource.GetDefaultView(SupplierViews);
                    IEqualityComparer<String> comparer = StringComparer.InvariantCultureIgnoreCase;
                    view.Filter = o =>
                    {
                        Supplier p = o as Supplier;
                        string[] patterns = _searchSupplier.ToLower().Split(new string[] { " " }, StringSplitOptions.RemoveEmptyEntries);
                        if (patterns.Length == 1 || patterns.Length == 0)
                            return p.Name.ToLower().Contains(_searchSupplier.ToLower());
                        else
                        {
                            return patterns.Any(p.Name.ToLower().Contains) || patterns.Any(p.DebitorNumber.ToLower().Contains);
                        }
                    };
                    OnPropertyChanged();
                }
            }
        }
        #endregion

        #region Constructor, LoadSettings
        public SettingsPrintersViewModel(IDialogCoordinator instance)
        {
            _dialogCoordinator = instance;
            //Task.Run(async () => await OnViewVisibleAsync());
        }
        #endregion

        #region Methods
        void CreateManufacturerViewInfos()
        {
            DispatchManager.UpdateUIThreadSave(() =>
            {
                Canvas c = new();
                _ = c.Children.Add(new PackIconMaterial { Kind = PackIconMaterialKind.Factory });
                ManufacturerViews = new CollectionViewSource
                {
                    Source = Manufacturers.ToList()
                }.View;
                ManufacturerViews.SortDescriptions.Add(new SortDescription(nameof(Manufacturer.Name), ListSortDirection.Ascending));
                ManufacturerViews.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Manufacturer.IsActive)));
            });
        }
        void CreateSupplierViewInfos()
        {
            DispatchManager.UpdateUIThreadSave(() =>
            {
                Canvas c = new();
                _ = c.Children.Add(new PackIconMaterial { Kind = PackIconMaterialKind.Store });
                SupplierViews = new CollectionViewSource
                {
                    Source = Suppliers.ToList()
                }.View;
                SupplierViews.SortDescriptions.Add(new SortDescription(nameof(Supplier.Name), ListSortDirection.Ascending));
                SupplierViews.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Supplier.IsActive)));
            });
        }
        #endregion

        #region ICommands & Actions

        #region Database
        public ICommand LoadDatabaseSettingsCommand => new RelayCommand(async (p) => await LoadDatabaseSettingsAction());
        async Task LoadDatabaseSettingsAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                List<Task> tasks = new()
                {
                    LoadManufacturersAction(),
                    LoadSuppliersAction(),
                };
                await Task.WhenAll(tasks);
                LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(SettingsPrintersViewModel));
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

        public ICommand LoadManufacturersCommand => new RelayCommand(async (p) => await LoadManufacturersAction());
        async Task LoadManufacturersAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                await Task.Run(async () =>
                {
                    List<Manufacturer> manufacturers = await DatabaseHandler.Instance.GetManufacturersWithChildrenAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Manufacturers = new ObservableCollection<Manufacturer>(manufacturers) ?? new();
                        CreateManufacturerViewInfos();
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

        public ICommand LoadSuppliersCommand => new RelayCommand(async (p) => await LoadSuppliersAction());
        async Task LoadSuppliersAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                await Task.Run(async () =>
                {
                    List<Supplier> suppliers = await DatabaseHandler.Instance.GetSuppliersWithChildrenAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Suppliers = new ObservableCollection<Supplier>(suppliers) ?? new();
                        CreateSupplierViewInfos();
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

        #region Manufacturer
        public ICommand AddNewManufacturerCommand => new RelayCommand(async (p) => await AddNewManufacturerAction());
        async Task AddNewManufacturerAction()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.NewManufacturer };
                NewManufacturerViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    Manufacturer manufacturer = InstanceConverter.GetManufacturerFromInstance(instance);
                    await DatabaseHandler.Instance.SetManufacturerWithChildrenAsync(manufacturer);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, manufacturer?.Name));
                    await Task.Run(async () => await LoadManufacturersAction());

                }, instance =>
                {
                    _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                _dialogCoordinator
                );
                _dialog.Content = new NewManufacturerDialog()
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

        public ICommand AddNewManufacturerChildWindowCommand => new RelayCommand(async (p) => await AddNewManufacturerChildWindowAction());
        async Task AddNewManufacturerChildWindowAction()
        {
            try
            {
                ChildWindow _childWindow = new()
                {
                    Title = Strings.NewManufacturer,
                    AllowMove = true,
                    ShowCloseButton = false,
                    CloseByEscape = false,
                    IsModal = true,
                    OverlayBrush = new SolidColorBrush() { Opacity = 0.7, Color = (Color)Application.Current.Resources["MahApps.Colors.Gray2"] },
                    Padding = new Thickness(50),
                };
                NewManufacturerViewModel newViewModel = new(async instance =>
                {
                    _ = _childWindow.Close();
                    Manufacturer manufacturer = InstanceConverter.GetManufacturerFromInstance(instance);

                    await DatabaseHandler.Instance.SetManufacturerWithChildrenAsync(manufacturer);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, manufacturer?.Name));
                    // Refresh
                    await Task.Run(async () => await LoadManufacturersAction());
                }, instance =>
                {
                    _childWindow.Close();
                },
                    _dialogCoordinator
                );

                _childWindow.Content = new NewManufacturerDialog()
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

        public ICommand DeleteSelectedManufacturersCommand => new RelayCommand(async (p) => await DeleteSelectedManufacturersAction(), p => DeleteSelectedManufacturersCommand_CanExecute());
        bool DeleteSelectedManufacturersCommand_CanExecute()
        {
            return SelectedManufacturers?.Count > 0;
        }
        async Task DeleteSelectedManufacturersAction()
        {
            try
            {
                MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                       string.Format(Strings.DialogDeleteSelectionFormatedHeadline, Strings.Manufacturers),
                       string.Format(Strings.DialogDeleteSelectionFormatedContent, Strings.Manufacturers),
                       MessageDialogStyle.AffirmativeAndNegative
                       );
                if (res == MessageDialogResult.Affirmative)
                {
                    //var selectedPrinters = SelectedPrintersView;
                    //foreach (PrinterViewInfo printer in selectedPrinters)
                    IList collection = new ArrayList(SelectedManufacturers);
                    for (int i = 0; i < collection.Count; i++)
                    {
                        if (collection[i] is not Manufacturer obj)
                        {
                            continue;
                        }
                        await DatabaseHandler.Instance.DeleteManufacturerAsync(obj);
                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, obj?.Name));
                        //_ = Manufacturers.Remove(obj);
                    }
                    // Refresh
                    await Task.Run(async () => await LoadManufacturersAction());
                    //OnPropertyChanged(nameof(Manufacturers));
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand EditSelectedManufacturerCommand => new RelayCommand(async (p) => await EditSelectedManufacturerAction(), p => EditSelectedManufacturerCommand_CanExecute());
        bool EditSelectedManufacturerCommand_CanExecute()
        {
            return SelectedManufacturer != null && SelectedManufacturers?.Count == 1;
        }
        async Task EditSelectedManufacturerAction()
        {
            try
            {
                Manufacturer selection = SelectedManufacturer;
                CustomDialog _dialog = new() { Title = Strings.EditManufacturer };
                NewManufacturerViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    Manufacturer manufacturer = InstanceConverter.GetManufacturerFromInstance(instance);

                    await DatabaseHandler.Instance.SetManufacturerWithChildrenAsync(manufacturer);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventEditedItemFormated, selection?.Name, manufacturer?.Name));
                    // Refresh
                    await Task.Run(async () => await LoadManufacturersAction());
                }, instance =>
                {
                    _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                _dialogCoordinator,
                selection
                );

                _dialog.Content = new NewManufacturerDialog()
                {
                    DataContext = newViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
                await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogExceptionHeadline,
                    string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                    );
            }
        }

        // Template commands
        public ICommand DeleteManufacturerCommand => new RelayCommand(async (p) => await DeleteManufacturerAction(p));
        async Task DeleteManufacturerAction(object p)
        {
            try
            {
                if (p is Manufacturer manufacturer)
                {
                    MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogDeleteManufacturerHeadline,
                        string.Format(Strings.DialogDeleteManufacturerFormatedContent, manufacturer.Name),
                        MessageDialogStyle.AffirmativeAndNegative
                        );
                    if (res == MessageDialogResult.Affirmative)
                    {
                        //_ = Manufacturers.Remove(manufacturer);
                        await DatabaseHandler.Instance.DeleteManufacturerAsync(manufacturer);
                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, manufacturer.Name));

                        // Refresh
                        await Task.Run(async () => await LoadManufacturersAction());
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand DuplicateManufacturerCommand => new RelayCommand(async (p) => await DuplicateManufacturerAction(p));
        async Task DuplicateManufacturerAction(object p)
        {
            try
            {
                if (p is Manufacturer manufacturer)
                {
                    IEnumerable<Manufacturer> duplicates = Manufacturers.Where(mat => mat.Name.StartsWith(manufacturer.Name.Split('_')[0]));

                    Manufacturer newManufacturer = (Manufacturer)manufacturer.Clone();
                    newManufacturer.Id = Guid.NewGuid();
                    newManufacturer.Name = string.Format("{0}_{1}", newManufacturer.Name.Split('_')[0], duplicates.Count());

                    await DatabaseHandler.Instance.SetManufacturerWithChildrenAsync(newManufacturer);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, newManufacturer.Name));

                    // Refresh
                    await Task.Run(async () => await LoadManufacturersAction());
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand EditManufacturerCommand => new RelayCommand(async (p) => await EditManufacturerAction(p));
        async Task EditManufacturerAction(object material)
        {
            try
            {
                if (material is not Manufacturer selectedManufacturer)
                {
                    return;
                }
                CustomDialog _dialog = new() { Title = Strings.EditManufacturer };
                NewManufacturerViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    Manufacturer manufacturer = InstanceConverter.GetManufacturerFromInstance(instance);

                    await DatabaseHandler.Instance.SetManufacturerWithChildrenAsync(manufacturer);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventEditedItemFormated, selectedManufacturer?.Name, manufacturer?.Name));
                    // Refresh
                    await Task.Run(async () => await LoadManufacturersAction());
                }, instance =>
                {
                    _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                    _dialogCoordinator,
                    selectedManufacturer
                );

                _dialog.Content = new NewManufacturerDialog()
                {
                    DataContext = newViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
                await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogExceptionHeadline,
                    string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                    );
            }
        }

        #endregion

        #region Supplier
        public ICommand AddNewSupplierCommand => new RelayCommand(async (p) => await AddNewSupplierAction());
        async Task AddNewSupplierAction()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.NewSupplier };
                NewSupplierViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    Supplier supplier = InstanceConverter.GetSupplierFromInstance(instance);
                    await DatabaseHandler.Instance.SetSupplierWithChildrenAsync(supplier);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, supplier?.Name));
                    await Task.Run(async () => await LoadSuppliersAction());
                }, instance =>
                {
                    _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                _dialogCoordinator
                );
                _dialog.Content = new NewSupplierDialog()
                {
                    DataContext = newViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
                await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogExceptionHeadline,
                    string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                    );
            }
        }

        public ICommand AddNewSupplierChildWindowCommand => new RelayCommand(async (p) => await AddNewSupplierChildWindowAction());
        async Task AddNewSupplierChildWindowAction()
        {
            try
            {
                ChildWindow _childWindow = new()
                {
                    Title = Strings.NewSupplier,
                    AllowMove = true,
                    ShowCloseButton = false,
                    CloseByEscape = false,
                    IsModal = true,
                    OverlayBrush = new SolidColorBrush() { Opacity = 0.7, Color = (Color)Application.Current.Resources["MahApps.Colors.Gray2"] },
                    Padding = new Thickness(50),
                };
                NewSupplierViewModel newViewModel = new(async instance =>
                {
                    _ = _childWindow.Close();
                    Supplier supplier = InstanceConverter.GetSupplierFromInstance(instance);
                    await DatabaseHandler.Instance.SetSupplierWithChildrenAsync(supplier);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, supplier?.Name));
                    await Task.Run(async () => await LoadSuppliersAction());
                }, instance =>
                {
                    _childWindow.Close();
                },
                    _dialogCoordinator
                );
                _childWindow.Content = new NewSupplierDialog()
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

        public ICommand DeleteSelectedSuppliersCommand => new RelayCommand(async (p) => await DeleteSelectedSuppliersAction());
        async Task DeleteSelectedSuppliersAction()
        {
            try
            {
                MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                       string.Format(Strings.DialogDeleteSelectionFormatedHeadline, Strings.Suppliers),
                       string.Format(Strings.DialogDeleteSelectionFormatedContent, Strings.Suppliers),
                       MessageDialogStyle.AffirmativeAndNegative
                       );
                if (res == MessageDialogResult.Affirmative)
                {
                    IList collection = new ArrayList(SelectedSuppliers);
                    for (int i = 0; i < collection.Count; i++)
                    {
                        if (collection[i] is not Supplier obj)
                        {
                            continue;
                        }
                        await DatabaseHandler.Instance.DeleteSupplierAsync(obj);
                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, obj.Name));
                    }
                    await Task.Run(async () => await LoadSuppliersAction());
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand EditSelectedSupplierCommand => new RelayCommand(async (p) => await EditSelectedSupplierAction());
        async Task EditSelectedSupplierAction()
        {
            try
            {
                Supplier selection = SelectedSupplier;
                CustomDialog _dialog = new() { Title = Strings.EditSupplier };
                NewSupplierViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    Supplier supplier = InstanceConverter.GetSupplierFromInstance(instance);
                    await DatabaseHandler.Instance.SetSupplierWithChildrenAsync(supplier);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventEditedItemFormated, selection?.Name, supplier?.Name));
                    await Task.Run(async () => await LoadSuppliersAction());
                }, instance =>
                {
                    _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                _dialogCoordinator,
                selection
                );
                _dialog.Content = new NewSupplierDialog()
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

        // Template commands
        public ICommand DeleteSupplierCommand => new RelayCommand(async (p) => await DeleteSupplierAction(p));
        async Task DeleteSupplierAction(object p)
        {
            try
            {
                if (p is Supplier supplier)
                {
                    MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogDeleteSupplierHeadline,
                        string.Format(Strings.DialogDeleteSupplierFormatedContent, supplier.Name),
                        MessageDialogStyle.AffirmativeAndNegative
                        );
                    if (res == MessageDialogResult.Affirmative)
                    {
                        await DatabaseHandler.Instance.DeleteSupplierAsync(supplier);
                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, supplier.Name));
                        await Task.Run(async () => await LoadSuppliersAction());
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand DuplicateSupplierCommand => new RelayCommand(async (p) => await DuplicateSupplierAction(p));
        async Task DuplicateSupplierAction(object p)
        {
            try
            {
                if (p is Supplier supplier)
                {
                    IEnumerable<Supplier> duplicates = Suppliers.Where(mat => mat.Name.StartsWith(supplier.Name.Split('_')[0]));

                    Supplier newSupplier = (Supplier)supplier.Clone();
                    newSupplier.Id = Guid.NewGuid();
                    newSupplier.Name = string.Format("{0}_{1}", newSupplier.Name.Split('_')[0], duplicates.Count());

                    await DatabaseHandler.Instance.SetSupplierWithChildrenAsync(newSupplier);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, newSupplier.Name));
                    await Task.Run(async () => await LoadSuppliersAction());
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand EditSupplierCommand => new RelayCommand(async (p) => await EditSupplierAction(p));
        async Task EditSupplierAction(object supplier)
        {
            try
            {
                if (supplier is not Supplier selectedSupplier)
                {
                    return;
                }
                CustomDialog _dialog = new() { Title = Strings.EditSupplier };
                NewSupplierViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    Supplier supplier = InstanceConverter.GetSupplierFromInstance(instance);
                    await DatabaseHandler.Instance.SetSupplierWithChildrenAsync(supplier);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, supplier?.Name));
                    await Task.Run(async () => await LoadSuppliersAction());
                }, instance =>
                {
                    _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                    _dialogCoordinator,
                    selectedSupplier
                );
                _dialog.Content = new NewSupplierDialog()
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
