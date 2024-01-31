using AndreasReitberger.Print3d.Enums;
using AndreasReitberger.Print3d.SQLite;
using AndreasReitberger.Print3d.SQLite.MaterialAdditions;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Database;
using PrintCostCalculator3d.Models.Dispatch;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using PrintCostCalculator3d.Views.Dialogs;
using System;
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
    public class NewMaterialDialogViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Module
        int _defaultAttributesTabIndex = 0;
        public int DefaultAttributesTabIndex
        {
            get => _defaultAttributesTabIndex;
            set
            {
                if (value == _defaultAttributesTabIndex)
                    return;

                _defaultAttributesTabIndex = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Properties
        bool _isEdit;
        public bool IsEdit
        {
            get => _isEdit;
            set
            {
                if (value == _isEdit)
                    return;

                _isEdit = value;
                OnPropertyChanged();
            }
        }
        Material3d _material;
        public Material3d Material
        {
            get => _material;
            set
            {
                if (value == _material)
                    return;

                _material = value;
                OnPropertyChanged();
            }
        }

        Guid _id = Guid.NewGuid();
        public Guid Id
        {
            get => _id;
            set
            {
                if (_id == value) return;
                _id = value;
                OnPropertyChanged();

            }
        }

        string _name;
        public string Name
        {
            get => _name;
            set
            {
                if (_name == value) return;
                _name = value;
                OnPropertyChanged();

            }
        }

        string _sku;
        public string SKU
        {
            get => _sku;
            set
            {
                if (_sku == value) return;
                _sku = value;
                OnPropertyChanged();

            }
        }

        double _price = 25;
        public double Price
        {
            get { return _price; }
            set
            {
                if (_price == value) return;
                _price = value;
                OnPropertyChanged();
            }
        }

        Unit _unit = Unit.Kilogram;
        public Unit Unit
        {
            get => _unit;
            set
            {
                if (_unit == value) return;
                _unit = value;
                OnPropertyChanged();

            }
        }

        double _size = 1;
        public double PackageSize
        {
            get => _size;
            set
            {
                if (_size != value)
                {
                    _size = value;
                    OnPropertyChanged(nameof(PackageSize));
                }
            }
        }

        double _density = 1.20f;
        public double Density
        {
            get => _density;
            set
            {
                if (_density == value) return;
                _density = value;
                OnPropertyChanged();

            }
        }

        Material3dType _typeOfMaterial;
        public Material3dType TypeOfMaterial
        {
            get => _typeOfMaterial;
            set
            {
                if (_typeOfMaterial == value) return;
                _typeOfMaterial = value;
                OnPropertyChanged();

            }
        }


        Material3dFamily _materialFamily = Material3dFamily.Filament;
        public Material3dFamily MaterialFamily
        {
            get => _materialFamily;
            set
            {
                if (_materialFamily == value) return;
                _materialFamily = value;
                OnPropertyChanged();
            }
        }

        Manufacturer _manufacturer;
        public Manufacturer Manufacturer
        {
            get => _manufacturer;
            set
            {
                if (_manufacturer == value) return;
                _manufacturer = value;
                OnPropertyChanged();
            }
        }

        Supplier _supplier;
        public Supplier Supplier
        {
            get => _supplier;
            set
            {
                if (_supplier == value) return;
                _supplier = value;
                OnPropertyChanged();
            }
        }

        string _linkShop;
        public string LinkToReorder
        {
            get => _linkShop;
            set
            {
                if (_linkShop == value) return;
                _linkShop = value;
                OnPropertyChanged();
            }
        }

        string _attributeName = "";
        public string AttributeName
        {
            get => _attributeName;
            set
            {
                if (_attributeName == value) return;
                _attributeName = value;
                OnPropertyChanged();
            }
        }

        double _attributeValue = 0;
        public double AttributeValue
        {
            get => _attributeValue;
            set
            {
                if (_attributeValue == value) return;
                _attributeValue = value;
                OnPropertyChanged();
            }
        }

        ObservableCollection<Material3dAttribute> _attributes = new();
        public ObservableCollection<Material3dAttribute> Attributes
        {
            get => _attributes;
            set
            {
                if (_attributes == value) return;
                _attributes = value;
                OnPropertyChanged();

            }
        }

        ObservableCollection<Material3dProcedureAttribute> _procedureAttributes = new();
        public ObservableCollection<Material3dProcedureAttribute> ProcedureAttributes
        {
            get => _procedureAttributes;
            set
            {
                if (_procedureAttributes == value) return;
                _procedureAttributes = value;
                OnPropertyChanged();

            }
        }

        Material3dAttribute _selectedMaterialView;
        public Material3dAttribute SelectedAttribute
        {
            get => _selectedMaterialView;
            set
            {
                if (_selectedMaterialView == value) return;

                _selectedMaterialView = value;
                OnPropertyChanged();

            }
        }

        IList _selectedAttributes = new ArrayList();
        public IList SelectedAttributes
        {
            get => _selectedAttributes;
            set
            {
                if (_selectedAttributes == value) return;

                _selectedAttributes = value;
                OnPropertyChanged();

            }
        }

        double _refreshingRate = 30;
        public double RefreshingRate
        {
            get => _refreshingRate;
            set
            {
                if (_refreshingRate == value) return;

                _refreshingRate = value;
                OnPropertyChanged();

            }
        }

        double _factorLiterToKg = 1;
        public double FactorLiterToKg
        {
            get => _factorLiterToKg;
            set
            {
                if (_factorLiterToKg == value) return;

                _factorLiterToKg = value;
                OnPropertyChanged();

            }
        }

        string _safetyDatasheet;
        public string SafetyDatasheet
        {
            get => _safetyDatasheet;
            set
            {
                if (_safetyDatasheet == value) return;
                _safetyDatasheet = value;
                OnPropertyChanged();
            }
        }

        string _technicalDatasheet;
        public string TechnicalDatasheet
        {
            get => _technicalDatasheet;
            set
            {
                if (_technicalDatasheet == value) return;
                _technicalDatasheet = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region EnumCollections

        #region MaterialFamilies
        ObservableCollection<Material3dFamily> _materialFamilies = new(
            Enum.GetValues(typeof(Material3dFamily)).Cast<Material3dFamily>().ToList()
            );
        public ObservableCollection<Material3dFamily> MaterialFamilies
        {
            get => _materialFamilies;
            set
            {
                if (_materialFamilies == value) return;

                _materialFamilies = value;
                OnPropertyChanged();

            }
        }

        #endregion

        #region Units
        ObservableCollection<Unit> _units = new(
            Enum.GetValues(typeof(Unit)).Cast<Unit>().ToList()
            );
        public ObservableCollection<Unit> Units
        {
            get => _units;
            set
            {
                if (_units == value) return;

                _units = value;
                OnPropertyChanged();

            }
        }

        #endregion

        #endregion

        #region DefaultAttributes
        ObservableCollection<string> _defaultAttributes = new();
        public ObservableCollection<string> DefaultAttributes
        {
            get => _defaultAttributes;
            set
            {
                if (_defaultAttributes == value) return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Material_DefaultAttributes, value);
                    //SettingsManager.Current.MaterialAttributes = value;
                }
                _defaultAttributes = value;
                OnPropertyChanged();
            }
        }

        #endregion

        #region Settings
        ObservableCollection<Manufacturer> _manufactures = new();
        public ObservableCollection<Manufacturer> Manufacturers
        {
            get => _manufactures;
            set
            {
                if (value == _manufactures) return;
                _manufactures = value;
                OnPropertyChanged();
            }
        }

        ObservableCollection<Supplier> _suppliers = new();
        public ObservableCollection<Supplier> Suppliers
        {
            get => _suppliers;
            set
            {
                if (_suppliers == value) return;
                _suppliers = value;
                OnPropertyChanged();
            }
        }

        ObservableCollection<Material3dType> _materialTypes = new();
        public ObservableCollection<Material3dType> MaterialTypes
        {
            get => _materialTypes;
            set
            {
                if (_materialTypes == value)
                {
                    return;
                }
                _materialTypes = value;
                OnPropertyChanged();
            }
        }

        public ICollectionView MaterialTypeViews
        {
            get => _materialTypeViews;
            set
            {
                if (_materialTypeViews != value)
                {
                    _materialTypeViews = value;
                    OnPropertyChanged();
                }
            }
        }
        ICollectionView _materialTypeViews;
        #endregion

        #region Constructor, LoadSettings

        public NewMaterialDialogViewModel(
            Action<NewMaterialDialogViewModel> saveCommand,
            Action<NewMaterialDialogViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator,
            Material3d material = null
            )
        {
            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));
            _dialogCoordinator = dialogCoordinator;

            IsEdit = material != null;
            Material = material;
            /**/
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
        void LicenseManager_OnLicenseStateChanged(object sender, Models.Events.LicenseStateChangedEventArgs e)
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
            if (material != null && material.Id != Guid.Empty)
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
                if (refreshingRatio != null)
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
                    MaterialTypeViews.Refresh();
                    ICollectionView view = CollectionViewSource.GetDefaultView(MaterialTypeViews);
                    IEqualityComparer<String> comparer = StringComparer.InvariantCultureIgnoreCase;

                    view.Filter = o =>
                    {
                        Material3dType? type = o as Material3dType;
                        return type?.Family == materialKind;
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
