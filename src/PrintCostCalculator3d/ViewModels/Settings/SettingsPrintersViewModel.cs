using CommunityToolkit.Mvvm.Input;
using MahApps.Metro.Controls.Dialogs;
using MahApps.Metro.IconPacks;
using MahApps.Metro.Controls;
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

namespace PrintCostCalculator3d.ViewModels
{
    public partial class SettingsPrintersViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

        #region Manufacturer

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(EditSelectedManufacturerCommand))]
        public partial Manufacturer? SelectedManufacturer { get; set; }

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(DeleteSelectedManufacturersCommand))]
        [NotifyCanExecuteChangedFor(nameof(EditSelectedManufacturerCommand))]
        public partial IList SelectedManufacturers { get; set; } = new ArrayList();

        [ObservableProperty]
        public partial ICollectionView? ManufacturerViews { get; set; }

        #endregion

        #region Suppliers

        [ObservableProperty]
        public partial ObservableCollection<Supplier> Suppliers { get; set; } = [];

        [ObservableProperty]
        public partial Supplier? SelectedSupplier { get; set; }

        [ObservableProperty]
        public partial IList SelectedSuppliers { get; set; } = new ArrayList();

        [ObservableProperty]
        public partial ICollectionView? SupplierViews { get; set; }
        #endregion

        [ObservableProperty]
        public partial bool RestartRequired { get; set; }

        #endregion

        #region Search

        [ObservableProperty]
        public partial string SearchManufacturer { get; set; } = string.Empty;

        partial void OnSearchManufacturerChanged(string value)
        {
            ManufacturerViews?.Refresh();

            ICollectionView view = CollectionViewSource.GetDefaultView(ManufacturerViews);
            IEqualityComparer<String> comparer = StringComparer.InvariantCultureIgnoreCase;
            view.Filter = o =>
            {
                if (o is not Manufacturer p) return false;
                string[] patterns = value.ToLower().Split(new string[] { " " }, StringSplitOptions.RemoveEmptyEntries);
                if (patterns.Length == 1 || patterns.Length == 0)
                    return p.Name.ToLower().Contains(value.ToLower());
                else
                {
                    return patterns.Any(p.Name.ToLower().Contains) || patterns.Any(p.DebitorNumber.ToLower().Contains);
                }
            };
        }

        [ObservableProperty]
        public partial string SearchSupplier { get; set; } = string.Empty;

        partial void OnSearchSupplierChanged(string value)
        {
            SupplierViews?.Refresh();

            ICollectionView view = CollectionViewSource.GetDefaultView(SupplierViews);
            IEqualityComparer<String> comparer = StringComparer.InvariantCultureIgnoreCase;
            view.Filter = o =>
            {
                if (o is not Supplier p) return false;
                string[] patterns = value.ToLower().Split(new string[] { " " }, StringSplitOptions.RemoveEmptyEntries);
                if (patterns.Length == 1 || patterns.Length == 0)
                    return p.Name.ToLower().Contains(value.ToLower());
                else
                {
                    return patterns.Any(p.Name.ToLower().Contains) || patterns.Any(p.DebitorNumber.ToLower().Contains);
                }
            };
        }

        #endregion

        #region Constructor, LoadSettings
        public SettingsPrintersViewModel(IDialogCoordinator instance)
        {
            _dialogCoordinator = instance;
#if OpenSource
            IsLicenseValid = true;
#else
            IsLicenseValid = LicenseManager.LicensesIsValid;
            //LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
#endif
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
        //public ICommand LoadDatabaseSettingsCommand => new RelayCommand(async (p) => await LoadDatabaseSettings());
        [RelayCommand]
        async Task LoadDatabaseSettings()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                List<Task> tasks =
                [
                    LoadManufacturersView(),
                    LoadSuppliersView(),
                ];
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

        //public ICommand LoadManufacturersCommand => new RelayCommand(async (p) => await LoadManufacturersView());
        [RelayCommand]
        async Task LoadManufacturersView()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                await Task.Run(async () =>
                {
                    List<Manufacturer> manufacturers = await DatabaseHandler.Instance.GetManufacturersWithChildrenAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Manufacturers = new ObservableCollection<Manufacturer>(manufacturers) ?? [];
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

        //public ICommand LoadSuppliersCommand => new RelayCommand(async (p) => await LoadSuppliersView());
        [RelayCommand]
        async Task LoadSuppliersView()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                await Task.Run(async () =>
                {
                    List<Supplier> suppliers = await DatabaseHandler.Instance.GetSuppliersWithChildrenAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Suppliers = new ObservableCollection<Supplier>(suppliers) ?? [];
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
        //public ICommand AddNewManufacturerCommand => new RelayCommand(async (p) => await AddNewManufacturer());
        [RelayCommand]
        async Task AddNewManufacturer()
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
                    await Task.Run(async () => await LoadManufacturersView());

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

        //public ICommand AddNewManufacturerChildWindowCommand => new RelayCommand(async (p) => await AddNewManufacturerChildWindow());
        [RelayCommand]
        async Task AddNewManufacturerChildWindow()
        {
            try
            {
                ChildWindow _childWindow = new()
                {
                    Title = Strings.NewManufacturer,
                    AllowMove = true,
                    ShowTitleBarCloseButton = false,
                    CloseByEscape = false,
                    IsModal = true,
                    OverlayBrush = new SolidColorBrush() { Opacity = 0.7, Color = (Color)Application.Current.Resources["MahApps.Colors.Gray2"] },
                    Padding = new Thickness(50),
                };
                NewManufacturerViewModel newViewModel = new(async instance =>
                {
                    _childWindow.Close();
                    Manufacturer manufacturer = InstanceConverter.GetManufacturerFromInstance(instance);

                    await DatabaseHandler.Instance.SetManufacturerWithChildrenAsync(manufacturer);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, manufacturer?.Name));
                    // Refresh
                    await Task.Run(async () => await LoadManufacturersView());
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

        //public ICommand DeleteSelectedManufacturersCommand => new RelayCommand(async (p) => await DeleteSelectedManufacturers(), p => DeleteSelectedManufacturersCommand_CanExecute());
        bool DeleteSelectedManufacturersCommand_CanExecute() => SelectedManufacturers?.Count > 0;
        [RelayCommand(CanExecute = nameof(DeleteSelectedManufacturersCommand_CanExecute))]
        async Task DeleteSelectedManufacturers()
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
                    await Task.Run(LoadManufacturersView);
                    //OnPropertyChanged(nameof(Manufacturers));
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand EditSelectedManufacturerCommand => new RelayCommand(async (p) => await EditSelectedManufacturer(), p => EditSelectedManufacturerCommand_CanExecute());
        bool EditSelectedManufacturerCommand_CanExecute() => SelectedManufacturer is not null && SelectedManufacturers?.Count == 1;
        [RelayCommand(CanExecute = nameof(EditSelectedManufacturerCommand_CanExecute))]
        async Task EditSelectedManufacturer()
        {
            try
            {
                Manufacturer? selection = SelectedManufacturer;
                CustomDialog _dialog = new() { Title = Strings.EditManufacturer };
                NewManufacturerViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    Manufacturer manufacturer = InstanceConverter.GetManufacturerFromInstance(instance);

                    await DatabaseHandler.Instance.SetManufacturerWithChildrenAsync(manufacturer);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventEditedItemFormated, selection?.Name, manufacturer?.Name));
                    // Refresh
                    await Task.Run(async () => await LoadManufacturersView());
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
        //public ICommand DeleteManufacturerCommand => new RelayCommand(async (p) => await DeleteManufacturerAction(p));
        [RelayCommand]
        async Task DeleteManufacturer(object p)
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
                        await Task.Run(LoadManufacturersView);
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand DuplicateManufacturerCommand => new RelayCommand(async (p) => await DuplicateManufacturerAction(p));
        [RelayCommand]
        async Task DuplicateManufacturer(object p)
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
                    await Task.Run(LoadManufacturersView);
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand EditManufacturerCommand => new RelayCommand(async (p) => await EditManufacturerAction(p));
        [RelayCommand]
        async Task EditManufacturer(object material)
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
                    await Task.Run(async () => await LoadManufacturersView());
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
        //public ICommand AddNewSupplierCommand => new RelayCommand(async (p) => await AddNewSupplier());
        [RelayCommand]
        async Task AddNewSupplier()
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
                    await Task.Run(async () => await LoadSuppliersView());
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

        //public ICommand AddNewSupplierChildWindowCommand => new RelayCommand(async (p) => await AddNewSupplierChildWindow());
        [RelayCommand]
        async Task AddNewSupplierChildWindow()
        {
            try
            {
                ChildWindow _childWindow = new()
                {
                    Title = Strings.NewSupplier,
                    AllowMove = true,
                    ShowTitleBarCloseButton = false,
                    CloseByEscape = false,
                    IsModal = true,
                    OverlayBrush = new SolidColorBrush() { Opacity = 0.7, Color = (Color)Application.Current.Resources["MahApps.Colors.Gray2"] },
                    Padding = new Thickness(50),
                };
                NewSupplierViewModel newViewModel = new(async instance =>
                {
                    _childWindow.Close();
                    Supplier supplier = InstanceConverter.GetSupplierFromInstance(instance);
                    await DatabaseHandler.Instance.SetSupplierWithChildrenAsync(supplier);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, supplier?.Name));
                    await Task.Run(async () => await LoadSuppliersView());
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

        //public ICommand DeleteSelectedSuppliersCommand => new RelayCommand(async (p) => await DeleteSelectedSuppliers());
        [RelayCommand]
        async Task DeleteSelectedSuppliers()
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
                    await Task.Run(LoadSuppliersView);
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand EditSelectedSupplierCommand => new RelayCommand(async (p) => await EditSelectedSupplier());
        [RelayCommand]
        async Task EditSelectedSupplier()
        {
            try
            {
                Supplier? selection = SelectedSupplier;
                CustomDialog _dialog = new() { Title = Strings.EditSupplier };
                NewSupplierViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    Supplier supplier = InstanceConverter.GetSupplierFromInstance(instance);
                    await DatabaseHandler.Instance.SetSupplierWithChildrenAsync(supplier);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventEditedItemFormated, selection?.Name, supplier?.Name));
                    await Task.Run(async () => await LoadSuppliersView());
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
        //public ICommand DeleteSupplierCommand => new RelayCommand(async (p) => await DeleteSupplierAction(p));
        [RelayCommand]
        async Task DeleteSupplier(object p)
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
                        await Task.Run(LoadSuppliersView);
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand DuplicateSupplierCommand => new RelayCommand(async (p) => await DuplicateSupplierAction(p));
        [RelayCommand]
        async Task DuplicateSupplier(object p)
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
                    await Task.Run(LoadSuppliersView);
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand EditSupplierCommand => new RelayCommand(async (p) => await EditSupplierAction(p));
        [RelayCommand]
        async Task EditSupplier(object supplier)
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
                    await Task.Run(async () => await LoadSuppliersView());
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
