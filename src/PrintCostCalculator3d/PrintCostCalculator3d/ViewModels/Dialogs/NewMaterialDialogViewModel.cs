using AndreasReitberger.Print3d.SQLite.MaterialAdditions;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Views.Dialogs;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Data;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public partial class NewMaterialDialogViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Module
        [ObservableProperty]
        int defaultAttributesTabIndex = 0;

        #endregion

        #region Properties
        [ObservableProperty]
        bool isEdit;

        [ObservableProperty]
        Material3d? _material;

        [ObservableProperty]
        Guid id = Guid.NewGuid();

        [ObservableProperty]
        string name = string.Empty;

        [ObservableProperty]
        string sKU = string.Empty;

        [ObservableProperty]
        double price = 25;

        [ObservableProperty]
        Unit unit = Unit.Kilogram;

        [ObservableProperty]
        double packageSize = 1;

        [ObservableProperty]
        double density = 1.20f;

        [ObservableProperty]
        Material3dType? typeOfMaterial;

        [ObservableProperty]
        Material3dFamily materialFamily = Material3dFamily.Filament;

        [ObservableProperty]
        Manufacturer? manufacturer;

        [ObservableProperty]
        Supplier? supplier;

        [ObservableProperty]
        string linkToReorder = string.Empty;

        [ObservableProperty]
        string attributeName = string.Empty;

        [ObservableProperty]
        double attributeValue = 0;

        [ObservableProperty]
        ObservableCollection<Material3dAttribute> attributes = [];

        [ObservableProperty]
        ObservableCollection<Material3dProcedureAttribute> procedureAttributes = [];

        [ObservableProperty]
        Material3dAttribute? selectedAttribute;

        [ObservableProperty]
        IList selectedAttributes = new ArrayList();

        [ObservableProperty]
        double refreshingRate = 30;

        [ObservableProperty]
        double factorLiterToKg = 1;

        [ObservableProperty]
        string safetyDatasheet = string.Empty;

        [ObservableProperty]
        string technicalDatasheet = string.Empty;

        #endregion

        #region EnumCollections

        #region MaterialFamilies
        [ObservableProperty]
        ObservableCollection<Material3dFamily> materialFamilies = new(
            Enum.GetValues(typeof(Material3dFamily)).Cast<Material3dFamily>().ToList()
            );
        #endregion

        #region Units
        [ObservableProperty]
        ObservableCollection<Unit> units = new(
            Enum.GetValues(typeof(Unit)).Cast<Unit>().ToList()
            );
        #endregion

        #endregion

        #region DefaultAttributes
        [ObservableProperty]
        ObservableCollection<string> defaultAttributes = [];
        partial void OnDefaultAttributesChanged(ObservableCollection<string> value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Material_DefaultAttributes, value);
            }
        }

        #endregion

        #region Settings

        [ObservableProperty]
        ObservableCollection<Supplier> suppliers = [];

        [ObservableProperty]
        ICollectionView? materialTypeViews;
        #endregion

        #region Constructor, LoadSettings

        public NewMaterialDialogViewModel(
            Action<NewMaterialDialogViewModel> saveCommand,
            Action<NewMaterialDialogViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator,
            Material3d? material = null
            )
        {
            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));
            _dialogCoordinator = dialogCoordinator;

            IsEdit = material is not null;
            Material = material;
            try
            {
                Task.Run(async () =>
                {
                    await OnDialogVisibleAsync();
                    LoadItem(material ?? new Material3d());
                });
                LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventViewInitFormated, this.GetType().Name));
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }

        }
        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object? sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
        }
        void Manufacturers_CollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            SettingsManager.Save();
            OnPropertyChanged(nameof(Manufacturers));
        }

        void Suppliers_CollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            SettingsManager.Save();
            OnPropertyChanged(nameof(Suppliers));
        }

        void DefaultAttributes_CollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            SettingsManager.Save();
            OnPropertyChanged(nameof(DefaultAttributes));
        }
        #endregion

        #region Methods
        void LoadItem(Material3d material)
        {
            // Load Id if material is not null
            if (material is not null && material.Id != Guid.Empty)
            {
                Id = material.Id;
            }

            Name = material.Name;
            SKU = material.SKU;
            Price = material.UnitPrice;
            Unit = material.Unit;
            LinkToReorder = material.Uri;
            PackageSize = material.PackageSize;
            Manufacturer = material.Manufacturer;
            Density = material.Density;
            FactorLiterToKg = material.FactorLToKg;
            MaterialFamily = material.MaterialFamily;
            SafetyDatasheet = material.SafetyDatasheet;
            TechnicalDatasheet = material.TechnicalDatasheet;

            TypeOfMaterial = material.TypeOfMaterial;
            Attributes = new ObservableCollection<Material3dAttribute>(material.Attributes);
            if (material.ProcedureAttributes.Count > 0)
            {
                Material3dProcedureAttribute refreshingRatio = material.ProcedureAttributes.FirstOrDefault(attr => attr.Attribute == ProcedureAttribute.MaterialRefreshingRatio);
                if (refreshingRatio is not null)
                {
                    RefreshingRate = refreshingRatio.Value;
                }
            }
            //BuildCollectionView();

            if (SelectedMaterialTypeChangedCommand.CanExecute(MaterialFamily))
            {
                SelectedMaterialTypeChangedCommand.Execute(MaterialFamily);
            }
        }
        void BuildCollectionView()
        {
            MaterialTypeViews = new CollectionViewSource
            {
                Source = MaterialTypes.Select(m => new Material3dType()
                {
                    Id = m.Id,
                    Family = m.Family,
                    Material = m.Material
                }).ToList()
            }.View;
        }
        #endregion

        #region Commands & Actions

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
                    LoadMaterialTypesAction(),
                };
                await Task.WhenAll(tasks);
                await Task.Run(async () =>
                {
                    Dictionary<ApplicationSettingsKey, object> settings = await DatabaseHandler.Instance.GetSettingsDictionaryAsync(new()
                    {
                        ApplicationSettingsKey.Material_DefaultAttributes,

                    });
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            DefaultAttributes = DatabaseHandler.Instance.GetSettingsObject<ObservableCollection<string>>(settings, ApplicationSettingsKey.Material_DefaultAttributes, new());
                            DefaultAttributes.CollectionChanged += DefaultAttributes_CollectionChanged;

                            if (AttributeName == null)
                                AttributeName = DefaultAttributes?.FirstOrDefault();

                            IsLoading = false;
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(NewMaterialDialogViewModel));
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
                        //CreateManufacturerViewInfos();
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
                        //CreateSupplierViewInfos();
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

        public ICommand LoadMaterialTypesCommand => new RelayCommand(async (p) => await LoadMaterialTypesAction());
        async Task LoadMaterialTypesAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                await Task.Run(async () =>
                {
                    List<Material3dType> materialTypes = await DatabaseHandler.Instance.GetMaterialTypesWithChildrenAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        MaterialTypes = new ObservableCollection<Material3dType>(materialTypes) ?? new();
                        BuildCollectionView();
                        SelectedMaterialTypeChangedAction(MaterialFamily);
                        //CreateSupplierViewInfos();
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
        public ICommand NewManufacturerCommand => new RelayCommand(async (p) => await NewManufacturerAction());
        async Task NewManufacturerAction()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.NewManufacturer };
                NewManufacturerViewModel newManufacturerViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);

                    Manufacturer manufacturer = InstanceConverter.GetManufacturerFromInstance(instance);
                    await DatabaseHandler.Instance.SetManufacturerWithChildrenAsync(manufacturer);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, manufacturer?.Name));

                    // Refresh list
                    await Task.Run(async () => await LoadManufacturersAction());
                }, instance =>
                {
                    _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                _dialogCoordinator
                );
                _dialog.Content = new NewManufacturerDialog()
                {
                    DataContext = newManufacturerViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand NewSupplierCommand => new RelayCommand(async (p) => await NewSupplierAction());
        async Task NewSupplierAction()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.NewSupplier };
                NewSupplierViewModel newSupplierViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    Supplier supplier = InstanceConverter.GetSupplierFromInstance(instance);

                    await DatabaseHandler.Instance.SetSupplierWithChildrenAsync(supplier);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, supplier?.Name));
                    // Refresh
                    await Task.Run(async () => await LoadSuppliersAction());
                }, instance =>
                {
                    _ = _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                _dialogCoordinator
                );
                _dialog.Content = new NewSupplierDialog()
                {
                    DataContext = newSupplierViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand NewAttributeCommand => new RelayCommand(async (p) => await NewSupplierNewAttributeAction());
        async Task NewSupplierNewAttributeAction()
        {
            try
            {
                string attribute = await _dialogCoordinator.ShowInputAsync(this,
                    Strings.DialogAddNewAttributeHeadline,
                    Strings.DialogAddNewAttributeContent,
                    new MetroDialogSettings()
                    {
                        AffirmativeButtonText = Strings.AddAttribute,
                        NegativeButtonText = Strings.Cancel,
                    });
                if (!string.IsNullOrEmpty(attribute))
                {
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        DefaultAttributes.Add(attribute);
                        AttributeName = attribute;
                    });
                }
                else
                {
                    LogHelper.LogWarningFormatThreadSave(logger, Strings.EventEnteredValueWasInvalidFormated, attribute);
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand AddAttributeToListCommand => new RelayCommand((p) => AddAttributeToListAction());
        void AddAttributeToListAction()
        {
            try
            {
                if (!string.IsNullOrEmpty(AttributeName))
                {
                    Material3dAttribute? attribute = Attributes?.FirstOrDefault(at => at.Attribute == AttributeName);
                    if (attribute == null)
                    {
                        Attributes?.Add(new Material3dAttribute() { Attribute = AttributeName, Value = AttributeValue });
                    }
                    else
                    {
                        attribute.Value = AttributeValue;
                        OnPropertyChanged(nameof(Attributes));
                    }
                }
                else
                {
                    LogHelper.LogWarningFormatThreadSave(logger, Strings.EventEnteredValueWasInvalidFormated, AttributeName);
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand SelectedMaterialTypeChangedCommand => new RelayCommand((p) => SelectedMaterialTypeChangedAction(p));
        void SelectedMaterialTypeChangedAction(object p)
        {
            try
            {
                Material3dFamily materialKind = (Material3dFamily)Enum.Parse(typeof(Material3dFamily), p.ToString());
                // Possible to be called on a background task
                DispatchManager.UpdateUIThreadSave(() =>
                {
                    MaterialTypeViews?.Refresh();
                    ICollectionView view = CollectionViewSource.GetDefaultView(MaterialTypeViews);
                    IEqualityComparer<String> comparer = StringComparer.InvariantCultureIgnoreCase;

                    view.Filter = o =>
                    {
                        if (o is not Material3dType p) return false;
                        return p?.Family == materialKind;
                    };

                    List<Material3dType> filteredItems = view.Cast<Material3dType>().ToList();
                    if (filteredItems.Count > 0)
                    {
                        Material3dType? typeFound = filteredItems.FirstOrDefault(type => type?.Id == TypeOfMaterial?.Id);
                        if (typeFound == null)
                        {
                            TypeOfMaterial = filteredItems?.FirstOrDefault();
                        }
                    }
                    else
                    {
                        TypeOfMaterial = null;
                    }
                });
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand NewMaterialTypeCommand => new RelayCommand(async (p) => await NewMaterialTypeAction());
        async Task NewMaterialTypeAction()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.NewMaterialType };
                NewMaterialTypeDialogViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    Material3dType type = InstanceConverter.GetMaterialTypeFromInstance(instance);

                    await DatabaseHandler.Instance.SetMaterialTypeWithChildrenAsync(type);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, type?.Material));
                    // Refresh
                    await Task.Run(async () => await LoadMaterialTypesAction());
                }, instance =>
                {
                    _ = _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                _dialogCoordinator
                );
                _dialog.Content = new NewMaterialTypeDialog()
                {
                    DataContext = newViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand SelectFromDefaultMaterialsCommand => new RelayCommand(async (p) => await SelectFromDefaultMaterialsAction());
        async Task SelectFromDefaultMaterialsAction()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.SelectFromPresets };
                SelectMaterialFromPresetsDialogViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    // Make sure that the manufacturer is available
                    Manufacturer? manufacturer = Manufacturers?
                        .FirstOrDefault(item => item?.Id == instance?.SelectedManufacturer.Id);
                    if (manufacturer == null)
                    {
                        await DatabaseHandler.Instance.SetManufacturerWithChildrenAsync(instance.SelectedManufacturer);
                        await LoadManufacturersAction();
                    }
                    LoadItem(instance.SelectedMaterial);

                }, instance =>
                {
                    _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                _dialogCoordinator
                );
                _dialog.Content = new SelectMaterialFromPresetsDialog()
                {
                    DataContext = newViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        #endregion

        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }
        #endregion

        #region LifeCycle
        async Task OnDialogVisibleAsync()
        {
            await Task.Run(async () =>
            {
                //await LoadPrintersAction();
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
