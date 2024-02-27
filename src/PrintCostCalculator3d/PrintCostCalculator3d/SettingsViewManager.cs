using MahApps.Metro.IconPacks;
using System.Collections.Generic;

namespace PrintCostCalculator3d
{
    [SupportedOSPlatform("windows")]
    public static class SettingsViewManager
    {
        // List of all applications
        public static List<SettingsViewInfo> List =>
        [
            // General
            new SettingsViewInfo(SettingsViewName.General, new PackIconMaterial{ Kind = PackIconMaterialKind.Layers }, Group.General),
            new SettingsViewInfo(SettingsViewName.Company, new PackIconMaterial{ Kind = PackIconMaterialKind.OfficeBuildingOutline }, Group.General),
            new SettingsViewInfo(SettingsViewName.Window, new PackIconPicolIcons { Kind = PackIconPicolIconsKind.BrowserWindow }, Group.General),
            new SettingsViewInfo(SettingsViewName.Appearance, new PackIconMaterial { Kind = PackIconMaterialKind.Palette }, Group.General),
            new SettingsViewInfo(SettingsViewName.Language, new PackIconMaterial { Kind = PackIconMaterialKind.Translate }, Group.General),
            new SettingsViewInfo(SettingsViewName.Update, new PackIconMaterial { Kind = PackIconMaterialKind.Download }, Group.General),
            // Calculator
            new SettingsViewInfo(SettingsViewName.Calculation, new PackIconMaterial { Kind = PackIconMaterialKind.Calculator }, Group.Calculator),
            new SettingsViewInfo(SettingsViewName.Printer, new PackIconMaterial { Kind = PackIconMaterialKind.Printer3d }, Group.Calculator),
            new SettingsViewInfo(SettingsViewName.Settings, new PackIconMaterialLight { Kind = PackIconMaterialLightKind.Cog }, Group.Calculator),
            new SettingsViewInfo(SettingsViewName.GlobalConfiguration, new PackIconMaterial { Kind = PackIconMaterialKind.CogSyncOutline }, Group.Calculator),

            // Applications
            new SettingsViewInfo(SettingsViewName.Repetier, new PackIconMaterial { Kind = PackIconMaterialKind.RemoteDesktop }, Group.Applications),
            new SettingsViewInfo(SettingsViewName.OctoPrint, new PackIconSimpleIcons{ Kind = PackIconSimpleIconsKind.OctopusDeploy }, Group.Applications),
            new SettingsViewInfo(SettingsViewName.Slicer,new PackIconModern{ Kind = PackIconModernKind.Slice }, Group.Applications),
            new SettingsViewInfo(SettingsViewName.Gcode,new PackIconModern{ Kind = PackIconModernKind.PageCode }, Group.Applications),

            // Database
            new SettingsViewInfo(SettingsViewName.Database,new PackIconMaterial{ Kind = PackIconMaterialKind.DatabaseSettingsOutline }, Group.Database),

            // Firebase
            new SettingsViewInfo(SettingsViewName.FirebaseData,new PackIconMaterial{ Kind = PackIconMaterialKind.Firebase }, Group.Firebase),
            
            // Customer
            new SettingsViewInfo(SettingsViewName.Customer,new PackIconMaterial{ Kind = PackIconMaterialKind.AccountHeartOutline }, Group.Customer),
            
            // Exporter
            new SettingsViewInfo(SettingsViewName.PdfExporter, new PackIconFileIcons{ Kind = PackIconFileIconsKind.AdobeAcrobat }, Group.Exporter),
            new SettingsViewInfo(SettingsViewName.ExcelExporter,new PackIconFileIcons { Kind = PackIconFileIconsKind.Excel }, Group.Exporter),

            // License
            new SettingsViewInfo(SettingsViewName.License,new PackIconMaterial{ Kind = PackIconMaterialKind.AccountKey }, Group.License),
            new SettingsViewInfo(SettingsViewName.EULA,new PackIconMaterial{ Kind = PackIconMaterialKind.AccountCheckOutline }, Group.License),

            // Debug
            new SettingsViewInfo(SettingsViewName.EventLogger,new PackIconMaterial{ Kind = PackIconMaterialKind.BugCheckOutline }, Group.Debug),

            // Privacy
            new SettingsViewInfo(SettingsViewName.PrivacyPolicy,new PackIconMaterial{ Kind = PackIconMaterialKind.AccountHeartOutline }, Group.Privacy),
        ];

        public static string TranslateName(SettingsViewName name)
        {
            return name switch
            {
                SettingsViewName.General => Resources.Localization.Strings.SettingsNameGeneral,
                SettingsViewName.Window => Resources.Localization.Strings.SettingsNameWindow,
                SettingsViewName.Appearance => Resources.Localization.Strings.SettingsNameAppearance,
                SettingsViewName.ExcelExporter => Resources.Localization.Strings.SettingsNameExcelExporter,
                SettingsViewName.PdfExporter => Resources.Localization.Strings.SettingsNamePdfExporter,
                SettingsViewName.Language => Resources.Localization.Strings.SettingsNameLanguage,
                SettingsViewName.Update => Resources.Localization.Strings.SettingsNameUpdate,
                SettingsViewName.Calculation => Resources.Localization.Strings.SettingsNameCalculation,
                SettingsViewName.Printer => Resources.Localization.Strings.SettingsNamePrinter,
                SettingsViewName.Settings => Resources.Localization.Strings.SettingsNameAppSettings,
                SettingsViewName.ImportExport => Resources.Localization.Strings.SettingsNameImportExport,
                SettingsViewName.Repetier => Resources.Localization.Strings.SettingsNameRepetierServer,
                SettingsViewName.OctoPrint => Resources.Localization.Strings.SettingsNameOctoPrint,
                SettingsViewName.Slicer => Resources.Localization.Strings.SettingsNameSlicer,
                SettingsViewName.Gcode => Resources.Localization.Strings.SettingsNameGcode,
                SettingsViewName.License => Resources.Localization.Strings.SettingsNameLicense,
                SettingsViewName.EULA => Resources.Localization.Strings.SettingsNameEULA,
                SettingsViewName.EventLogger => Resources.Localization.Strings.SettingsEventLogger,
                SettingsViewName.PrivacyPolicy => Resources.Localization.Strings.SettingsPrivacyPolicy,
                SettingsViewName.Customer => Resources.Localization.Strings.SettingsNameCustomers,
                SettingsViewName.Company => Resources.Localization.Strings.SettingsNameCompanyInfo,
                SettingsViewName.Database => Resources.Localization.Strings.SettingsDatabase,
                SettingsViewName.GlobalConfiguration => Resources.Localization.Strings.SettingsGlobalConfiguration,
                SettingsViewName.FirebaseData => Resources.Localization.Strings.SettingsGlobalFirebaseData,
                _ => Resources.Localization.Strings.SettingsNameNotFound,
            };
        }

        public static string TranslateGroup(Group group)
        {
            return group switch
            {
                Group.General => Resources.Localization.Strings.SettingsGroupGeneral,
                Group.Applications => Resources.Localization.Strings.SettingsGroupApps,
                Group.Exporter => Resources.Localization.Strings.SettingsGroupExporter,
                Group.License => Resources.Localization.Strings.SettingsGroupLicense,
                Group.Debug => Resources.Localization.Strings.SettingsGroupDebug,
                Group.Privacy => Resources.Localization.Strings.SettingsGroupPrivacyPolicy,
                Group.Customer => Resources.Localization.Strings.SettingsGroupCustomers,
                Group.Database => Resources.Localization.Strings.SettingsGroupDatabase,
                Group.Calculator => Resources.Localization.Strings.SettingsGroupCalculator,
                Group.Firebase => Resources.Localization.Strings.SettingsGroupFirebase,
                _ => Resources.Localization.Strings.SettingsGroupNotFound,
            };
        }


        public enum Group
        {
            General,
            Calculator,
            Applications,
            Database,
            Firebase,
            Customer,
            Exporter,
            License,
            Debug,
            Privacy,
        }
    }
}
