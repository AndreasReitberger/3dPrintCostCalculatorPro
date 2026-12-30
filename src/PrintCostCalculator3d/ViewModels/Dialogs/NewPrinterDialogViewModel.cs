using AndreasReitberger.Print3d.SQLite.PrinterAdditions;
using CommunityToolkit.Mvvm.Input;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Presets;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Views.Dialogs;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public partial class NewPrinterDialogViewModel : ViewModelBase
    {
        #region Properties
        [ObservableProperty]
        public partial bool IsEdit { get; set; }

        [ObservableProperty]
        public partial Guid Id { get; set; } = Guid.NewGuid();

        [ObservableProperty]
        public partial Printer3dType Type { get; set; } = Printer3dType.FDM;

        [ObservableProperty]
        public partial Material3dFamily MaterialFamily { get; set; } = Material3dFamily.Filament;

        [ObservableProperty]
        public partial Manufacturer? Manufacturer { get; set; }

        [ObservableProperty]
        public partial Supplier? Supplier { get; set; }

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(EditSelectedMachineHourRateCommand))]
        public partial HourlyMachineRate? MachineHourRateCalculation { get; set; }

        [ObservableProperty]
        public partial string Model { get; set; } = string.Empty;

        [ObservableProperty]
        public partial double PowerConsumption { get; set; } = 100;

        [ObservableProperty]
        public partial double Price { get; set; } = 0;

        [ObservableProperty]
        public partial string LinkToReorder { get; set; } = string.Empty;

        [ObservableProperty]
        public partial double Width { get; set; } = 0;
        partial void OnWidthChanged(double value)
        {
            Volume = Math.Round(Width * Depth * Height, 2);
        }

        [ObservableProperty]
        public partial double Height { get; set; } = 0;
        partial void OnHeightChanged(double value)
        {
            Volume = Math.Round(Width * Depth * Height, 2);
        }

        [ObservableProperty]
        public partial double Depth { get; set; } = 0;
        partial void OnDepthChanged(double value)
        {
            Volume = Math.Round(Width * Depth * Height, 2);
        }

        [ObservableProperty]
        public partial double Volume { get; set; } = 0;

        [ObservableProperty]
        public partial double MachineHourRate { get; set; } = 0;

        [ObservableProperty]
        public partial string AttributeName { get; set; } = "";

        [ObservableProperty]
        public partial double AttributeValue { get; set; } = 0;

        [ObservableProperty]
        public partial ObservableCollection<Printer3dAttribute> Attributes { get; set; } = [];

        [ObservableProperty]
        public partial Printer3dAttribute? SelectedAttribute { get; set; }

        [ObservableProperty]
        public partial IList SelectedAttributes { get; set; } = new ArrayList();

        #region SlicerConfig

        [ObservableProperty]
        public partial Printer3dSlicerConfig? SlicerConfig { get; set; }

        [ObservableProperty]
        public partial double AMax_xy { get; set; } = 1000;

        [ObservableProperty]
        public partial double AMax_z { get; set; } = 1000;

        [ObservableProperty]
        public partial double AMax_e { get; set; } = 5000;

        [ObservableProperty]
        public partial double AMax_eExtrude { get; set; } = 1250;

        [ObservableProperty]
        public partial double AMax_eRetract { get; set; } = 1250;

        [ObservableProperty]
        public partial double PrintDurationCorrection { get; set; } = 1;

        #endregion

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
        #endregion

        #region Constructor, LoadSettings

        public NewPrinterDialogViewModel(
            Action<NewPrinterDialogViewModel> saveCommand,
            Action<NewPrinterDialogViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator,
            Printer3d? printer = null
            ) : base(dialogCoordinator)
        {
            SaveCommand = new RelayCommand(() => saveCommand(this));
            CancelCommand = new RelayCommand(() => cancelHandler(this));
            DialogCoordinator = dialogCoordinator;
#if OpenSource
            IsLicenseValid = true;
#else
            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
#endif
            IsEdit = printer is not null;
            try
            {
                Task.Run(OnDialogVisibleAsync);
                LoadItem(printer ?? new Printer3d());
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

        void DefaultAttributes_CollectionChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Material_DefaultAttributes, DefaultAttributes);
            OnPropertyChanged(nameof(DefaultAttributes));
        }
        #endregion

        #region Methods
        void LoadItem(Printer3d printer)
        {
            // Load Id if material is not null
            if (printer is not null && printer.Id != Guid.Empty)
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
            if (printer.HourlyMachineRate is not null)
                MachineHourRate = printer.HourlyMachineRate.FixMachineHourRate;
            MachineHourRateCalculation = printer.HourlyMachineRate;
            Attributes = new ObservableCollection<Printer3dAttribute>(printer.Attributes);

            Width = printer.Width;
            Depth = printer.Depth;
            Height = printer.Height;

            if (printer.SlicerConfig is not null)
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
        //public ICommand LoadDatabaseSettingsCommand => new RelayCommand(async (p) => await LoadDatabaseSettingsAction());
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
                    LoadHourlyMachineRates(),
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

        //public ICommand LoadSuppliersCommand => new RelayCommand(async (p) => await LoadSuppliers());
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
                        //CreateViewInfos();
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

        //public ICommand AssignMHRCommand => new RelayCommand(async (p) => await AssignHourlyMachineRate());
        [RelayCommand]
        async Task AssignHourlyMachineRate()
        {
            try
            {
                CustomDialog _dialog = new()
                {
                    Title = Strings.AssignMHR
                };
                SelectHourlyMachineRateDialogViewModel assignMHRViewModel = new(async instance =>
                {
                    await DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    await DispatchManager.UpdateUIThreadSaveAsync(() => MachineHourRateCalculation = instance.MachineView.MachineHourRate);
                }, instance =>
                {
                    _ = DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                }
                , DialogCoordinator
                );
                _dialog.Content = new SelectHourlyMachineRateDialogView()
                {
                    DataContext = assignMHRViewModel
                };
                await DialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand EditSelectedMachineHourRateCommand => new RelayCommand(async (p) => await EditSelectedMachineHourRateAction(), p => EditSelectedMachineHourRateCommand_CanExecute());
        bool EditSelectedMachineHourRateCommand_CanExecute() => MachineHourRateCalculation is not null;
        [RelayCommand(CanExecute = nameof(EditSelectedMachineHourRateCommand_CanExecute))]
        async Task EditSelectedMachineHourRate()
        {
            try
            {
                HourlyMachineRate selectedHourlyMachineRate = MachineHourRateCalculation;
                CustomDialog _dialog = new() { Title = Strings.EditMHR };
                NewHourlyMachineRateViewModel newViewModel = new(async instance =>
                {
                    await DialogCoordinator.HideMetroDialogAsync(this, _dialog);

                    HourlyMachineRate hourlyMachineRate = InstanceConverter.GetMachineHourRateFromInstance(instance);
                    await DatabaseHandler.Instance.SetHourlyMachineRateWithChildrenAsync(hourlyMachineRate);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventEditedItemFormated, selectedHourlyMachineRate.Name, hourlyMachineRate?.Name));

                    // Refresh list
                    await Task.Run(LoadHourlyMachineRates);
                    await DispatchManager.UpdateUIThreadSaveAsync(
                        () => MachineHourRateCalculation = HourlyMachineRates?.FirstOrDefault(hmr => hmr?.Id == hourlyMachineRate?.Id));
                }, instance =>
                {
                    DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                DialogCoordinator,
                selectedHourlyMachineRate
                );

                _dialog.Content = new NewHourlyMachineRateDialogView()
                {
                    DataContext = newViewModel
                };
                await DialogCoordinator.ShowMetroDialogAsync(this, _dialog);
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
        }

        //public ICommand SelectSlicerConfigCommand => new RelayCommand(async (p) => await SelectSlicerConfig());
        [RelayCommand]
        async Task SelectSlicerConfig()
        {
            try
            {
                CustomDialog _dialog = new()
                {
                    Title = Strings.SlicerConfig
                };
                SelectSlicerConfigViewModel dialogViewModel = new(async instance =>
                {
                    await DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        SlicerConfig = instance.SelectedConfig;
                        if (SlicerConfig is not null)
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
                    _ = DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                }
                , DialogCoordinator
                );
                _dialog.Content = new SelectSlicerConfigDialog()
                {
                    DataContext = dialogViewModel
                };
                await DialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand NewManufacturerCommand => new RelayCommand(async (p) => await NewManufacturer());
        [RelayCommand]
        async Task NewManufacturer()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.NewManufacturer };
                NewManufacturerViewModel newViewModel = new(async instance =>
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

                    // Refresh list
                    await Task.Run(async () => await LoadSuppliers());
                }, instance =>
                {
                    DialogCoordinator.HideMetroDialogAsync(this, _dialog);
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

        //public ICommand SelectFromDefaultPrintersCommand => new RelayCommand(async (p) => await SelectFromDefaultPrinters());
        [RelayCommand]
        async Task SelectFromDefaultPrinters()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.SelectFromPresets };
                SelectPrinterFromPresetsDialogViewModel newViewModel = new(async instance =>
                {
                    await DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    if (instance.SelectedPrinter is not Printer3d preset) return;
                    // A copy, so that the same preset can be used more than once
                    Printer3d copy = PresetCatalog.CreateCopy(preset);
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
                _dialog.Content = new SelectPrinterFromPresetsDialog()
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
