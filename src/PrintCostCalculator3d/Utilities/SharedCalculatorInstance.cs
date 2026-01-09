using AndreasReitberger.Core.Utilities;
using AndreasReitberger.Parser.Gcode;
using AndreasReitberger.Print3d.Utilities;
using log4net;
using PrintCostCalculator3d.Models;
using PrintCostCalculator3d.Models.Events;
using PrintCostCalculator3d.Models.Exporter;
using PrintCostCalculator3d.Resources.Localization;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using System.Linq;

namespace PrintCostCalculator3d.Utilities
{
    public partial class SharedCalculatorInstance : BaseModel
    {
        #region Logger
        static readonly ILog logger = LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);
        #endregion

        #region SingleInstance
        static SharedCalculatorInstance? _instance;
        public static SharedCalculatorInstance Instance
        {
            get
            {
                _instance ??= new SharedCalculatorInstance();
                return _instance;
            }
        }
        #endregion

        #region Properties

        #region Preferences

        [ObservableProperty]
        public partial bool SetFirstGcodeAsSelected { get; set; } = true;

        #endregion

        #region Backup
        [ObservableProperty]
        public partial bool AutoBackupOnChange { get; set; } = true;

        [ObservableProperty]
        public partial string BackupPath { get; set; } = string.Empty;

        #endregion

        #region Calculations
        [ObservableProperty]
        public partial Calculation3d? Calculation { get; set; }

        partial void OnCalculationChanged(Calculation3d? oldValue, Calculation3d? newValue)
        {
            SelectedCalculationChanged(new CalculationChangedEventArgs()
            {
                NewCalculation = newValue,
                PreviousCalculation = oldValue,
            });
        }

        [ObservableProperty]
        public partial ObservableCollection<Calculation3d> SharedCalculations { get; set; } = [];

        partial void OnSharedCalculationsChanged(ObservableCollection<Calculation3d> value)
        {
            if (value is not null)
            {
                value.CollectionChanged -= Calculations_CollectionChanged;
                value.CollectionChanged += Calculations_CollectionChanged;
            }
        }

        #endregion

        #region Gcodes
        [ObservableProperty]
        public partial Gcode? Gcode { get; set; }

        partial void OnGcodeChanged(Gcode? oldValue, Gcode? newValue)
        {
            SelectedGcodeChanged(new GcodeChangedEventArgs()
            {
                NewGcode = newValue,
                PreviousGcode = oldValue,
            });
        }

        [ObservableProperty]
        public partial ObservableCollection<Gcode> GcodeFiles { get; set; } = [];

        partial void OnGcodeFilesChanged(ObservableCollection<Gcode> value)
        {
            if (value is not null)
            {
                value.CollectionChanged -= Gcodes_CollectionChanged;
                value.CollectionChanged += Gcodes_CollectionChanged;
            }
        }
        #endregion

        #region Stl
        [ObservableProperty]
        public partial Stl? StlFile { get; set; }

        partial void OnStlFileChanged(Stl? oldValue, Stl? newValue)
        {
            SelectedStlChanged(new StlChangedEventArgs()
            {
                NewStl = newValue,
                PreviousStl = oldValue,
            });
        }

        [ObservableProperty]
        public partial ObservableCollection<Stl> StlFiles { get; set; } = [];

        partial void OnStlFilesChanged(ObservableCollection<Stl> value)
        {
            if (value is not null)
            {
                value.CollectionChanged -= StlFiles_CollectionChanged;
                value.CollectionChanged += StlFiles_CollectionChanged;
            }
        }

        #endregion

        #endregion

        #region EventHandlers
        public event EventHandler<CalculationsChangedEventArgs> OnCalculationsChanged;
        protected virtual void CalculationsChanged(CalculationsChangedEventArgs e)
        {
            OnCalculationsChanged?.Invoke(this, e);
        }

        public event EventHandler<CalculationChangedEventArgs> OnSelectedCalculationChanged;
        protected virtual void SelectedCalculationChanged(CalculationChangedEventArgs e)
        {
            OnSelectedCalculationChanged?.Invoke(this, e);
        }

        public event EventHandler<GcodesChangedEventArgs> OnGcodesChanged;
        protected virtual void GcodesChanged(GcodesChangedEventArgs e)
        {
            OnGcodesChanged?.Invoke(this, e);
        }

        public event EventHandler<GcodeChangedEventArgs> OnSelectedGcodeChanged;
        protected virtual void SelectedGcodeChanged(GcodeChangedEventArgs e)
        {
            OnSelectedGcodeChanged?.Invoke(this, e);
        }

        public event EventHandler<StlsChangedEventArgs> OnStlsChanged;
        protected virtual void StlsChanged(StlsChangedEventArgs e)
        {
            OnStlsChanged?.Invoke(this, e);
        }

        public event EventHandler<StlChangedEventArgs> OnSelectedStlChanged;
        protected virtual void SelectedStlChanged(StlChangedEventArgs e)
        {
            OnSelectedStlChanged?.Invoke(this, e);
        }
        #endregion

        #region Constructor
        public SharedCalculatorInstance()
        {
            SharedCalculations.CollectionChanged += Calculations_CollectionChanged;
            GcodeFiles.CollectionChanged += Gcodes_CollectionChanged;
            StlFiles.CollectionChanged += StlFiles_CollectionChanged;
        }

        #endregion

        #region Events
        void Calculations_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            try
            {
                CalculationsChanged(new CalculationsChangedEventArgs()
                {
                    Calculations = SharedCalculations,
                    NewItems = e.NewItems is not null ? e.NewItems.Cast<Calculation3d>().ToList() : [],
                    OldItems = e.OldItems is not null ? e.OldItems.Cast<Calculation3d>().ToList() : [],
                    Action = e.Action,
                });
                if (AutoBackupOnChange)
                {
                    if (!string.IsNullOrEmpty(BackupPath))
                    {
                        // Not needed anymore while using database
                        //SaveCurrentSessionCalculations(BackupPath);
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        void Gcodes_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            try
            {
                GcodesChanged(new GcodesChangedEventArgs()
                {
                    //Gcodes = this.Gcodes,
                    NewItems = e.NewItems is not null ? e.NewItems.Cast<Gcode>().ToList() : [],
                    OldItems = e.OldItems is not null ? e.OldItems.Cast<Gcode>().ToList() : [],
                    Action = e.Action,
                });
                // Set first item in collection to selected
                if (SetFirstGcodeAsSelected && Gcode == null && e.Action == NotifyCollectionChangedAction.Add)
                {
                    if (e.NewItems is not null)
                    {
                        List<Gcode> items = e.NewItems.Cast<Gcode>().ToList();
                        if (items is not null && items.Count > 0)
                        {
                            Gcode = items[0];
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

        void StlFiles_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            try
            {
                StlsChanged(new StlsChangedEventArgs()
                {
                    Stls = StlFiles,
                    NewItems = e.NewItems is not null ? e.NewItems.Cast<Stl>().ToList() : [],
                    OldItems = e.OldItems is not null ? e.OldItems.Cast<Stl>().ToList() : [],
                    Action = e.Action,
                });
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        #endregion

        #region Methods

        #region Public
        public void InvokeUpdate()
        {
            try
            {
                // Force update
                //Calculations_CollectionChanged(this, new(NotifyCollectionChangedAction.Add, new ArrayList(Calculations)));
                Calculations_CollectionChanged(this, new(NotifyCollectionChangedAction.Add, new ArrayList()));
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        [Obsolete("Will be removed")]
        public void LoadLastSessionCalculations(string filePath)
        {
            try
            {
                //string filePath = Path.Combine(SettingsManager.GetSettingsLocation(), "calculations.xml");
                if (File.Exists(filePath))
                {
                    Calculation3d[] calculations = CalculationFile.DecryptAndDeserializeArray(filePath);
                    // If it's already the new format, this will be null (Remove with next update)
                    if (calculations is not null)
                    {
                        foreach (Calculation3d calc in calculations)
                        {
                            SharedCalculations.Add(calc);
                        }
                    }
                    else
                    {
                        Calculation3d[] calculationsLib = Calculator3dExporter.DecryptAndDeserializeArray(filePath);
                        if (calculationsLib is not null)
                        {
                            foreach (Calculation3d calc in calculationsLib)
                            {
                                SharedCalculations.Add(calc);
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

        public void RemoveCalculation(Calculation3d calculation)
        {
            try
            {
                Calculation3d? item = SharedCalculations.FirstOrDefault(calc => calc.Id == calculation.Id);
                if (item is not null)
                {
                    SharedCalculations.Remove(item);
                    // Clear selection if the current selected item is deleted
                    if (item == Calculation)
                    {
                        Calculation = SharedCalculations.Count > 0 ? SharedCalculations[0] : null;
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        public void AddCalculation(Calculation3d calculation)
        {
            try
            {
                Calculation3d? item = SharedCalculations.FirstOrDefault(calc => calc.Id == calculation.Id);
                if (item == null)
                    SharedCalculations.Add(calculation);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public void RemoveGcode(Gcode gcode)
        {
            try
            {
                Gcode? item = GcodeFiles.FirstOrDefault(gc => gc.Id == gcode.Id);
                if (item is not null)
                {
                    GcodeFiles.Remove(item);
                    // Clear selection if the current selected item is deleted
                    if (item == Gcode)
                    {
                        Gcode = GcodeFiles.Count > 0 ? GcodeFiles[0] : null;
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        public void AddGcode(Gcode gcode)
        {
            try
            {
                Gcode? item = GcodeFiles.FirstOrDefault(gc => gc.Id == gcode.Id);
                if (item == null)
                    GcodeFiles.Add(gcode);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public void RemoveStl(Stl stl)
        {
            try
            {
                Stl? item = StlFiles.FirstOrDefault(f => f.Id == stl.Id);
                if (item is not null)
                {
                    StlFiles.Remove(item);
                    // Clear selection if the current selected item is deleted
                    if (item == StlFile)
                    {
                        StlFile = StlFiles.Count > 0 ? StlFiles[0] : null;
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        public void AddStl(Stl stl)
        {
            try
            {
                Stl? item = StlFiles.FirstOrDefault(f => f.Id == stl.Id);
                if (item == null)
                    StlFiles.Add(stl);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        #endregion

        #region Static
        public static List<Calculation3dChartItem> GetLocalizedChartItems(List<Calculation3dChartItem> source)
        {
            for (int i = 0; i < source?.Count; i++)
            {
                Calculation3dChartItem item = source[i];
                switch (item.AttributeType)
                {
                    case CalculationAttributeType.Margin:
                        item.Name = Strings.Margin;
                        break;
                    case CalculationAttributeType.Tax:
                        item.Name = Strings.Tax;
                        break;
                    case CalculationAttributeType.CustomAddition:
                        break;
                    case CalculationAttributeType.FixCost:
                        if (item.Name == "HandlingFee")
                        {
                            item.Name = Strings.HandlingFee;
                        }
                        break;
                    case CalculationAttributeType.ProcedureSpecificAddition:
                        if (item.Name.Contains("NozzleWearCosts"))
                            item.Name = item.Name.Replace("NozzleWearCosts", Strings.NozzleWearCosts);

                        else if (item.Name.Contains("PrintSheetWearCosts"))
                            item.Name = item.Name.Replace("PrintSheetWearCosts", Strings.PrintSheetWearCosts);

                        else if (item.Name.Contains("FilterCosts"))
                            item.Name = item.Name.Replace("FilterCosts", Strings.FilterCosts);

                        else if (item.Name.Contains("WashingCosts"))
                            item.Name = item.Name.Replace("WashingCosts", Strings.WashingCosts);
                        else if (item.Name.Contains("GloveCosts"))
                            item.Name = item.Name.Replace("GloveCosts", Strings.GloveCosts);
                        else if (item.Name.Contains("MultiMaterialChangeCosts"))
                            item.Name = item.Name.Replace("MultiMaterialChangeCosts", Strings.MultiMaterialChangeCosts);
                        else if (item.Name.Contains("ResinTankWearCosts"))
                            item.Name = item.Name.Replace("ResinTankWearCosts", Strings.ResinTankWearCosts);
                        else
                        {

                        }

                        break;
                    case CalculationAttributeType.AdditionalItem:
                        break;
                    case CalculationAttributeType.All:
                    case CalculationAttributeType.Machine:
                    case CalculationAttributeType.Material:
                    case CalculationAttributeType.Energy:
                    case CalculationAttributeType.Workstep:
                    default:
                        break;
                }
            }
            return source;
        }
        #endregion

        #endregion
    }
}
