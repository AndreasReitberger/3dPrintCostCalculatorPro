namespace PrintCostCalculator3d.Enums
{
    public enum ApplicationSettingsKey
    {
        #region Database
        Database_Migrated,
        #endregion

        #region EULA
        EULA_Agreed,
        EULA_DateOfAgreement,
        #endregion

        #region General
        General_ApplicationList,
        General_OpenCalculationResultView,
        General_NewCalculationWhenCalculate,
        General_SetLoadedCalculationAsSelected,
        General_BackgroundJobInterval,
        General_DefaultApplicationViewName,
        General_HistoryListEntries,
        General_OverwriteCurrencySymbol,
        General_OverwriteNumberFormats,
        General_CurrencySymbol,
        General_OverwriteCultureCode,
        General_PrintServer,
        #endregion

        #region Application
        Application_ExpandApplicationView,
        #endregion

        #region Presets (keep legacy database key names)
        Firebase_SyncOnStartup,
        Firebase_ClearPresetsBeforeSyncing,
        #endregion

        #region Updater
        // Values 18 and 19 were used by the retired account settings.
        Update_CheckForUpdatesAtStartup = 20,
        Update_UseNewUpdater,
        Update_IncludeBetaVersions,
        Update_IncludeAlphaVersions,
        #endregion

        #region Window
        Window_MinimizeInsteadOfTerminating,
        Window_MinimizeToTrayInsteadOfTaskbar,
        Window_ConfirmClose,
        Window_MultipleInstances,
        #endregion

        #region Tray
        TrayIcon_AlwaysShowIcon,
        #endregion

        #region Language
        Localization_CultureCode,
        #endregion

        #region License
        Licenses,
        License_IsFirstStart,
        #endregion

        #region Appearance
        Appearance_AppTheme,
        Appearance_EnableTransparency,
        Appearance_Opacity,
        #endregion

        #region Logger
        EventLogger_EnableLogging,
        EventLogger_AmountSavedLogs,
        #endregion

        #region Exporter
        Exporter_AddCompanyInfo,
        Exporter_AddLogo,
        Exporter_AddVatId,
        Exporter_AddPhoneNumber,
        Exporter_AddFaxNumber,
        Exporter_AddEmail,
        Exporter_AddWebsite,
        Exporter_AddCustomer,
        Exporter_AddDate,
        Exporter_AddDetailedCostBreakdown,
        Exporter_AddFileList,
        Exporter_AddAttributionLine,
        Exporter_ShowMarginOnCustomerExports,
        Exporter_AddChart,
        #endregion

        #region Exporter Excel
        ExporterExcel_TemplatePath,
        ExporterExcel_Templates,
        ExporterExcel_WriteToTemplate,
        ExporterExcel_LastExportPath,
        ExporterExcel_LastExportAsPdf,
        #endregion

        #region Dashboard
        Dashboard_Tabs,
        #endregion

        #region Views
        GcodeInfo_ExpandView,
        GcodeInfo_ProfileWidth,

        GcodeViewer_ExpandProfileView,
        GcodeViewer_ProfileWidth,

        GcodeMultiParse_ExpandView,
        GcodeMultiParse_ProfileWidth,

        AdvancedViewer_ExpandView,
        AdvancedViewer_ProfileWidth,
        #endregion

        #region Calculations
        Calculation_ListViewItemTemplate,
        Calculation_UseVolumeForCalculation,
        Calculation_DefaultPrintersLib,
        Calculation_DefaultMaterialsLib,
        Calculation_DefaultWorkstepsLib,
        Calculation_Margin,
        Calculation_ApplyEnhancedMarginSettings,
        Calculation_ExcludeWorkstepsFromMarginCalculation,
        Calculation_ExcludePrinterCostsFromMarginCalculation,
        Calculation_ExcludeMaterialCostsFromMarginCalculation,
        Calculation_ExcludeHandlingFeeFromMarginCalculation,
        Calculation_ApplyHandlingFeePerFile,
        Calculation_FailRate,
        Calculation_Filament_ApplyNozzleWearCosts,
        Calculation_Filament_NozzleReplacementCosts,
        Calculation_Filament_NozzleWearFactorPerPrintJob,
        Calculation_Filament_ApplyPrintSheetWearCosts,
        Calculation_Filament_PrintSheetReplacementCosts,
        Calculation_Filament_PrintSheetWearFactorPerPrintJob,
        Calculation_Filament_ApplyMultiMaterialCosts,
        Calculation_Filament_MultiMaterialChangeCosts,
        Calculation_Filament_MultiMaterialChangesPerPrint,
        Calculation_Filament_MultiMaterialAllSelectetMaterialsAreUsed,
        Calculation_Filament_ApplyFilamentDryingCosts,
        Calculation_Filament_FilamentDryerReplacementCosts,
        Calculation_Filament_FilamentDryerWearFactorPerPrintJob,
        Calculation_Filament_FilamentDryerEnergyCosts,
        Calculation_Filament_FilamentDryerDuration,
        Calculation_Filament_FilamentDryerEnergyConsumption,
        Calculation_Resin_ApplyGlovesCosts,
        Calculation_Resin_GlovesPerPrintJob,
        Calculation_Resin_GlovesInPackage,
        Calculation_Resin_GlovesPackagePrice,
        Calculation_Resin_ApplyFilterCosts,
        Calculation_Resin_FiltersPerPrintJob,
        Calculation_Resin_FiltersInPackage,
        Calculation_Resin_FiltersPackagePrice,
        Calculation_Resin_ApplyWashingCosts,
        Calculation_Resin_IsopropanolContainerContent,
        Calculation_Resin_IsopropanolContainerPrice,
        Calculation_Resin_IsopropanolPerPrintJob,
        Calculation_Resin_ApplyCuringCosts,
        Calculation_Resin_CuringCostsPerHour,
        Calculation_Resin_CuringDurationInMinutes,
        Calculation_Resin_ApplyResinTankWearCosts,
        Calculation_Resin_ResinTankReplacementCosts,
        Calculation_Resin_ResinTankWearFactorPerPrintJob,
        Calculation_SLS_ApplyRefreshing,
        Calculation_ApplyEnergyCosts,
        Calculation_ApplyProcedureSpecificAdditions,
        Calculation_LastProcedure,
        Calculation_SelectedInfoTab,
        Calculation_ApplyCustomAdditions,
        Calculation_PowerLevel,
        Calculation_EnergyCosts,
        Calculation_HandlingFee,
        Calculation_ApplyTaxRate,
        Calculation_TaxRate,
        Calculation_ShowGcodeInfos,
        Calculation_ShowGcodeGrid,
        Calculation_ApplyCustomer,
        Calculation_ReloadCalculationsOnStartup,
        Calculation_CustomAdditions,
        #endregion

        #region Gcode Parser        
        GcodeParser_PrinterConfig,
        GcodeParser_PrinterConfigs,
        GcodeParser_PreferValuesInCommentsFromKnownSlicers,
        #endregion

        #region Helix
        Helix_ShowCameraInfo,
        Helix_RotateAroundMouseDownPoint,
        #endregion

        #region Company
        Company_Name,
        Company_Address,
        Company_City,
        Company_ZipCode,
        Company_Country,
        Company_Phone,
        Company_VatId,
        Company_Logo,
        Company_LogoWidth,
        Company_Fax,
        Company_Website,
        Company_Email,
        Company_LogoPath,
        #endregion

        #region LexOffice
        LexOffice_EnableLexOfficeSync,
        LexOffice_EnableSync,
        LexOffice_EnableSyncOnStartup,
        LexOffice_AccessToken,
        #endregion

        #region SevDesk
        SevDesk_EnableSync,
        SevDesk_EnableSyncOnStartup,
        SevDesk_AccessToken,
        #endregion

        #region Repetier Server
        RepetierServerPro_ShowFunctions,
        RepetierServerPro_FirstStart,
        RepetierServerPro_Servers,
        RepetierServerPro_Address,
        RepetierServerPro_Port,
        RepetierServerPro_API,
        RepetierServerPro_LastPrinterSlug,
        RepetierServerPro_EnableLogging,
        RepetierServerPro_EnableSecureConnection,
        RepetierServerPro_ShowNote,
        RepetierServerPro_ExpandView,
        RepetierServerPro_ProfileWidth,
        RepetierServerPro_UpdateInterval,
        RepetierServerPro_ShowCurrentConnectionInfos,
        RepetierServerPro_Panel_ExpandView,
        RepetierServerPro_Panel_ProfileWidth,
        RepetierServerPro_ShowCurrentPrintInfos,
        RepetierServerPro_ShowWebCam,
        RepetierServerPro_LastUsedServerId,
        #endregion

        #region OctoPrint
        OctoPrint_ShowFunctions,
        OctoPrint_FirstStart,
        OctoPrint_Servers,
        OctoPrint_UpdateInterval,
        OctoPrint_Address,
        OctoPrint_API,
        OctoPrint_LastUsedPrinter,
        OctoPrint_EnableLogging,
        OctoPrint_EnableSecureConnection,
        OctoPrint_ShowNote,
        OctoPrint_Panel_ExpandView,
        OctoPrint_Panel_ProfileWidth,
        OctoPrint_ShowCurrentPrintInfos,
        OctoPrint_ShowCurrentConnectionInfos,
        OctoPrint_ShowWebCam,
        OctoPrint_SaveSettingsOnServer,
        OctoPrint_AutoConnectOnStartup,
        OctoPrint_ExpandView,
        OctoPrint_ProfileWidth,
        OctoPrint_LastUsedServerId,
        #endregion

        #region Slicers
        Slicer_Slicers,
        Slicer_Commands,
        Slicer_ActiveSlicer,
        #endregion

        #region Materials
        Material_DefaultAttributes,
        #endregion

        Update_OpenSourceNotice160Shown,

    }
}
