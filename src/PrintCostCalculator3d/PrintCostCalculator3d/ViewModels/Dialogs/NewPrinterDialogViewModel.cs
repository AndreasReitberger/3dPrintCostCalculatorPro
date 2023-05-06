using AndreasReitberger.Print3d.SQLite.PrinterAdditions;
using CommunityToolkit.Mvvm.ComponentModel;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Dispatch;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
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

        Printer3dType _type = Printer3dType.FDM;
        public Printer3dType Type
        {
            get => _type;
            set
            {
                if (_type == value) return;
                _type = value;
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

        HourlyMachineRate _machineHourRateCalculation;
        public HourlyMachineRate MachineHourRateCalculation
        {
            get => _machineHourRateCalculation;
            set
            {
                if (_machineHourRateCalculation == value) return;
                _machineHourRateCalculation = value;
                OnPropertyChanged();

            }
        }

        string _model;
        public string Model
        {
            get => _model;
            set
            {
                if (_model == value) return;
                _model = value;
                OnPropertyChanged();

            }
        }

        double _powerConsumption = 100;
        public double PowerConsumption
        {
            get => _powerConsumption;
            set
            {
                if (_powerConsumption == value) return;
                _powerConsumption = value;
                OnPropertyChanged();
            }
        }

        double _price = 0;
        public double Price
        {
            get { return _price; }
            set
            {
                _price = value;
                OnPropertyChanged(nameof(Price));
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

        //public double CalculateVolume => Math.Round(Width * Depth * Height, 2);

        bool _useFixedMachineHourRating = false;
        [Obsolete("Fixed hourly machine rates will be removed")]
        public bool UseFixedMachineHourRating
        {
            get => _useFixedMachineHourRating;
            /*
            set
            {
                if (_useFixedMachineHourRating == value) return;

                _useFixedMachineHourRating = value;
                OnPropertyChanged();

            }
            */
        }

        double _machineHourRate = 0;
        public double MachineHourRate
        {
            get => _machineHourRate;
            set
            {
                if (_machineHourRate == value) return;
                _machineHourRate = value;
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

        ObservableCollection<Printer3dAttribute> _attributes = new();
        public ObservableCollection<Printer3dAttribute> Attributes
        {
            get => _attributes;
            set
            {
                if (_attributes == value) return;
                _attributes = value;
                OnPropertyChanged();
            }
        }

        Printer3dAttribute _selectedMaterialView;
        public Printer3dAttribute SelectedAttribute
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

        #region SlicerConfig
        double _aMax_xy = 1000;
        public double AMax_xy
        {
            get => _aMax_xy;
            set
            {
                if (value == _aMax_xy)
                    return;
                _aMax_xy = value;
                OnPropertyChanged();
            }
        }

        double _aMax_z = 1000;
        public double AMax_z
        {
            get => _aMax_z;
            set
            {
                if (value == _aMax_z)
                    return;
                _aMax_z = value;
                OnPropertyChanged();
            }
        }

        double _aMax_e = 5000;
        public double AMax_e
        {
            get => _aMax_e;
            set
            {
                if (value == _aMax_e)
                    return;
                _aMax_e = value;
                OnPropertyChanged();
            }
        }

        double _aMax_eExtrude = 1250;
        public double AMax_eExtrude
        {
            get => _aMax_eExtrude;
            set
            {
                if (value == _aMax_eExtrude)
                    return;
                _aMax_eExtrude = value;
                OnPropertyChanged();
            }
        }

        double _aMax_eRetract = 1250;
        public double AMax_eRetract
        {
            get => _aMax_eRetract;
            set
            {
                if (value == _aMax_eRetract)
                    return;
                _aMax_eRetract = value;
                OnPropertyChanged();
            }
        }

        double _printDurationCorrection = 1;
        public double PrintDurationCorrection
        {
            get => _printDurationCorrection;
            set
            {
                if (value == _printDurationCorrection)
                    return;
                _printDurationCorrection = value;
                OnPropertyChanged();
            }
        }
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
                logger.Info(string.Format(Strings.EventViewInitFormated, this.GetType().Name));
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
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
                IsBusy = true;
                List<Task> tasks = new()
                {
                    LoadManufacturersAction(),
                    LoadSuppliersAction(),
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
                            logger.InfoFormat(Strings.EventPageRefreshedFormated, nameof(NewPrinterDialogViewModel));
                        }
                        catch (Exception exc)
                        {
                            logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                        }
                    });
                });
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                _ = await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogExceptionHeadline,
                    string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                    );
            }
            IsBusy = false;
        }

        public ICommand LoadManufacturersCommand => new RelayCommand(async (p) => await LoadManufacturersAction());
        async Task LoadManufacturersAction()
        {
            try
            {
                IsBusy = true;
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
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                _ = await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogExceptionHeadline,
                    string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                    );
            }
            IsBusy = false;
        }

        public ICommand LoadSuppliersCommand => new RelayCommand(async (p) => await LoadSuppliersAction());
        async Task LoadSuppliersAction()
        {
            try
            {
                IsBusy = true;
                await Task.Run(async () =>
                {
                    List<Supplier> suppliers = await DatabaseHandler.Instance.GetSuppliersWithChildrenAsync();
                    //var addresses = await DatabaseHandler.Instance.GetAddressesAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Suppliers = new ObservableCollection<Supplier>(suppliers) ?? new();
                        //CreateSupplierViewInfos();
                    });
                });
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                _ = await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogExceptionHeadline,
                    string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                    );
            }
            IsBusy = false;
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
                    MachineHourRateCalculation = instance.MachineView.MachineHourRate;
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
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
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
                    logger.Info(string.Format(Strings.EventAddedItemFormated, manufacturer?.Name));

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
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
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
                    logger.Info(string.Format(Strings.EventAddedItemFormated, supplier?.Name));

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
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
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
                    DefaultAttributes.Add(attribute);
                    AttributeName = attribute;
                }
                else
                {
                    logger.WarnFormat(Strings.EventEnteredValueWasInvalidFormated, attribute);
                }
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }

        public ICommand AddAttributeToListCommand => new RelayCommand((p) => AddAttributeToListAction());
        void AddAttributeToListAction()
        {
            try
            {
                if (!string.IsNullOrEmpty(AttributeName))
                {
                    Printer3dAttribute attribute = Attributes.FirstOrDefault(at => at.Attribute == AttributeName);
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
                    logger.WarnFormat(Strings.EventEnteredValueWasInvalidFormated, AttributeName);
                }
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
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
                    Manufacturer manufacturer = Manufacturers
                        .FirstOrDefault(item => item.Id == instance.SelectedManufacturer.Id);
                    if (manufacturer == null)
                    {
                        await DatabaseHandler.Instance.SetManufacturerWithChildrenAsync(instance.SelectedManufacturer);
                        await LoadManufacturersAction();
                    }
                    LoadItem(instance.SelectedPrinter);
                    /*
                    Manufacturer manufacturer = InstanceConverter.GetManufacturerFromInstance(instance);
                    await DatabaseHandler.Instance.SetManufacturerWithChildrenAsync(manufacturer);
                    logger.Info(string.Format(Strings.EventAddedItemFormated, manufacturer?.Name));
                    await Task.Run(async () => await LoadManufacturersAction());
                    */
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
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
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
