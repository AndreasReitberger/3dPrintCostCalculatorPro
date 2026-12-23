using AndreasReitberger.API.OctoPrint;
using AndreasReitberger.API.OctoPrint.Models;
using AndreasReitberger.API.Repetier;
using AndreasReitberger.Parser.Gcode;
using AndreasReitberger.Parser.Gcode.Slicer;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Dragablz;
using MahApps.Metro.Controls.Dialogs;
using MahApps.Metro.IconPacks;
using MahApps.Metro.Controls;
using PrintCostCalculator3d.Controls;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models;
using PrintCostCalculator3d.Models.Events;
using PrintCostCalculator3d.Models.Exporter;
using PrintCostCalculator3d.Models.Files;
using PrintCostCalculator3d.Models.Messaging;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Models.Syncfusion;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.ViewModels.Dialogs;
using PrintCostCalculator3d.Views;
using PrintCostCalculator3d.Views.Dashboard;
using PrintCostCalculator3d.Views.Dialogs;
using PrintCostCalculator3d.Utilities;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using EventManager = PrintCostCalculator3d.Models.EventLogger.EventManager;

namespace PrintCostCalculator3d.ViewModels
{
    public partial class DashboardHostViewModel : ViewModelBase
    {
        #region Variables
        const int MaxConcurrentGcodeParses = 4;
        CancellationTokenSource cts;
        readonly SharedCalculatorInstance SharedCalculatorInstance = SharedCalculatorInstance.Instance;
#if NET9_0_OR_GREATER
        static readonly Lock Lock = new();
#else
        static readonly object Lock = new();
#endif
        #endregion

        #region Fields
        public Grid mainDropGrid;
        #endregion

        #region Properties

        #region ModulState
        [ObservableProperty]
        public partial bool IsEdit { get; set; }

        [ObservableProperty]
        public partial bool IsConnecting { get; set; } = false;

        [ObservableProperty]
        public partial bool IsOnline { get; set; } = false;

        [ObservableProperty]
        public partial bool IsDragging { get; set; } = false;

        #endregion

        #region Tabs
        public IInterTabClient InterTabClient { get; }
        public IInterLayoutClient InterLayoutClient { get; }
        public ObservableCollection<DragablzTabItem> TabItems { get; }

        int _tabId;

        [ObservableProperty]
        public partial int SelectedTabIndex { get; set; }

        [ObservableProperty]
        public partial int SelectedInfoTab { get; set; } = 0;

        partial void OnSelectedInfoTabChanged(int value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_SelectedInfoTab, value);
            }
        }

        #endregion

        #region Expander

        [ObservableProperty]
        public partial bool ExpandProfileView { get; set; }

        partial void OnExpandProfileViewChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.AdvancedViewer_ExpandView, value);
            }
            if (_canProfileWidthChange)
            {
                ResizeProfile(false);
            }
        }

        bool _canProfileWidthChange = true;
        double _tempProfileWidth;

        [ObservableProperty]
        public partial GridLength ProfileWidth { get; set; }

        partial void OnProfileWidthChanged(GridLength value)
        {
            if (!IsLoading && Math.Abs(value.Value - GlobalStaticConfiguration.CalculationView_WidthCollapsed) > GlobalStaticConfiguration.FloatPointFix)
            {
                // Do not save the size when collapsed
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.AdvancedViewer_ProfileWidth, value.Value);
            }
            if (_canProfileWidthChange)
                ResizeProfile(true);
        }

        #endregion

        #region Gcode

        [ObservableProperty]
        public partial Gcode Gcode { get; set; }

        partial void OnGcodeChanged(Gcode value)
        {
            if (value != SharedCalculatorInstance.Gcode)
                SharedCalculatorInstance.Gcode = value;
        }

        [ObservableProperty]
        public partial ObservableCollection<Gcode> Gcodes { get; set; } = [];

        partial void OnGcodesChanged(ObservableCollection<Gcode> value)
        {
            SharedCalculatorInstance.GcodeFiles = value;
        }

        [ObservableProperty]
        public partial IList SelectedGcodeFiles { get; set; } = new ArrayList();

        [ObservableProperty]
        public partial bool IsSendingGcode { get; set; } = false;

        #endregion

        #region Stl

        [ObservableProperty]
        public partial Stl StlFile { get; set; }

        partial void OnStlFileChanged(Stl value)
        {
            if (value != SharedCalculatorInstance.StlFile)
                SharedCalculatorInstance.StlFile = value;
        }

        [ObservableProperty]
        public partial ObservableCollection<Stl> StlFiles { get; set; } = [];

        partial void OnStlFilesChanged(ObservableCollection<Stl> value)
        {
            SharedCalculatorInstance.StlFiles = value;
        }

        [ObservableProperty]
        public partial IList SelectedStlFiles { get; set; } = new ArrayList();

        #endregion

        #region GcodeParser

        [ObservableProperty]
        public partial int Progress { get; set; } = 0;

        [ObservableProperty]
        public partial int ProgressLayerModel { get; set; } = 0;

        [ObservableProperty]
        public partial bool IsWorking { get; set; } = false;

        [ObservableProperty]
        public partial ObservableCollection<Gcode> GcodesQueue { get; set; } = [];

        [ObservableProperty]
        public partial bool PreferValuesInCommentsFromKnownSlicers { get; set; } = true;

        partial void OnPreferValuesInCommentsFromKnownSlicersChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.GcodeParser_PreferValuesInCommentsFromKnownSlicers, value);
            }
        }

        [ObservableProperty]
        public partial SlicerPrinterConfiguration PrinterConfig { get; set; }

        partial void OnPrinterConfigChanged(SlicerPrinterConfiguration value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.GcodeParser_PrinterConfig, value);
            }
        }

        [ObservableProperty]
        public partial ObservableCollection<SlicerPrinterConfiguration> PrinterConfigs { get; set; } = [];

        partial void OnPrinterConfigsChanged(ObservableCollection<SlicerPrinterConfiguration> value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.GcodeParser_PrinterConfigs, value);
            }
        }

        [ObservableProperty]
        public partial float AMax_xy { get; set; } = 1000;

        [ObservableProperty]
        public partial float AMax_z { get; set; } = 1000;

        [ObservableProperty]
        public partial float AMax_e { get; set; } = 5000;

        [ObservableProperty]
        public partial float AMax_eExtrude { get; set; } = 1250;

        [ObservableProperty]
        public partial float AMax_eRetract { get; set; } = 1250;

        [ObservableProperty]
        public partial float PrintDurationCorrection { get; set; } = 1;

        #endregion

        #region Calculation

        [ObservableProperty]
        public partial Calculation3dEnhanced? Calculation { get; set; }
        partial void OnCalculationChanged(Calculation3dEnhanced? value)
        {
            if (value != SharedCalculatorInstance.Calculation)
                SharedCalculatorInstance.Calculation = value;
        }

        [ObservableProperty]
        public new partial ObservableCollection<Calculation3dEnhanced> Calculations { get; set; } = [];
        partial void OnCalculationsChanged(ObservableCollection<Calculation3dEnhanced> value)
        {
            SharedCalculatorInstance.SharedCalculations = value;
        }

        [ObservableProperty]
        public partial double? TotalPrice { get; set; } = 0;

        [ObservableProperty]
        public partial double? TotalPrintTime { get; set; } = 0;

        [ObservableProperty]
        public partial bool AllCalcsSelected { get; set; } = false;

        #endregion

        #region CalculationViews

        [ObservableProperty]
        public partial ICollectionView CalculationViews { get; set; }

        [ObservableProperty]
        public partial CalculationViewInfo SelectedCalculationView { get; set; }

        [ObservableProperty]
        public partial IList SelectedCalculationsView { get; set; } = new ArrayList();

        #endregion

        #region Exporter

        [ObservableProperty]
        public partial bool WriteToTemplate { get; set; }

        partial void OnWriteToTemplateChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.ExporterExcel_WriteToTemplate, value);
            }
        }

        [ObservableProperty]
        public partial bool AddCompanyInfo { get; set; } = false;

        partial void OnAddCompanyInfoChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddCompanyInfo, value);
            }
        }

        [ObservableProperty]
        public partial bool AddLogo { get; set; } = false;

        partial void OnAddLogoChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddLogo, value);
            }
        }

        [ObservableProperty]
        public partial bool AddVatId { get; set; } = false;

        partial void OnAddVatIdChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddVatId, value);
            }
        }

        [ObservableProperty]
        public partial bool AddPhoneNumber { get; set; } = false;

        partial void OnAddPhoneNumberChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddPhoneNumber, value);
            }
        }

        [ObservableProperty]
        public partial bool AddFaxNumber { get; set; } = false;

        partial void OnAddFaxNumberChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddFaxNumber, value);
            }
        }

        [ObservableProperty]
        public partial bool AddEmail { get; set; } = false;

        partial void OnAddEmailChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddEmail, value);
            }
        }

        [ObservableProperty]
        public partial bool AddWebsite { get; set; } = false;

        partial void OnAddWebsiteChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddWebsite, value);
            }
        }

        [ObservableProperty]
        public partial bool AddCustomer { get; set; } = false;

        partial void OnAddCustomerChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddCustomer, value);
            }
        }

        [ObservableProperty]
        public partial bool AddDate { get; set; } = false;

        partial void OnAddDateChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddDate, value);
            }
        }

        [ObservableProperty]
        public partial bool AddDetailedCostBreakdown { get; set; } = false;

        partial void OnAddDetailedCostBreakdownChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddDetailedCostBreakdown, value);
            }
        }

        [ObservableProperty]
        public partial bool AddFileList { get; set; } = false;

        partial void OnAddFileListChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddFileList, value);
            }
        }

        [ObservableProperty]
        public partial bool AddAttributionLineToExportedFile { get; set; } = true;

        partial void OnAddAttributionLineToExportedFileChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddAttributionLine, value);
            }
        }

        [ObservableProperty]
        public partial bool ShowMarginOnCustomerExports { get; set; } = false;

        partial void OnShowMarginOnCustomerExportsChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_ShowMarginOnCustomerExports, value);
            }
        }

        [ObservableProperty]
        public partial bool AddChart { get; set; } = false;

        partial void OnAddChartChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddChart, value);
            }
        }

        [ObservableProperty]
        public partial DateTime Date { get; set; } = DateTime.Now;

        #region CompanyInfos

        [ObservableProperty]
        public partial string CompanyName { get; set; } = string.Empty;

        partial void OnCompanyNameChanged(string value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_Name, value);
            }
        }

        [ObservableProperty]
        public partial string CompanyAddress { get; set; } = string.Empty;

        partial void OnCompanyAddressChanged(string value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_Address, value);
            }
        }

        [ObservableProperty]
        public partial string CompanyCity { get; set; } = string.Empty;

        partial void OnCompanyCityChanged(string value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_City, value);
            }
        }

        [ObservableProperty]
        public partial string CompanyZipCode { get; set; } = string.Empty;

        partial void OnCompanyZipCodeChanged(string value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_ZipCode, value);
            }
        }

        [ObservableProperty]
        public partial string CompanyCountry { get; set; } = string.Empty;

        partial void OnCompanyCountryChanged(string value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_Country, value);
            }
        }

        [ObservableProperty]
        public partial string CompanyVatId { get; set; } = string.Empty;

        partial void OnCompanyVatIdChanged(string value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_VatId, value);
            }
        }

        [ObservableProperty]
        public partial string CompanyPhoneNumber { get; set; } = string.Empty;

        partial void OnCompanyPhoneNumberChanged(string value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_Phone, value);
            }
        }

        [ObservableProperty]
        public partial string CompanyFaxNumber { get; set; } = string.Empty;

        partial void OnCompanyFaxNumberChanged(string value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_Fax, value);
            }
        }

        [ObservableProperty]
        public partial string CompanyWebsite { get; set; } = string.Empty;

        partial void OnCompanyWebsiteChanged(string value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_Website, value);
            }
        }

        [ObservableProperty]
        public partial string CompanyEmail { get; set; } = string.Empty;

        partial void OnCompanyEmailChanged(string value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_Email, value);
            }
        }

        [ObservableProperty]
        public partial string CompanyLogoPath { get; set; } = string.Empty;

        partial void OnCompanyLogoPathChanged(string value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_LogoPath, value);
            }
        }

        [ObservableProperty]
        public partial byte[] CompanyLogo { get; set; } = [];

        partial void OnCompanyLogoChanged(byte[] value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_Logo, value);
            }
        }

        [ObservableProperty]
        public partial int CompanyLogoWidth { get; set; } = 250;

        partial void OnCompanyLogoWidthChanged(int value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_LogoWidth, value);
            }
        }
        #endregion

        #endregion

        #endregion

        #region PrintServer
        public bool CanBeSaved => Calculation is not null;

        public bool CanSendGcode => (Gcode is not null) && ((RepetierServerPro is not null && RepetierServerPro.IsReady) || (OctoPrint is not null && OctoPrint.IsReady));

        #region OctoPrint

        [ObservableProperty]
        public partial bool OctoPrintValid { get; set; } = false;

        [ObservableProperty]
        public partial bool ShowOctoPrintFunctions { get; set; } = true;

        partial void OnShowOctoPrintFunctionsChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.OctoPrint_ShowFunctions, value);
            }
        }

        [ObservableProperty]
        public partial OctoPrintClient OctoPrint { get; set; }

        #endregion

        #region RepetierServerPro

        [ObservableProperty]
        public partial string RepetierServerCurrentPrinter { get; set; } = "";

        [ObservableProperty]
        public partial bool RepetierServerProValid { get; set; } = false;

        [ObservableProperty]
        public partial bool ShowRepetierServerProFunctions { get; set; } = true;

        partial void OnShowRepetierServerProFunctionsChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_ShowFunctions, value);
            }
        }

        [ObservableProperty]
        public partial RepetierClient RepetierServerPro { get; set; }

        #endregion

        #endregion

        #region Session

        [ObservableProperty]
        public partial ObservableCollection<DashboardTabContentType> Tabs { get; set; } = [];

        partial void OnTabsChanged(ObservableCollection<DashboardTabContentType> value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Dashboard_Tabs, value);
            }
        }

        #endregion


        #region Settings

        [ObservableProperty]
        public partial bool ReloadCalculationsOnStartup { get; set; } = true;

        partial void OnReloadCalculationsOnStartupChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_ReloadCalculationsOnStartup, value);
            }
        }

        [ObservableProperty]
        public partial bool SetLoadedCalculationAsSelected { get; set; } = true;

        partial void OnSetLoadedCalculationAsSelectedChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.General_SetLoadedCalculationAsSelected, value);
            }
        }

        #endregion

        #region Constructor, LoadSettings
        public DashboardHostViewModel(IDialogCoordinator dialogCoordinator) : base(dialogCoordinator)
        {
            try
            {
#if OpenSource
                IsLicenseValid = true;
#else
                IsLicenseValid = LicenseManager.LicensesIsValid;
                LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
#endif

                SharedCalculatorInstance.AutoBackupOnChange = true;
                SharedCalculatorInstance.BackupPath = Path.Combine(SettingsManager.GetSettingsLocation(), "calculations.xml");

                //SharedCalculatorInstance.OnCalculationsChanged += SharedCalculatorInstance_OnCalculationsChanged;
                //SharedCalculatorInstance.OnSelectedCalculationChanged += SharedCalculatorInstance_OnSelectedCalculationChanged;

                SharedCalculatorInstance.OnGcodesChanged += SharedCalculatorInstance_OnGcodesChanged;
                SharedCalculatorInstance.OnSelectedGcodeChanged += SharedCalculatorInstance_OnSelectedGcodeChanged;

                SharedCalculatorInstance.OnStlsChanged += SharedCalculatorInstance_OnStlsChanged;
                SharedCalculatorInstance.OnSelectedStlChanged += SharedCalculatorInstance_OnSelectedStlChanged;

                //LoadDefaults();
                RegisterMessages();
                SubscribeEvents();

                DialogCoordinator = dialogCoordinator;
                InterTabClient = new DragablzInterTabClient(ApplicationName.Dashboard);
                InterLayoutClient = new DragablzInterLayoutClient(ApplicationName.Dashboard);
                //InterLayoutClient = new DefaultInterLayoutClient();

                if (Tabs == null || Tabs.Count == 0)
                {
                    TabItems =
                    [
                        new(Strings.Calculator, new DashboardCalculatorView(DashboardTabContentType.Calculator), _tabId),
                        new(Strings.STLViewer, new DashboardStlViewerView(DashboardTabContentType.StlViewer), _tabId),
                        new(Strings.GcodeViewer, new DashboardGcodeViewerView(DashboardTabContentType.GcodeViewer), _tabId),
                    ];
                }
                else
                {
                    TabItems = [];
                    foreach (DashboardTabContentType type in Tabs)
                    {
                        switch (type)
                        {
                            case DashboardTabContentType.Calculator:
                                TabItems.Add(
                                    new DragablzTabItem(Strings.Calculator, new DashboardCalculatorView(DashboardTabContentType.Calculator), _tabId)
                                    );
                                break;
                            case DashboardTabContentType.StlViewer:
                                TabItems.Add(
                                    new DragablzTabItem(Strings.STLViewer, new DashboardStlViewerView(DashboardTabContentType.StlViewer), _tabId)
                                    );
                                break;
                            case DashboardTabContentType.GcodeViewer:
                                TabItems.Add(
                                    new DragablzTabItem(Strings.GcodeViewer, new DashboardGcodeViewerView(DashboardTabContentType.GcodeViewer), _tabId)
                                    );
                                break;
                            case DashboardTabContentType.GcodeEditor:
                                TabItems.Add(
                                    new DragablzTabItem(Strings.GcodeCodeLineEditor, new DashboardGcodeEditorView(DashboardTabContentType.GcodeEditor), _tabId)
                                    );
                                break;
                            default:
                                break;
                        }
                    }
                }
                Tabs.CollectionChanged += Tabs_CollectionChanged;
                TabItems.CollectionChanged += TabItems_CollectionChanged;
                if (TabItems.Count > 0)
                {
                    RefreshTabs();
                }

                InitRepetierServerPro();
                InitOctoPrint();

                //Calculation = SharedCalculatorInstance.Calculation;
                //Calculations.CollectionChanged += Calculations_CollectionChanged;

                Gcode = SharedCalculatorInstance.Gcode;
                Gcodes.CollectionChanged += Gcodes_CollectionChanged;

                StlFile = SharedCalculatorInstance.StlFile;
                StlFiles.CollectionChanged += StlFiles_CollectionChanged;

                /*
                if (ReloadCalculationsOnStartup)
                {
                    try
                    {
                        string filePath = Path.Combine(SettingsManager.GetSettingsLocation(), "calculations.xml");
                        SharedCalculatorInstance.LoadLastSessionCalculations(filePath);
                    }
                    catch (Exception exc)
                    {
                        LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                        EventManager.Instance.LogError(exc);
                    }
                }
                */
                LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventViewInitFormated, GetType().Name));
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        void TabItems_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (IsLoading) return;
            try
            {
                Tabs.Clear();
                foreach (DragablzTabItem tab in TabItems)
                {
                    switch (tab.View)
                    {
                        case DashboardCalculatorView c1:
                            Tabs.Add(DashboardTabContentType.Calculator);
                            break;
                        case DashboardGcodeEditorView c2:
                            Tabs.Add(DashboardTabContentType.GcodeEditor);
                            break;
                        case DashboardGcodeViewerView c3:
                            Tabs.Add(DashboardTabContentType.GcodeViewer);
                            break;
                        case DashboardStlViewerView c4:
                            Tabs.Add(DashboardTabContentType.StlViewer);
                            break;
                        default:
                            break;
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        void Tabs_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Dashboard_Tabs, Tabs);
        }

        void RegisterMessages()
        {
            WeakReferenceMessenger.Default.Register<DashboardHostViewModel, GcodesChangedMessage>(this, static (r, m) => r.GcodesChangedAction(m));
            WeakReferenceMessenger.Default.Register<DashboardHostViewModel, CalculationsChangedMessage>(this, static (r, m) => r.CalculationsChangedAction(m));
            //WeakReferenceMessenger.Default.Register<DashboardHostViewModel, SettingsChangedEventArgs>(this, static (r, m) => r.SettingsChangedAction(m));
        }

        void SubscribeEvents()
        {
            DatabaseHandler.Instance.CalculationsChanged += Instance_CalculationsChanged;
        }

        private void Instance_CalculationsChanged(object? sender, AndreasReitberger.Models.Database.Events.CalculationChangedDatabaseEventArgs e)
        {
            if (!IsLoading)
            {
                _ = Task.Run(LoadCalculations);
            }
        }
        #endregion

        #region Messages

        void GcodesChangedAction(GcodesChangedMessage msg)
        {
            if (msg is not null)
            {
                if (msg.Gcode == null) return;
                switch (msg.Action)
                {
                    case MessagingAction.Add:

                        break;
                    case MessagingAction.Remove:
                        Gcode? gcode = Gcodes.FirstOrDefault(gc => gc.Id == msg.Gcode.Id);
                        if (gcode is not null)
                        {
                            Gcodes.Remove(gcode);
                        }
                        break;
                    case MessagingAction.Invalidate:
                        break;
                    default:
                        break;
                }
            }
        }
        void CalculationsChangedAction(CalculationsChangedMessage msg)
        {
            if (msg is not null)
            {
                if (msg.Calculation == null) return;
                switch (msg.Action)
                {
                    case MessagingAction.Add:
                        if (!Calculations.Contains(msg.Calculation))
                            Calculations.Add(msg.Calculation);
                        break;
                    case MessagingAction.Remove:
                        Calculation3dEnhanced? calculation = Calculations.FirstOrDefault(calc => calc.Id == msg.Calculation.Id);
                        if (calculation is not null)
                        {
                            Calculations.Remove(calculation);
                        }
                        break;
                    case MessagingAction.Invalidate:
                        CreateCalculationViewInfos();
                        break;
                    default:
                        break;
                }
            }
        }
        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object? sender, LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            DispatchManager.UpdateUIThreadSave(() => IsLicenseValid = e.IsLicenseValid);
        }

        void OnProgressUpdateAction(int progress)
        {
            DispatchManager.UpdateUIThreadSave(() => Progress = progress);
        }

        void Gcodes_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            OnPropertyChanged(nameof(Gcodes));
            try
            {
                if (e is not null)
                {
                    switch (e.Action)
                    {
                        case NotifyCollectionChangedAction.Add:
                            foreach (object? item in e?.NewItems)
                            {
                                Gcode newItem = (Gcode)item;
                                if (newItem == null)
                                    continue;
                                SharedCalculatorInstance.AddGcode(newItem);
                                //WeakReferenceMessenger.Default.Send(new GcodesChangedMessage() { Gcode = newItem, Action = MessagingAction.Add });
                            }

                            break;
                        case NotifyCollectionChangedAction.Remove:
                            foreach (object? item in e?.OldItems)
                            {
                                Gcode newItem = (Gcode)item;
                                if (newItem == null)
                                    continue;
                                SharedCalculatorInstance.RemoveGcode(newItem);
                                //WeakReferenceMessenger.Default.Send(new GcodesChangedMessage() { Gcode = newItem, Action = MessagingAction.Remove });
                            }
                            break;
                        case NotifyCollectionChangedAction.Replace:
                            break;
                        case NotifyCollectionChangedAction.Move:
                            break;
                        case NotifyCollectionChangedAction.Reset:
                            SharedCalculatorInstance.GcodeFiles.Clear();
                            break;
                        default:
                            break;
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
            OnPropertyChanged(nameof(StlFiles));
            try
            {
                if (e is not null)
                {
                    switch (e.Action)
                    {
                        case NotifyCollectionChangedAction.Add:
                            foreach (object? item in e?.NewItems)
                            {
                                Stl newItem = (Stl)item;
                                if (newItem == null)
                                    continue;
                                SharedCalculatorInstance.AddStl(newItem);
                            }

                            break;
                        case NotifyCollectionChangedAction.Remove:
                            foreach (object? item in e?.OldItems)
                            {
                                Stl newItem = (Stl)item;
                                if (newItem == null)
                                    continue;
                                SharedCalculatorInstance.RemoveStl(newItem);
                            }
                            break;
                        case NotifyCollectionChangedAction.Replace:
                            break;
                        case NotifyCollectionChangedAction.Move:
                            break;
                        case NotifyCollectionChangedAction.Reset:
                            SharedCalculatorInstance.StlFiles.Clear();
                            break;
                        default:
                            break;
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        #region SharedInstance

        void SharedCalculatorInstance_OnSelectedCalculationChanged(object? sender, Models.Events.CalculationChangedEventArgs e)
        {
            if (e is not null)
            {
                DispatchManager.UpdateUIThreadSave(() => Calculation = e.NewCalculation);
            }
        }
        void SharedCalculatorInstance_OnCalculationsChanged(object? sender, Models.Events.CalculationsChangedEventArgs e)
        {
            if (e is not null)
            {
                switch (e.Action)
                {
                    case NotifyCollectionChangedAction.Add:
                        if (e.NewItems is not null)
                        {
                            foreach (Calculation3dEnhanced calc in e.NewItems)
                            {
                                // Check if item has not been added already
                                Calculation3dEnhanced? item = Calculations.FirstOrDefault(c => c.Id == calc.Id);
                                if (item is not null) continue;
                                Calculations.Add(calc);
                            }
                        }
                        break;
                    case NotifyCollectionChangedAction.Remove:
                        if (e.OldItems is not null)
                        {
                            foreach (Calculation3dEnhanced calc in e.OldItems)
                            {
                                Calculation3dEnhanced? item = Calculations.FirstOrDefault(c => c.Id == calc.Id);
                                if (item == null) continue;
                                Calculations.Remove(item);
                            }
                        }
                        break;
                    case NotifyCollectionChangedAction.Replace:
                        break;
                    case NotifyCollectionChangedAction.Move:
                        break;
                    case NotifyCollectionChangedAction.Reset:
                        Calculations.Clear();
                        break;
                    default:
                        break;
                }

                // Update labels
                TotalPrice = Calculations?.Sum(calc => calc.TotalCosts);
                TotalPrintTime = Calculations?.Sum(calc => calc.TotalPrintTime);
            }
        }

        void SharedCalculatorInstance_OnSelectedGcodeChanged(object? sender, Models.Events.GcodeChangedEventArgs e)
        {
            if (e is not null)
            {
                DispatchManager.UpdateUIThreadSave(() => Gcode = e.NewGcode);
            }
        }
        void SharedCalculatorInstance_OnGcodesChanged(object? sender, Models.Events.GcodesChangedEventArgs e)
        {
            if (e is not null)
            {
                switch (e.Action)
                {
                    case NotifyCollectionChangedAction.Add:
                        if (e.NewItems is not null)
                        {
                            foreach (Gcode gc in e.NewItems)
                            {
                                // Check if item has not been added already
                                Gcode? item = Gcodes.FirstOrDefault(c => c.Id == gc.Id);
                                if (item is not null) continue;
                                Gcodes.Add(gc);
                            }
                        }
                        break;
                    case NotifyCollectionChangedAction.Remove:
                        if (e.OldItems is not null)
                        {
                            foreach (Gcode gc in e.OldItems)
                            {
                                Gcode? item = Gcodes.FirstOrDefault(c => c.Id == gc.Id);
                                if (item == null) continue;
                                Gcodes.Remove(item);
                            }
                        }
                        break;
                    case NotifyCollectionChangedAction.Replace:
                        break;
                    case NotifyCollectionChangedAction.Move:
                        break;
                    case NotifyCollectionChangedAction.Reset:
                        Gcodes.Clear();
                        break;
                    default:
                        break;
                }
            }
        }

        void SharedCalculatorInstance_OnSelectedStlChanged(object? sender, StlChangedEventArgs e)
        {
            if (e is not null)
            {
                DispatchManager.UpdateUIThreadSave(() => StlFile = e.NewStl);
            }
        }
        void SharedCalculatorInstance_OnStlsChanged(object? sender, StlsChangedEventArgs e)
        {
            if (e is not null)
            {
                switch (e.Action)
                {
                    case NotifyCollectionChangedAction.Add:
                        if (e.NewItems is not null)
                        {
                            foreach (Stl file in e.NewItems)
                            {
                                // Check if item has not been added already
                                Stl? item = StlFiles.FirstOrDefault(c => c.Id == file.Id);
                                if (item is not null) continue;
                                StlFiles.Add(file);
                            }
                        }
                        break;
                    case NotifyCollectionChangedAction.Remove:
                        if (e.OldItems is not null)
                        {
                            foreach (Stl file in e.OldItems)
                            {
                                Stl? item = StlFiles.FirstOrDefault(f => f.Id == file.Id);
                                if (item == null) continue;
                                StlFiles.Remove(item);
                            }
                        }
                        break;
                    case NotifyCollectionChangedAction.Replace:
                        break;
                    case NotifyCollectionChangedAction.Move:
                        break;
                    case NotifyCollectionChangedAction.Reset:
                        StlFiles.Clear();
                        break;
                    default:
                        break;
                }
            }
        }

        #endregion

        #endregion

        #region Commands

        #region Database
        //public ICommand LoadDatabaseSettingsCommand => new RelayCommand(async (p) => await LoadDatabaseSettingsAction());
        [RelayCommand]
        async Task LoadDatabaseSettings()
        {
            try
            {
#if PERFORMANCECHECK
                string name = nameof(LoadDatabaseSettingsAction);
                Stopwatch watch = new();
                StopWatchHelper.Start(ref watch, name, logger);
#endif
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                List<Task> tasks =
                [
                    LoadCalculations(),
                ];
                await Task.WhenAll(tasks);
                await Task.Run(async () =>
                {
                    Dictionary<ApplicationSettingsKey, object> settings = await DatabaseHandler.Instance.GetSettingsDictionaryAsync(
                    [
                        ApplicationSettingsKey.Dashboard_Tabs,
                        ApplicationSettingsKey.Calculation_SelectedInfoTab,

                        ApplicationSettingsKey.General_SetLoadedCalculationAsSelected,
                        ApplicationSettingsKey.Calculation_ReloadCalculationsOnStartup,

                        ApplicationSettingsKey.AdvancedViewer_ExpandView,
                        ApplicationSettingsKey.AdvancedViewer_ProfileWidth,

                        ApplicationSettingsKey.GcodeParser_PrinterConfigs,
                        ApplicationSettingsKey.GcodeParser_PrinterConfig,
                        ApplicationSettingsKey.GcodeParser_PreferValuesInCommentsFromKnownSlicers,

                        ApplicationSettingsKey.General_SetLoadedCalculationAsSelected,
                        ApplicationSettingsKey.Calculation_ReloadCalculationsOnStartup,

                        ApplicationSettingsKey.OctoPrint_ShowFunctions,
                        ApplicationSettingsKey.RepetierServerPro_ShowFunctions,

                        ApplicationSettingsKey.ExporterExcel_WriteToTemplate,
                        ApplicationSettingsKey.Exporter_AddCompanyInfo,
                        ApplicationSettingsKey.Exporter_AddLogo,
                        ApplicationSettingsKey.Exporter_AddVatId,
                        ApplicationSettingsKey.Exporter_AddPhoneNumber,
                        ApplicationSettingsKey.Exporter_AddFaxNumber,
                        ApplicationSettingsKey.Exporter_AddEmail,
                        ApplicationSettingsKey.Exporter_AddWebsite,
                        ApplicationSettingsKey.Exporter_AddCustomer,
                        ApplicationSettingsKey.Exporter_AddDate,
                        ApplicationSettingsKey.Exporter_AddDetailedCostBreakdown,
                        ApplicationSettingsKey.Exporter_AddFileList,
                        ApplicationSettingsKey.Exporter_AddAttributionLine,
                        ApplicationSettingsKey.Exporter_ShowMarginOnCustomerExports,
                        ApplicationSettingsKey.Exporter_AddChart,

                        ApplicationSettingsKey.Company_Name,
                        ApplicationSettingsKey.Company_Address,
                        ApplicationSettingsKey.Company_City,
                        ApplicationSettingsKey.Company_ZipCode,
                        ApplicationSettingsKey.Company_Country,
                        ApplicationSettingsKey.Company_VatId,
                        ApplicationSettingsKey.Company_Phone,
                        ApplicationSettingsKey.Company_Fax,
                        ApplicationSettingsKey.Company_Website,
                        ApplicationSettingsKey.Company_Email,
                        ApplicationSettingsKey.Company_LogoPath,
                        ApplicationSettingsKey.Company_Logo,
                        ApplicationSettingsKey.Company_LogoWidth,

                    ]);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            // General
                            Tabs = DatabaseHandler.GetSettingsObject<ObservableCollection<DashboardTabContentType>>(settings, ApplicationSettingsKey.Dashboard_Tabs, []);
                            SelectedInfoTab = DatabaseHandler.GetSettingsObject<int>(settings, ApplicationSettingsKey.Calculation_SelectedInfoTab);

                            SetLoadedCalculationAsSelected = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.General_SetLoadedCalculationAsSelected);
                            ReloadCalculationsOnStartup = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_ReloadCalculationsOnStartup);

                            PrinterConfigs = DatabaseHandler.GetSettingsObject<ObservableCollection<SlicerPrinterConfiguration>>(settings, ApplicationSettingsKey.GcodeParser_PrinterConfigs, []);
                            PrinterConfig = DatabaseHandler.GetSettingsObject<SlicerPrinterConfiguration>(settings, ApplicationSettingsKey.GcodeParser_PrinterConfig);
                            PreferValuesInCommentsFromKnownSlicers = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.GcodeParser_PreferValuesInCommentsFromKnownSlicers, true);

                            // View
                            ExpandProfileView = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.AdvancedViewer_ExpandView);
                            _tempProfileWidth = DatabaseHandler.GetSettingsObject<double>(settings, ApplicationSettingsKey.AdvancedViewer_ProfileWidth);
                            ProfileWidth = ExpandProfileView ?
                                new GridLength(_tempProfileWidth) :
                                new GridLength(GlobalStaticConfiguration.GcodeMultiParser_WidthCollapsed);

                            // OctoPrint
                            ShowOctoPrintFunctions = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.OctoPrint_ShowFunctions, true);
                            // RepetierServer
                            ShowRepetierServerProFunctions = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.RepetierServerPro_ShowFunctions, true);

                            // Exporter
                            WriteToTemplate = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.ExporterExcel_WriteToTemplate, false);
                            AddCompanyInfo = DatabaseHandler.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddCompanyInfo, false);
                            AddLogo = DatabaseHandler.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddLogo, false);
                            AddVatId = DatabaseHandler.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddVatId, false);
                            AddPhoneNumber = DatabaseHandler.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddPhoneNumber, false);
                            AddFaxNumber = DatabaseHandler.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddFaxNumber, false);
                            AddEmail = DatabaseHandler.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddEmail, false);
                            AddWebsite = DatabaseHandler.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddWebsite, false);
                            AddCustomer = DatabaseHandler.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddCustomer, false);
                            AddDate = DatabaseHandler.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddDate, false);
                            AddDetailedCostBreakdown = DatabaseHandler.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddDetailedCostBreakdown, true);
                            AddFileList = DatabaseHandler.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddFileList, true);
                            AddAttributionLineToExportedFile = DatabaseHandler.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddAttributionLine, true);
                            ShowMarginOnCustomerExports = DatabaseHandler.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_ShowMarginOnCustomerExports, false);
                            AddChart = DatabaseHandler.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddChart, true);

                            CompanyName = DatabaseHandler.GetSettingsObject<string>(settings, ApplicationSettingsKey.Company_Name);
                            CompanyAddress = DatabaseHandler.GetSettingsObject<string>(settings, ApplicationSettingsKey.Company_Address);
                            CompanyCity = DatabaseHandler.GetSettingsObject<string>(settings, ApplicationSettingsKey.Company_City);
                            CompanyZipCode = DatabaseHandler.GetSettingsObject<string>(settings, ApplicationSettingsKey.Company_ZipCode);
                            CompanyCountry = DatabaseHandler.GetSettingsObject<string>(settings, ApplicationSettingsKey.Company_Country);
                            CompanyVatId = DatabaseHandler.GetSettingsObject<string>(settings, ApplicationSettingsKey.Company_VatId);
                            CompanyPhoneNumber = DatabaseHandler.GetSettingsObject<string>(settings, ApplicationSettingsKey.Company_Phone);
                            CompanyFaxNumber = DatabaseHandler.GetSettingsObject<string>(settings, ApplicationSettingsKey.Company_Fax);
                            CompanyWebsite = DatabaseHandler.GetSettingsObject<string>(settings, ApplicationSettingsKey.Company_Website);
                            CompanyEmail = DatabaseHandler.GetSettingsObject<string>(settings, ApplicationSettingsKey.Company_Email);
                            CompanyLogoPath = DatabaseHandler.GetSettingsObject<string>(settings, ApplicationSettingsKey.Company_LogoPath);
                            CompanyLogo = DatabaseHandler.GetSettingsObject<byte[]>(settings, ApplicationSettingsKey.Company_Logo, Array.Empty<byte>());
                            CompanyLogoWidth = DatabaseHandler.GetSettingsObject(settings, ApplicationSettingsKey.Company_LogoWidth, 250);

                            IsLoading = false;
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(DashboardHostViewModel));
                        }
                        catch (Exception exc)
                        {
                            LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                            EventManager.Instance.LogError(exc);
                        }
                    });
                });
#if PERFORMANCECHECK
                StopWatchHelper.Stop(ref watch, name, logger);
                watch = null;
#endif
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

        //new public ICommand LoadCalculationsCommand => new RelayCommand(async (p) => await LoadCalculations());
        [RelayCommand]
        async Task LoadCalculationsFromHost()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                if (IsLoadingCalculations)
                    return;
#if PERFORMANCECHECK
                string name = nameof(LoadCalculationsAction);
                Stopwatch watch = new();
                StopWatchHelper.Start(ref watch, name, logger);
#endif
                await Task.Run(async () =>
                {
                    await DispatchManager.UpdateUIThreadSaveAsync(() => IsLoadingCalculations = true);
                    List<Calculation3dEnhanced> calculations = await DatabaseHandler.Instance.GetCalculationsWithChildrenAsync();
                    //var addresses = await DatabaseHandler.Instance.GetAddressesAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Calculations = new ObservableCollection<Calculation3dEnhanced>(calculations) ?? [];
                        CreateCalculationViewInfos();

                        TotalPrice = Calculations?.Sum(calc => calc.TotalCosts);
                        TotalPrintTime = Calculations?.Sum(calc => calc.TotalPrintTime);
                        IsLoadingCalculations = false;
                    });
                });
#if PERFORMANCECHECK
                StopWatchHelper.Stop(ref watch, name, logger);
                watch = null;
#endif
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


        #region GoToSettings

        [RelayCommand]
        static void OpenRepetierSettings() => EventSystem.RedirectToSettings(SettingsViewName.Repetier);

        #endregion

        #region Settings
        //public ICommand ShowQuickSettingsCommand => new RelayCommand(async (p) => await ShowQuickSettings());
        [RelayCommand]
        async Task ShowQuickSettings()
        {
            try
            {
                ChildWindow _childWindow = new()
                {
                    Title = Strings.Settings,
                    AllowMove = true,
                    ShowTitleBarCloseButton = false,
                    CloseByEscape = false,
                    IsModal = true,
                    OverlayBrush = new SolidColorBrush() { Opacity = 0.7, Color = (Color)Application.Current.Resources["MahApps.Colors.Gray2"] },
                    Padding = new Thickness(50),
                };
                QuickSettingsDialogViewModel viewModel = new(instance =>
                {
                    _childWindow.Close();
                    WeakReferenceMessenger.Default.Send(new SettingsChangedEventArgs());
                    //LoadSettings();
                }, instance =>
                {
                    _childWindow.Close();
                    WeakReferenceMessenger.Default.Send(new SettingsChangedEventArgs());
                    //LoadSettings();
                },
                    DialogCoordinator
                );
                _childWindow.Content = new QuickSettingsDialogView()
                {
                    DataContext = viewModel
                };
                await ChildWindowManager.ShowChildWindowAsync((MetroWindow)Application.Current.MainWindow, _childWindow);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        #endregion

        #region TabControl
        //public ICommand AddTabCommand => new RelayCommand(async (p) => await AddTab());

        [RelayCommand]
        async Task AddTab()
        {
            try
            {
#if PERFORMANCECHECK
                string name = nameof(AddTabAction);
                Stopwatch watch = new();
                StopWatchHelper.Start(ref watch, name, logger);
#endif
                _tabId++;
                CustomDialog _dialog = new() { Title = Strings.NewTab };
                DashboardSelectTabContentDialogViewModel viewModel = new(async instance =>
                {
                    await DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    DragablzTabItem? item = TabItems?.FirstOrDefault(i => i.Header == instance.TabContent.ToString());
                    if (item == null)
                    {
                        UserControl view = null;
                        switch (instance.TabContent)
                        {
                            case DashboardTabContentType.Calculator:
                                view = new DashboardCalculatorView(instance.TabContent);
                                if (view is not null)
                                {
                                    await ((DashboardCalculatorView)view).OnViewVisibleAsync();
                                }
                                break;
                            case DashboardTabContentType.StlViewer:
                                view = new DashboardStlViewerView(instance.TabContent);
                                if (view is not null)
                                {
                                    await ((DashboardStlViewerView)view).OnViewVisibleAsync();
                                }
                                break;
                            case DashboardTabContentType.GcodeViewer:
                                view = new DashboardGcodeViewerView(instance.TabContent);
                                if (view is not null)
                                {
                                    ((DashboardGcodeViewerView)view).OnViewVisible();
                                }
                                break;
                            case DashboardTabContentType.GcodeEditor:
                                view = new DashboardGcodeEditorView(instance.TabContent);
                                if (view is not null)
                                {
                                    await ((DashboardGcodeEditorView)view).OnViewVisibleAsync();
                                }
                                break;
                            default:
                                view = new DashboardCalculatorView(instance.TabContent);
                                if (view is not null)
                                {
                                    await ((DashboardCalculatorView)view).OnViewVisibleAsync();
                                }
                                break;
                        }
                        await DispatchManager.UpdateUIThreadSaveAsync(() =>
                        {
                            if (view is not null)
                            {
                                TabItems.Add(new DragablzTabItem(GetLocalizedTabName(instance.TabContent), view, _tabId));
                            }
                            SelectedTabIndex = TabItems.Count - 1;
                        });
                    }
                    else
                    {
                        await DispatchManager.UpdateUIThreadSaveAsync(() => SelectedTabIndex = TabItems.IndexOf(item));
                    }
                }, instance =>
                {
                    _ = DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                }
                , DialogCoordinator
                );

                _dialog.Content = new DashboardSelectTabDialogView()
                {
                    DataContext = viewModel
                };
                await DialogCoordinator.ShowMetroDialogAsync(this, _dialog);
#if PERFORMANCECHECK
                StopWatchHelper.Stop(ref watch, name, logger);
                watch = null;
#endif
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ItemActionCallback CloseItemCommand => CloseItemAction;

        static void CloseItemAction(ItemActionCallbackArgs<TabablzControl> args)
        {
            try
            {
                ((args.DragablzItem.Content as DragablzTabItem)?.View as RepetierServerProControlPanelView)?.CloseTab();
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        #endregion


        #region Helix
        static Stl CreateStlModel(string StlFilePath)
        {
            try
            {
#if PERFORMANCECHECK
                string name = nameof(CreateStlModel);
                Stopwatch watch = new();
                StopWatchHelper.Start(ref watch, name, logger);
#endif
                Stl stl = new(StlFilePath);
#if PERFORMANCECHECK
                StopWatchHelper.Stop(ref watch, name, logger);
                watch = null;
#endif
                return stl;
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorFormatThreadSave(logger, Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
                return new Stl();
            }
        }
        #endregion



        #endregion

        #region Methods

        #region Tabs
        string GetLocalizedTabName(DashboardTabContentType tab)
        {
            string localizedTabName = string.Empty;
            switch (tab)
            {
                case DashboardTabContentType.Calculator:
                    localizedTabName = Strings.Calculator;
                    break;
                case DashboardTabContentType.StlViewer:
                    localizedTabName = Strings.STLViewer;
                    break;
                case DashboardTabContentType.GcodeViewer:
                    localizedTabName = Strings.GcodeViewer;
                    break;
                case DashboardTabContentType.GcodeEditor:
                    localizedTabName = Strings.GcodeCodeLineEditor;
                    break;
                default:
                    tab.ToString();
                    break;
            }
            return localizedTabName;
        }
        #endregion

        #region Expander
        void ResizeProfile(bool dueToChangedSize)
        {
            _canProfileWidthChange = false;

            if (dueToChangedSize)
            {
                ExpandProfileView = Math.Abs(ProfileWidth.Value - GlobalStaticConfiguration.CalculationView_WidthCollapsed) > GlobalStaticConfiguration.FloatPointFix;
            }
            else
            {
                if (ExpandProfileView)
                {
                    ProfileWidth = Math.Abs(_tempProfileWidth - GlobalStaticConfiguration.CalculationView_WidthCollapsed) < GlobalStaticConfiguration.FloatPointFix ?
                        new GridLength(GlobalStaticConfiguration.CalculationView_DefaultWidthExpanded) :
                        new GridLength(_tempProfileWidth);
                }
                else
                {
                    _tempProfileWidth = ProfileWidth.Value;
                    ProfileWidth = new GridLength(GlobalStaticConfiguration.Repetier_WidthCollapsed);
                }
            }

            _canProfileWidthChange = true;
        }
        #endregion

        #region Printserver
        void InitRepetierServerPro()
        {
            try
            {
                RepetierServerPro = RepetierClient.Instance ?? new();
                RepetierServerProValid = RepetierServerPro.IsReady;
                LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventRepetierServerProInit, RepetierServerPro.ToString()));
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        void InitOctoPrint()
        {
            try
            {
                OctoPrint = OctoPrintClient.Instance ?? new();
                OctoPrintValid = OctoPrint.IsReady;
                LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventOctoPrintServerInit, OctoPrint.ToString()));
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        #endregion

        #region GcodeParser
        async Task ParseGcodeFiles(List<List<string>> filesList, IProgress<int> overallProg)
        {
#if PERFORMANCECHECK
            string name = nameof(ParseGcodeFiles);
            Stopwatch watch = new();
            StopWatchHelper.Start(ref watch, name, logger);
#endif
            cts?.Cancel();
            cts = new CancellationTokenSource();
            CancellationTokenSource parseCts = cts;
            CancellationToken cancellationToken = parseCts.Token;
            int filesCount = filesList.Sum(files => files.Count);
            int[] progressValues = new int[filesCount];
            int nextProgressIndex = 0;
            object progressLock = new();

            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() =>
                {
                    Progress = 0;
                    IsWorking = true;
                });

                foreach (List<string> files in filesList)
                {
                    if (cancellationToken.IsCancellationRequested)
                        break;

                    List<(Gcode QueueItem, IProgress<int> Progress)> jobs = [];
                    foreach (string file in files)
                    {
                        Gcode queueItem = new(file)
                        {
                            ProcessOrder = nextProgressIndex,
                        };
                        int progressIndex = nextProgressIndex++;
                        Action<int> updateProgress = percent =>
                        {
                            queueItem.Progress = percent;
                            lock (progressLock)
                            {
                                progressValues[progressIndex] = Math.Clamp(percent, 0, 100);
                                overallProg.Report(progressValues.Sum() / filesCount);
                            }
                        };
                        Progress<int> progress = new(percent =>
                        {
                            System.Windows.Threading.Dispatcher dispatcher = Application.Current.Dispatcher;
                            if (dispatcher.CheckAccess())
                                updateProgress(percent);
                            else
                                _ = dispatcher.BeginInvoke(new Action(() => updateProgress(percent)));
                        });
                        jobs.Add((queueItem, progress));
                    }

                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        foreach ((Gcode queueItem, _) in jobs)
                            GcodesQueue.Add(queueItem);
                    });

                    int nextJobIndex = -1;
                    bool preferSlicerCommentRead = PreferValuesInCommentsFromKnownSlicers;
                    SlicerPrinterConfiguration? printerConfig = PrinterConfig;
                    Task[] workers = Enumerable.Range(0, Math.Min(MaxConcurrentGcodeParses, jobs.Count))
                        .Select(_ => Task.Run(async () =>
                        {
                            while (!cancellationToken.IsCancellationRequested)
                            {
                                int jobIndex = Interlocked.Increment(ref nextJobIndex);
                                if (jobIndex >= jobs.Count)
                                    return;

                                (Gcode queueItem, IProgress<int> progress) = jobs[jobIndex];
                                await ParseGcodeFileAsync(
                                    queueItem, progress, preferSlicerCommentRead, printerConfig, cancellationToken);
                            }
                        }, cancellationToken))
                        .ToArray();

                    try
                    {
                        await Task.WhenAll(workers);
                    }
                    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                    {
                    }
                    finally
                    {
                        await DispatchManager.UpdateUIThreadSaveAsync(() =>
                        {
                            foreach ((Gcode queueItem, _) in jobs)
                                _ = GcodesQueue.Remove(queueItem);
                        });
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            finally
            {
                if (ReferenceEquals(cts, parseCts))
                {
                    cts = null;
                    await DispatchManager.UpdateUIThreadSaveAsync(() => IsWorking = false);
                }
                parseCts.Dispose();
            }
#if PERFORMANCECHECK
            StopWatchHelper.Stop(ref watch, name, logger);
            watch = null;
#endif
        }

        async Task ParseGcodeFileAsync(
            Gcode queueItem,
            IProgress<int> progress,
            bool preferSlicerCommentRead,
            SlicerPrinterConfiguration? printerConfig,
            CancellationToken cancellationToken)
        {
            try
            {
                Gcode parsedGcode = await GcodeParser.Instance.FromGcodeAsync(
                    queueItem, progress, cancellationToken, preferSlicerCommentRead, printerConfig);
                if (cancellationToken.IsCancellationRequested)
                    return;

                await DispatchManager.UpdateUIThreadSaveAsync(() =>
                {
                    Gcodes.Add(parsedGcode);
                    LogHelper.LogInfoThreadSave(
                        logger,
                        string.Format(Strings.EventGcodeFileParseSucceededFormated, parsedGcode.FileName, parsedGcode.ParsingDuration.ToString()));
                });
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            finally
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => _ = GcodesQueue.Remove(queueItem));
            }
        }
        async Task<bool> ReadFileInformation(string filePath)
        {
            try
            {
#if PERFORMANCECHECK
                string methodName = nameof(ReadFileInformation);
                Stopwatch watch = new();
                StopWatchHelper.Start(ref watch, methodName, logger);
#endif
                string ext = Path.GetExtension(filePath).ToLower();
                string name = Path.GetFileName(filePath);
                switch (ext)
                {
                    case ".gcode":
                        if (PrinterConfig == null)
                        {
                            MessageDialogResult res = await DialogCoordinator.ShowMessageAsync(this,
                                Strings.DialogSlicerPrinterConfigIsMissingHeadline,
                                Strings.DialogSlicerPrinterConfigIsMissingContent,
                                MessageDialogStyle.AffirmativeAndNegative,
                                new MetroDialogSettings()
                                {
                                    AffirmativeButtonText = Strings.GoToSettings,
                                    NegativeButtonText = Strings.Cancel,
                                });
                            if (res == MessageDialogResult.Affirmative)
                            {
                                EventSystem.RedirectToSettings(SettingsViewName.Gcode);
                            }
                            return false;
                        }
                        else
                        {
                            List<List<string>> filesList = [.. CollectionHelper.Split(
                                [filePath]
                                , 4)];
                            Progress<int> overallProg = new(OnProgressUpdateAction);
                            await ParseGcodeFiles(filesList, overallProg);
                        }
                        break;
                    case ".stl":
                        Stl Stl = CreateStlModel(filePath);
                        if (Stl is not null)
                        {
                            Stl.Volume = StlFileHelper.CalculateVolume(filePath);
                            StlFiles.Add(Stl);
                            StlFile = Stl;
                        }
                        break;
                    case ".3dcx":
                        Calculation3dEnhanced calc = Calculator3dExporter.DecryptAndDeserialize(filePath);
                        if (calc is not null)
                        {
                            Calculation3dEnhanced item = Calculations?.FirstOrDefault(c => c.Id == calc.Id);
                            if (item == null)
                            {
                                Calculations?.Add(calc);
                            }
                            else
                            {
                                item = calc;
                            }
                            // Set as selected
                            if (SetLoadedCalculationAsSelected)
                            {
                                Calculation = calc;
                            }
                        }
                        break;
                    case ".3dc":
                    default:
                        _ = await DialogCoordinator.ShowMessageAsync(this,
                            Strings.DialogFileTypeNotSupportedHeadline,
                            string.Format(Strings.DialogFileTypeNotSupportedFormatedContent, ext, name));
                        return false;
                        //break;
                }
                return true;

#if PERFORMANCECHECK
                StopWatchHelper.Stop(ref watch, methodName, logger);
                watch = null;
#endif
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
                return false;
            }
        }
        #endregion

        #region Calculations

        void CreateCalculationViewInfos()
        {
#if PERFORMANCECHECK
            string name = $"{nameof(DashboardHostViewModel)}.{nameof(CreateCalculationViewInfos)}";
            Stopwatch watch = new();
            StopWatchHelper.Start(ref watch, name, logger);
#endif
            DispatchManager.UpdateUIThreadSave(() =>
            //Application.Current.Dispatcher.Invoke(() =>
            {
                ObservableCollection<Calculation3dEnhanced> selection = new([.. SelectedCalculationsView.OfType<CalculationViewInfo>().ToList().Select(calc => calc.Calculation)]);
                Canvas c = new();
                _ = c.Children.Add(new PackIconMaterial { Kind = PackIconMaterialKind.Calculator });
                CalculationViews = new CollectionViewSource
                {
                    Source = Calculations?.Select(calc => new CalculationViewInfo()
                    {
                        Name = calc.Name,
                        Calculation = calc,
                        Icon = c,
                        Group = CalculationViewManager.Group.MISC,
                    }).ToList()
                }.View;
                CalculationViews.SortDescriptions.Add(new SortDescription(nameof(CalculationViewInfo.Group), ListSortDirection.Ascending));
                CalculationViews.GroupDescriptions.Add(new PropertyGroupDescription(nameof(CalculationViewInfo.Group)));
                // Restore selection
                SelectedCalculationsView = new ArrayList(CalculationViews.OfType<CalculationViewInfo>()
                    .Where(view => selection.Contains(view.Calculation))
                    .ToList());
            });
#if PERFORMANCECHECK
            StopWatchHelper.Stop(ref watch, name, logger);
            watch = null;
#endif
        }
        #endregion

        #region Tabs
        bool IsTabAvailable(DashboardTabContentType tab)
        {
            string header = GetLocalizedTabName(tab);
            DragablzTabItem? exists = TabItems?.FirstOrDefault(availableTab => availableTab.Header == header);
            return exists is not null;
        }

        void RefreshTabs()
        {
#if PERFORMANCECHECK
            string name = $"{nameof(DashboardHostViewModel)}.{nameof(RefreshTabs)}";
            Stopwatch watch = new();
            StopWatchHelper.Start(ref watch, name, logger);
#endif
            foreach (DragablzTabItem tab in TabItems)
            {
                switch (tab.View)
                {
                    case DashboardCalculatorView c1:
                        Task.Run(c1.OnViewVisibleAsync);
                        break;
                    case DashboardGcodeEditorView c2:
                        Task.Run(c2.OnViewVisibleAsync);
                        break;
                    case DashboardGcodeViewerView c3:
                        c3.OnViewVisible();
                        break;
                    case DashboardStlViewerView c4:
                        //c4.OnViewVisibleAsync();
                        Task.Run(c4.OnViewVisibleAsync);
                        break;
                    default:
                        break;
                }
            }
#if PERFORMANCECHECK
            StopWatchHelper.Stop(ref watch, name, logger);
            watch = null;
#endif
        }
        #endregion

        //public async void AddTab(string host = null)
        public async Task AddTab(string? host = null)
        {
            try
            {
                _tabId++;
                CustomDialog _dialog = new() { Title = Strings.Printers };
                DashboardSelectTabContentDialogViewModel viewModel = new(async instance =>
                {
                    await DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    DragablzTabItem item = TabItems.FirstOrDefault(i => i.Header == instance.TabContent.ToString());
                    if (item == null)
                    {
                        UserControl view = null;
                        view = instance.TabContent switch
                        {
                            DashboardTabContentType.Calculator => new DashboardCalculatorView(instance.TabContent),
                            DashboardTabContentType.StlViewer => new DashboardStlViewerView(instance.TabContent),
                            DashboardTabContentType.GcodeViewer => new DashboardGcodeViewerView(instance.TabContent),
                            DashboardTabContentType.GcodeEditor => new DashboardGcodeEditorView(instance.TabContent),
                            _ => new DashboardCalculatorView(instance.TabContent),
                        };
                        if (view is not null)
                        {
                            TabItems.Add(new DragablzTabItem(GetLocalizedTabName(instance.TabContent), view, _tabId));
                        }
                        SelectedTabIndex = TabItems.Count - 1;
                    }
                    else
                    {
                        SelectedTabIndex = TabItems.IndexOf(item);
                    }
                }, instance =>
                {
                    _ = DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                }
                , DialogCoordinator
                );

                _dialog.Content = new DashboardSelectTabDialogView()
                {
                    DataContext = viewModel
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

        #region LifeCycle
        public async Task OnViewVisibleAsync()
        {
#if PERFORMANCECHECK
            string name = $"{nameof(DashboardHostViewModel)}.{nameof(OnViewVisibleAsync)}";
            Stopwatch watch = new();
            StopWatchHelper.Start(ref watch, name, logger);
#endif
            await Task.Run(async () =>
            {
                await LoadDatabaseSettings();
                await DispatchManager.UpdateUIThreadSaveAsync(() =>
                {
                    RefreshTabs();
                    OnPropertyChanged(nameof(IsLicenseValid));
                    //LoadDefaults();
                    InitRepetierServerPro();
                    InitOctoPrint();
                });
            });
#if PERFORMANCECHECK
            StopWatchHelper.Stop(ref watch, name, logger);
            watch = null;
#endif
        }

        public void OnViewHide()
        {

        }
        #endregion
    }
}
