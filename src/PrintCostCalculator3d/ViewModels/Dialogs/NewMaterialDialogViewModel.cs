using AndreasReitberger.Print3d.SQLite.MaterialAdditions;
using CommunityToolkit.Mvvm.Input;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Models.Presets;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Views.Dialogs;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Data;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public partial class NewMaterialDialogViewModel : ViewModelBase
    {

        #region Module
        [ObservableProperty]
        public partial int DefaultAttributesTabIndex { get; set; } = 0;

        #endregion

        #region Properties
        [ObservableProperty]
        public partial bool IsEdit { get; set; }

        [ObservableProperty]
        public partial Material3d? Material { get; set; }

        [ObservableProperty]
        public partial Guid Id { get; set; } = Guid.NewGuid();

        [ObservableProperty]
        public partial string Name { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string SKU { get; set; } = string.Empty;

        [ObservableProperty]
        public partial double Price { get; set; } = 25;

        [ObservableProperty]
        public partial Unit Unit { get; set; } = Unit.Kilogram;

        [ObservableProperty]
        public partial double PackageSize { get; set; } = 1;

        [ObservableProperty]
        public partial double Density { get; set; } = 1.20f;

        [ObservableProperty]
        public partial Material3dType? TypeOfMaterial { get; set; }

        [ObservableProperty]
        public partial Material3dFamily MaterialFamily { get; set; } = Material3dFamily.Filament;

        [ObservableProperty]
        public partial Manufacturer? Manufacturer { get; set; }

        [ObservableProperty]
        public partial Supplier? Supplier { get; set; }

        [ObservableProperty]
        public partial string LinkToReorder { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string AttributeName { get; set; } = string.Empty;

        [ObservableProperty]
        public partial double AttributeValue { get; set; } = 0;

        [ObservableProperty]
        public partial ObservableCollection<Material3dAttribute> Attributes { get; set; } = [];

        [ObservableProperty]
        public partial ObservableCollection<Material3dProcedureAttribute> ProcedureAttributes { get; set; } = [];

        [ObservableProperty]
        public partial Material3dAttribute? SelectedAttribute { get; set; }

        [ObservableProperty]
        public partial IList SelectedAttributes { get; set; } = new ArrayList();

        [ObservableProperty]
        public partial double RefreshingRate { get; set; } = 30;

        [ObservableProperty]
        public partial double FactorLiterToKg { get; set; } = 1;

        [ObservableProperty]
        public partial string SafetyDatasheet { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string TechnicalDatasheet { get; set; } = string.Empty;

        #endregion

        #region DefaultAttributes
        [ObservableProperty]
        public partial ObservableCollection<string> DefaultAttributes { get; set; } = [];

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
        public partial ObservableCollection<Supplier> Suppliers { get; set; } = [];

        [ObservableProperty]
        public partial ICollectionView? MaterialTypeViews { get; set; }
        #endregion

        #region Constructor, LoadSettings

        public NewMaterialDialogViewModel(
            Action<NewMaterialDialogViewModel> saveCommand,
            Action<NewMaterialDialogViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator,
            Material3d? material = null
            ) : base(dialogCoordinator)
        {
            SaveCommand = new RelayCommand(() => saveCommand(this));
            CancelCommand = new RelayCommand(() => cancelHandler(this));
            DialogCoordinator = dialogCoordinator;

            IsEdit = material is not null;
            Material = material;
            try
            {
                Task.Run(async () =>
                {
                    await OnDialogVisibleAsync();
                    LoadItem(material ?? new Material3d());
                });
                LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventViewInitFormated, GetType().Name));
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
        void Manufacturers_CollectionChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            SettingsManager.Save();
            OnPropertyChanged(nameof(Manufacturers));
        }

        void Suppliers_CollectionChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            SettingsManager.Save();
            OnPropertyChanged(nameof(Suppliers));
        }

        void DefaultAttributes_CollectionChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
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
        //public ICommand LoadDatabaseSettingsCommand => new RelayCommand(async (p) => await LoadDatabaseSettings());
        [RelayCommand]
        async Task LoadDatabaseSettings()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                List<Task> tasks =
                [
                    LoadManufacturers(),
                    LoadSuppliers(),
                    LoadMaterialTypes(),
                ];
                await Task.WhenAll(tasks);
                await Task.Run(async () =>
                {
                    Dictionary<ApplicationSettingsKey, object> settings = await DatabaseHandler.Instance.GetSettingsDictionaryAsync(
                    [
                        ApplicationSettingsKey.Material_DefaultAttributes,

                    ]);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            DefaultAttributes = DatabaseHandler.GetSettingsObject<ObservableCollection<string>>(settings, ApplicationSettingsKey.Material_DefaultAttributes, []);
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
                _ = await DialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogExceptionHeadline,
                    string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                    );
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter--);
        }

        //public ICommand LoadManufacturersCommand => new RelayCommand(async (p) => await LoadManufacturers());
        [RelayCommand]
        async Task LoadManufacturers()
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
                        //CreateManufacturerViewInfos();
                    });
                });
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
                _ = await DialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogExceptionHeadline,
                    string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                    );
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter--);
        }

        //public ICommand LoadSuppliersCommand => new RelayCommand(async (p) => await LoadSuppliersAction());
        [RelayCommand]
        async Task LoadSuppliers()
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
                        //CreateSupplierViewInfos();
                    });
                });
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
                _ = await DialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogExceptionHeadline,
                    string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                    );
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter--);
        }

        //public ICommand LoadMaterialTypesCommand => new RelayCommand(async (p) => await LoadMaterialTypes());
        [RelayCommand]
        async Task LoadMaterialTypes()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                await Task.Run(async () =>
                {
                    List<Material3dType> materialTypes = await DatabaseHandler.Instance.GetMaterialTypesWithChildrenAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        MaterialTypes = new ObservableCollection<Material3dType>(materialTypes) ?? [];
                        BuildCollectionView();
                        SelectedMaterialTypeChanged(MaterialFamily);
                        //CreateSupplierViewInfos();
                    });
                });
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
                _ = await DialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogExceptionHeadline,
                    string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                    );
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter--);
        }
        #endregion

        #region Dialogs
        //public ICommand NewManufacturerCommand => new RelayCommand(async (p) => await NewManufacturer());
        [RelayCommand]
        async Task NewManufacturer()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.NewManufacturer };
                NewManufacturerViewModel newManufacturerViewModel = new(async instance =>
                {
                    await DialogCoordinator.HideMetroDialogAsync(this, _dialog);

                    Manufacturer manufacturer = InstanceConverter.GetManufacturerFromInstance(instance);
                    await DatabaseHandler.Instance.SetManufacturerWithChildrenAsync(manufacturer);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, manufacturer?.Name));

                    // Refresh list
                    await Task.Run(async () => await LoadManufacturers());
                }, instance =>
                {
                    DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                DialogCoordinator
                );
                _dialog.Content = new NewManufacturerDialog()
                {
                    DataContext = newManufacturerViewModel
                };
                await DialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand NewSupplierCommand => new RelayCommand(async (p) => await NewSupplier());
        [RelayCommand]
        async Task NewSupplier()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.NewSupplier };
                NewSupplierViewModel newSupplierViewModel = new(async instance =>
                {
                    await DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    Supplier supplier = InstanceConverter.GetSupplierFromInstance(instance);

                    await DatabaseHandler.Instance.SetSupplierWithChildrenAsync(supplier);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, supplier?.Name));
                    // Refresh
                    await Task.Run(async () => await LoadSuppliers());
                }, instance =>
                {
                    _ = DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                DialogCoordinator
                );
                _dialog.Content = new NewSupplierDialog()
                {
                    DataContext = newSupplierViewModel
                };
                await DialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand NewAttributeCommand => new RelayCommand(async (p) => await NewSupplierNewAttribute());
        [RelayCommand]
        async Task NewSupplierNewAttribute()
        {
            try
            {
                string attribute = await DialogCoordinator.ShowInputAsync(this,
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

        //public ICommand AddAttributeToListCommand => new RelayCommand((p) => AddAttributeToList());
        [RelayCommand]
        void AddAttributeToList()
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

        //public ICommand SelectedMaterialTypeChangedCommand => new RelayCommand((p) => SelectedMaterialTypeChangedAction(p));
        [RelayCommand]
        void SelectedMaterialTypeChanged(object p)
        {
            try
            {
                Material3dFamily materialKind = (Material3dFamily)Enum.Parse(typeof(Material3dFamily), p.ToString());
                // Possible to be called on a background task
                DispatchManager.UpdateUIThreadSave(() =>
                {
                    MaterialTypeViews?.Refresh();
                    ICollectionView view = CollectionViewSource.GetDefaultView(MaterialTypeViews);
                    IEqualityComparer<string> comparer = StringComparer.InvariantCultureIgnoreCase;

                    view.Filter = o =>
                    {
                        if (o is not Material3dType p) return false;
                        return p?.Family == materialKind;
                    };

                    List<Material3dType> filteredItems = [.. view.Cast<Material3dType>()];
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

        //public ICommand NewMaterialTypeCommand => new RelayCommand(async (p) => await NewMaterialType());
        [RelayCommand]
        async Task NewMaterialType()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.NewMaterialType };
                NewMaterialTypeDialogViewModel newViewModel = new(async instance =>
                {
                    await DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    Material3dType type = InstanceConverter.GetMaterialTypeFromInstance(instance);

                    await DatabaseHandler.Instance.SetMaterialTypeWithChildrenAsync(type);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, type?.Material));
                    // Refresh
                    await Task.Run(async () => await LoadMaterialTypes());
                }, instance =>
                {
                    _ = DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                DialogCoordinator
                );
                _dialog.Content = new NewMaterialTypeDialog()
                {
                    DataContext = newViewModel
                };
                await DialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand SelectFromDefaultMaterialsCommand => new RelayCommand(async (p) => await SelectFromDefaultMaterials());
        [RelayCommand]
        async Task SelectFromDefaultMaterials()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.SelectFromPresets };
                SelectMaterialFromPresetsDialogViewModel newViewModel = new(async instance =>
                {
                    await DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    if (instance.SelectedMaterial is not Material3d preset) return;
                    // A copy, so that the same preset can be used more than once
                    Material3d copy = PresetCatalog.CreateCopy(preset);
                    if (preset.Manufacturer is Manufacturer manufacturer)
                    {
                        // Make sure that the manufacturer is available
                        Manufacturer? existing = PresetCatalog.FindManufacturer(Manufacturers ?? [], manufacturer);
                        if (existing is null)
                        {
                            await DatabaseHandler.Instance.SetManufacturerWithChildrenAsync(manufacturer);
                            await LoadManufacturers();
                            existing = manufacturer;
                        }
                        copy.Manufacturer = existing;
                        copy.ManufacturerId = existing.Id;
                    }
                    LoadItem(copy);

                }, instance =>
                {
                    DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                DialogCoordinator
                );
                _dialog.Content = new SelectMaterialFromPresetsDialog()
                {
                    DataContext = newViewModel
                };
                await DialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        #endregion

        public RelayCommand SaveCommand { get; }

        public RelayCommand CancelCommand { get; }
        #endregion

        #region LifeCycle
        async Task OnDialogVisibleAsync()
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
        #endregion
    }
}
