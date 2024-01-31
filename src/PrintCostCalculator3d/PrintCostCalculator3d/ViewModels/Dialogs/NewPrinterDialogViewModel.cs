using AndreasReitberger.Print3d.SQLite.PrinterAdditions;
using CommunityToolkit.Mvvm.ComponentModel;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Views.Dialogs;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public partial class NewPrinterDialogViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties
        [ObservableProperty]
        bool isEdit;

        [ObservableProperty]
        Guid id = Guid.NewGuid();

        [ObservableProperty]
        Printer3dType type = Printer3dType.FDM;

        [ObservableProperty]
        Material3dFamily materialFamily = Material3dFamily.Filament;

        [ObservableProperty]
        Manufacturer manufacturer;

        [ObservableProperty]
        Supplier supplier;

        [ObservableProperty]
        HourlyMachineRate machineHourRateCalculation;

        [ObservableProperty]
        string model;

        [ObservableProperty]
        double powerConsumption = 100;

        [ObservableProperty]
        double price = 0;

        [ObservableProperty]
        string linkToReorder;

#if NET6_0_OR_GREATER
        [ObservableProperty]
        double width = 0;
        partial void OnWidthChanged(double value)
        {
            Volume = Math.Round(Width * Depth * Height, 2);
        }

        [ObservableProperty]
        double height = 0;
        partial void OnHeightChanged(double value)
        {
            Volume = Math.Round(Width * Depth * Height, 2);
        }

        [ObservableProperty]
        double depth = 0;
        partial void OnDepthChanged(double value)
        {
            Volume = Math.Round(Width * Depth * Height, 2);
        }

        [ObservableProperty]
        double volume = 0;
#else 
        double width = 0;
        public double Width
        {
            get => width;
            set
            {
                if (width == value) return;
                width = value;
                OnPropertyChanged();
                Volume = Math.Round(Width * Depth * Height, 2);
            }
        }

        double height = 0;
        public double Height
        {
            get => height;
            set
            {
                if (height == value) return;
                height = value;
                OnPropertyChanged();
                Volume = Math.Round(Width * Depth * Height, 2);
            }
        }

        double depth = 0;
        public double Depth
        {
            get => depth;
            set
            {
                if (depth == value) return;
                depth = value;
                OnPropertyChanged();
                Volume = Math.Round(Width * Depth * Height, 2);
            }
        }

        double volume = 0;
        public double Volume
        {
            get => volume;
            set
            {
                if (volume == value) return;
                volume = value;
                OnPropertyChanged();
            }
        }
#endif       

        [ObservableProperty]
        double machineHourRate = 0;

        [ObservableProperty]
        string attributeName = "";

        [ObservableProperty]
        double attributeValue = 0;

        [ObservableProperty]
        ObservableCollection<Printer3dAttribute> attributes = new();

        [ObservableProperty]
        Printer3dAttribute selectedAttribute;

        [ObservableProperty]
        IList selectedAttributes = new ArrayList();

        #region SlicerConfig

        [ObservableProperty]
        Printer3dSlicerConfig slicerConfig;

        [ObservableProperty]
        double aMax_xy = 1000;

        [ObservableProperty]
        double aMax_z = 1000;

        [ObservableProperty]
        double aMax_e = 5000;

        [ObservableProperty]
        double aMax_eExtrude = 1250;

        [ObservableProperty]
        double aMax_eRetract = 1250;

        [ObservableProperty]
        double printDurationCorrection = 1;

        #endregion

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

        #region PrinterTypes
        ObservableCollection<Printer3dType> _printerTypes = new(
            Enum.GetValues(typeof(Printer3dType)).Cast<Printer3dType>().ToList()
            );
        public ObservableCollection<Printer3dType> PrinterTypes
        {
            get => _printerTypes;
            set
            {
                if (_printerTypes == value) return;

                _printerTypes = value;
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
                }
                _defaultAttributes = value;
                OnPropertyChanged();
            }
        }

        #endregion

        #region Settings
        ObservableCollection<Manufacturer> _manufacturers = new();
        public ObservableCollection<Manufacturer> Manufacturers
        {
            get => _manufacturers;
            set
            {
                if (_manufacturers == value) return;
                _manufacturers = value;
                OnPropertyChanged();
            }
        }

        ObservableCollection<Supplier> _suplliers = new();
        public ObservableCollection<Supplier> Suppliers
        {
            get => _suplliers;
            set
            {
                if (_suplliers == value) return;
                _suplliers = value;
                OnPropertyChanged();
            }
        }

        #endregion

        #region Constructor, LoadSettings

        public NewPrinterDialogViewModel(
            Action<NewPrinterDialogViewModel> saveCommand,
            Action<NewPrinterDialogViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator,
            Printer3d printer = null
            )
        {
            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));
            _dialogCoordinator = dialogCoordinator;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            IsEdit = printer != null;
            try
            {
                Task.Run(async () => await OnDialogVisibleAsync());
                LoadItem(printer ?? new Printer3d());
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

        void DefaultAttributes_CollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Material_DefaultAttributes, DefaultAttributes);
            OnPropertyChanged(nameof(DefaultAttributes));
        }
        #endregion

        #region Methods
        void LoadItem(Printer3d printer)
        {
            // Load Id if material is not null
            if (printer != null && printer.Id != Guid.Empty)
                Id = printer.Id;

            Price = printer.Price;
            Type = printer.Type;
            //Supplier = printer.Supplier;
            Manufacturer = printer.Manufacturer;
            MaterialFamily = printer.MaterialType;
            Model = printer.Model;
            PowerConsumption = printer.PowerConsumption;
            LinkToReorder = printer.Uri;
            //UseFixedMachineHourRating = printer.UseFixedMachineHourRating;
            if (printer.HourlyMachineRate != null)
                MachineHourRate = printer.HourlyMachineRate.FixMachineHourRate;
            MachineHourRateCalculation = printer.HourlyMachineRate;
            Attributes = new ObservableCollection<Printer3dAttribute>(printer.Attributes);

            Width = printer.Width;
            Depth = printer.Depth;
            Height = printer.Height;

            if (printer.SlicerConfig != null)
            {
                AMax_xy = printer.SlicerConfig.AMax_xy;
                AMax_z = printer.SlicerConfig.AMax_z;
                AMax_e = printer.SlicerConfig.AMax_e;
                AMax_eExtrude = printer.SlicerConfig.AMax_eExtrude;
                AMax_eRetract = printer.SlicerConfig.AMax_eRetract;
            }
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
                    LoadHourlyMachineRatesAction(),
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
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(NewPrinterDialogViewModel));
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
                        //CreateViewInfos();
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

        public ICommand AssignMHRCommand => new RelayCommand(async (p) => await AssignHourlyMachineRateAction());
        async Task AssignHourlyMachineRateAction()
        {
            try
            {
                CustomDialog _dialog = new()
                {
                    Title = Strings.AssignMHR
                };
                SelectHourlyMachineRateDialogViewModel assignMHRViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    await DispatchManager.UpdateUIThreadSaveAsync(() => MachineHourRateCalculation = instance.MachineView.MachineHourRate);
                }, instance =>
                {
                    _ = _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                }
                , _dialogCoordinator
                );
                _dialog.Content = new SelectHourlyMachineRateDialogView()
                {
                    DataContext = assignMHRViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand EditSelectedMachineHourRateCommand =>
            new RelayCommand(async (p) => await EditSelectedMachineHourRateAction(), p => EditSelectedMachineHourRateCommand_CanExecute());
        bool EditSelectedMachineHourRateCommand_CanExecute() => MachineHourRateCalculation is not null;
        async Task EditSelectedMachineHourRateAction()
        {
            try
            {
                HourlyMachineRate selectedHourlyMachineRate = MachineHourRateCalculation;
                CustomDialog _dialog = new() { Title = Strings.EditMHR };
                NewHourlyMachineRateViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);

                    HourlyMachineRate hourlyMachineRate = InstanceConverter.GetMachineHourRateFromInstance(instance);
                    await DatabaseHandler.Instance.SetHourlyMachineRateWithChildrenAsync(hourlyMachineRate);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventEditedItemFormated, selectedHourlyMachineRate.Name, hourlyMachineRate?.Name));

                    // Refresh list
                    await Task.Run(LoadHourlyMachineRatesAction);
                    await DispatchManager.UpdateUIThreadSaveAsync(
                        () => MachineHourRateCalculation = HourlyMachineRates?.FirstOrDefault(hmr => hmr?.Id == hourlyMachineRate?.Id));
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

        public ICommand SelectSlicerConfigCommand => new RelayCommand(async (p) => await SelectSlicerConfigAction());
        async Task SelectSlicerConfigAction()
        {
            try
            {
                CustomDialog _dialog = new()
                {
                    Title = Strings.SlicerConfig
                };
                SelectSlicerConfigViewModel dialogViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        SlicerConfig = instance.SelectedConfig;
                        if (SlicerConfig != null)
                        {
                            PrintDurationCorrection = SlicerConfig.PrintDurationCorrection;
                            AMax_z = SlicerConfig.AMax_z;
                            AMax_xy = SlicerConfig.AMax_xy;
                            AMax_e = SlicerConfig.AMax_e;
                            AMax_eExtrude = SlicerConfig.AMax_eExtrude;
                            AMax_eRetract = SlicerConfig.AMax_eRetract;
                        }
                    });
                }, instance =>
                {
                    _ = _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                }
                , _dialogCoordinator
                );
                _dialog.Content = new SelectSlicerConfigDialog()
                {
                    DataContext = dialogViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand NewManufacturerCommand => new RelayCommand(async (p) => await NewManufacturerAction());
        async Task NewManufacturerAction()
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

                    // Refresh list
                    await Task.Run(async () => await LoadSuppliersAction());
                }, instance =>
                {
                    _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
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
                    Printer3dAttribute? attribute = Attributes.FirstOrDefault(at => at?.Attribute == AttributeName);
                    if (attribute == null)
                    {
                        Attributes.Add(new Printer3dAttribute() { Attribute = AttributeName, Value = AttributeValue });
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

        public ICommand SelectFromDefaultPrintersCommand => new RelayCommand(async (p) => await SelectFromDefaultPrintersAction());
        async Task SelectFromDefaultPrintersAction()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.SelectFromPresets };
                SelectPrinterFromPresetsDialogViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    // Make sure that the manufacturer is available
                    Manufacturer? manufacturer = Manufacturers
                        .FirstOrDefault(item => item?.Id == instance?.SelectedManufacturer.Id);
                    if (manufacturer == null)
                    {
                        await DatabaseHandler.Instance.SetManufacturerWithChildrenAsync(instance.SelectedManufacturer);
                        await LoadManufacturersAction();
                    }
                    LoadItem(instance.SelectedPrinter);
                }, instance =>
                {
                    _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                _dialogCoordinator
                );
                _dialog.Content = new SelectPrinterFromPresetsDialog()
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
