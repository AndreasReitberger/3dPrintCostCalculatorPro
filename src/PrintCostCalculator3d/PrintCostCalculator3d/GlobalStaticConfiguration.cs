using AndreasReitberger.Print3d.SQLite.MaterialAdditions;
#if NETFRAMEWORK
using HelixToolkit.Wpf.SharpDX;
#else
using HelixToolkit.SharpDX.Core;
#endif
using PrintCostCalculator3d.Models.Exporter;
using PrintCostCalculator3d.Resources.Localization;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace PrintCostCalculator3d
{
    public class GlobalStaticConfiguration
    {
        // App Secret Manager
        public static string App_Secret = "PrintCostCalculator3d";
        // Type to search (verage type speed --> 187 chars/min)
        public static TimeSpan SearchDispatcherTimerTimeSpan => new(0, 0, 0, 0, 750);
        public static TimeSpan CredentialsUILockTime => new(0, 0, 120);

        // Filter
        public static string ApplicationFileExtensionFilter => "Application (*.exe)|*.exe";
        public static string DatabaseFileExtensionFilter => "Database (*.db)|*.db";

        // Settings
        public static ApplicationName General_DefaultApplicationViewName => ApplicationName.Dashboard;
        public static int General_BackgroundJobInterval => 15;
        public static int General_HistoryListEntries => 5;
        public static double Appearance_Opacity => 0.85;

        public static bool Window_AllowMultipleInstances = true;

        // Support
        public static string SupportEmail = "kontakt@andreas-reitberger.de";
        public static string SupportUri = "https://andreas-reitberger.de/en/kontaktiere-uns/";
        public static string AccountUri = "https://andreas-reitberger.de/en/mein-konto/license-manage/";
        public static string DocumentationUri = "https://andreas-reitberger.de/en/docs/3d-druckkosten-kalkulator/";

        // License
        public static string LicenseUriEnvato = "codecanyon.net";

        public static string LicenseUri = "andreas-reitberger.de";
        public static string LicenseProductName = "AR-3DDKKV2";

        public static string GoProUri = "https://andreas-reitberger.de/en/produkt-kategorie/3d-druckkosten-kalkulator/";

        // Envato
        public static string AuthorSalesEnpointUri = $"https://api.envato.com/v3/market/author/sale";//$"https://api.envato.com/v3/market/buyer/purchase";
        public static string ItemId = "22886235";
        public static string AccessToken = "IMlyqC1mDVaprCxhl70ZANAJZtkIkQwz"; // "xYn434gnROSO3I6169kwUV7wlUrAOlx0"; //"etf7ESaYXhNsprPGlTxLcB0B1AsUZZ4z";

        // EULA
        public static string EulaOnlinePath = "https://andreas-reitberger.de/wp-content/uploads/2015/12/eula-3d-print-cost-calcualtor-english.pdf";
        public static string EulaLocalPath = @"EULA\eula-3d-print-cost-calcualtor-english.txt";

        // Fixes
        public static double FloatPointFix => 1.0;

        // Gcode Viewer
        public static double GcodeInfo_WidthCollapsed => 40;
        public static double GcodeInfo_DefaultWidthExpanded => 150;
        public static double GcodeInfo_MaxWidthExpanded => 250;
        // Gcode Multiple file parser
        public static double GcodeMultiParser_WidthCollapsed => 40;
        public static double GcodeMultiParser_DefaultWidthExpanded => 250;
        public static double GcodeMultiParser_MaxWidthExpanded => 450;

        public static string[] Gcode_ValidFileTypes = new string[] { ".gcode", ".gco", ".gc" };
        // Calculation Viewer
        public static double CalculationView_WidthCollapsed => 40;
        public static double CalculationView_DefaultWidthExpanded => 450;
        public static double CalculationView_MaxWidthExpanded => 550;
        public static bool CalculationView_UseVolumeForCalculation => true;
        // Repetier View
        public static double Repetier_WidthCollapsed => 40;
        public static double Repetier_DefaultWidthExpanded => 450;
        public static double Repetier_MaxWidthExpanded => 550;

        public static double RepetierServerPro_Panel_WidthCollapsed => 40;
        public static double RepetierServerPro_Panel_DefaultWidthExpanded => 250;
        public static double RepetierServerPro_Panel_MaxWidthExpanded => 550;

        public static bool RepetierServerPro_Default_ShowFunctions = true;

        public static int RepetierServerPro_DefaultUpdateInterval = 2;
        public static int RepetierServerPro_MinUpdateInterval = 1;
        public static int RepetierServerPro_MaxUpdateInterval = 5;
        public static int RepetierServerPro_DefaultPort = 3344;

        // OctoPrint View
        public static double OctoPrint_WidthCollapsed => 40;
        public static double OctoPrint_DefaultWidthExpanded => 450;
        public static double OctoPrint_MaxWidthExpanded => 550;

        public static double OctoPrint_Panel_WidthCollapsed => 40;
        public static double OctoPrint_Panel_DefaultWidthExpanded => 250;
        public static double OctoPrint_Panel_MaxWidthExpanded => 550;

        public static bool OctoPrint_Default_ShowFunctions = true;

        public static int OctoPrint_DefaultUpdateInterval = 2;
        public static int OctoPrint_MinUpdateInterval = 1;
        public static int OctoPrint_MaxUpdateInterval = 5;
        public static int OctoPrint_DefaultPort = 80;

        // Additional versions
        public static string downloadWebCamVersionUri = "https://drive.google.com/open?id=1d1hiIq_qQ78dAl0CuxT7f0JsJF3UnkWL";

        // Firebase
        public static string Firebase_AuthKey = "VYtufjvl7JrSJB9wKO9NZ3R5AzA3Kf5fiXXODreq";

        // Helix
        #region Helix

        public static bool Helix_RotateArountMouseDownPoint = true;
        public static bool Helix_ShowCameraInfo = false;
        public static EffectsManager DefaulftEffectManager = new DefaultEffectsManager();

        #endregion

        #region NewUpdater
        public static bool Update_UseNewUpdater = false;
        #endregion

        #region Customers

        #region LexOffice
        public static string LexOffice_RefUri = "https://tidd.ly/3GyiDmT";
        #endregion

        #region SevDesk
        public static string SevDesk_RefUri = "https://tidd.ly/3nJe3KH";
        #endregion

        #endregion

        #region Database
        public static string Database_FolderName = "Database";
        public static string Database_FileExtension = "db";

        public static string Database_DataStorageFolder = "";
        public static string Database_DataStorageFile = "Data";

        public static string Database_SettingsStorageFolder = "";
        public static string Database_SettingsStorageFile = "Settings";

        public static string Database_SettingsPresetsFile = "Presets";
        #endregion

        #region Defaults
        public static string DefaultLanguageCode = "en-US";
        public static string DefaultCurrencySymbol = "$";

        public static List<Material3dType> DefaultMaterialTypes = new()
        {
            // Filaments
            new Material3dType(Guid.Parse("8e484dcc-c4d5-46ab-beeb-af51cb3a68ed"), Material3dFamily.Filament, "PLA"),
            new Material3dType(Guid.Parse("622260a0-b22f-46e0-b374-a910e3e235a6"), Material3dFamily.Filament, "ABS"),
            new Material3dType(Guid.Parse("0e07ac70-41b8-406e-8552-ac6f865720d6"), Material3dFamily.Filament, "ASA"),
            new Material3dType(Guid.Parse("c44f621d-cbf5-40a1-bddf-28796008ae3c"), Material3dFamily.Filament, "PET"),
            new Material3dType(Guid.Parse("a393bec9-914e-48b6-9443-8e87d6d9ddf1"), Material3dFamily.Filament, "PETG"),
            new Material3dType(Guid.Parse("0e435ca7-e9db-4b61-8688-aa97871ffafb"), Material3dFamily.Filament, "FLEX"),
            new Material3dType(Guid.Parse("dccd7bc7-f11a-4dd0-87eb-c0a9997514ed"), Material3dFamily.Filament, "HIPS"),
            new Material3dType(Guid.Parse("8ad8b3aa-0ec5-4c74-9cf7-6d31fbdd55b8"), Material3dFamily.Filament, "EDGE"),
            new Material3dType(Guid.Parse("2fccb43e-c960-4ee1-a991-5fade4312f6d"), Material3dFamily.Filament, "NGEN"),
            new Material3dType(Guid.Parse("f2d85e22-322d-43b4-a30e-4deb3e1e0bd5"), Material3dFamily.Filament, "NYLON"),
            new Material3dType(Guid.Parse("bb49bbb2-3755-4599-9d23-d2816def487a"), Material3dFamily.Filament, "PVA"),
            new Material3dType(Guid.Parse("12484168-2cd0-4c24-9a6e-dffd9500dae9"), Material3dFamily.Filament, "PC"),
            new Material3dType(Guid.Parse("02665507-53f7-4556-82fe-3fc6c9d2ceff"), Material3dFamily.Filament, "PP"),
            new Material3dType(Guid.Parse("02c2d7c4-50dd-4cf4-b6de-bc4df2c29bba"), Material3dFamily.Filament, "PEI"),
            new Material3dType(Guid.Parse("f60bffeb-fbcc-436e-8ccd-53eb4050ad58"), Material3dFamily.Filament, "PEEK"),
            new Material3dType(Guid.Parse("59a7b1df-00f9-475d-af08-89f4c1506178"), Material3dFamily.Filament, "PEKK"),
            new Material3dType(Guid.Parse("1b3ddb51-f668-4126-aaa7-b482dce492ac"), Material3dFamily.Filament, "POM"),
            new Material3dType(Guid.Parse("424a3caf-3421-4d7d-b058-5179632c2b02"), Material3dFamily.Filament, "PSU"),
            new Material3dType(Guid.Parse("348118be-2b59-43ab-a149-bafb4b5dfb57"), Material3dFamily.Filament, "PVDF"),
            new Material3dType(Guid.Parse("f8dc5259-d09d-4293-9b65-98326a6d910d"), Material3dFamily.Filament, "SCAFF"),
            new Material3dType(Guid.Parse("5deef566-833e-4ceb-8f75-7dc94ebd64a0"), Material3dFamily.Filament, "MISC"),

            // Resin
            new Material3dType(Guid.Parse("4868d168-c0d6-473c-8dd3-48ff8bc1fe4f"), Material3dFamily.Resin, "TOUGH"),
            new Material3dType(Guid.Parse("cf353137-9cc4-438b-881b-59cf499367a8"), Material3dFamily.Resin, "CAST"),
            new Material3dType(Guid.Parse("717e5cb2-e105-4fe3-8770-039319f051c4"), Material3dFamily.Resin, "WASHABLE"),
            new Material3dType(Guid.Parse("506a0be3-54f4-44e8-bf33-6b61a91a7cb0"), Material3dFamily.Resin, "FLEX"),
            new Material3dType(Guid.Parse("21448075-93dc-4b70-8a87-8aff551fec5d"), Material3dFamily.Resin, "DENTAL"),
            new Material3dType(Guid.Parse("00c691aa-a3cb-44b9-813e-77fa0d35ad83"), Material3dFamily.Resin, "BIO"),
            new Material3dType(Guid.Parse("4be202b8-cf0a-4b09-845e-e6353d5f94fb"), Material3dFamily.Resin, "RAPID"),
            new Material3dType(Guid.Parse("747a5849-7609-4eff-866b-363438682095"), Material3dFamily.Resin, "MISC"),

            // Powder
            new Material3dType(Guid.Parse("e310404a-ef1c-4f09-b8c3-517e67b94019"), Material3dFamily.Powder, "Alumide", "PA12-MED(Al)"),
            new Material3dType(Guid.Parse("3f20ad59-f300-4a50-8aa2-8d6dcf78475d"), Material3dFamily.Powder, "CarbonMide", "PA12-CF"),
            new Material3dType(Guid.Parse("28df1545-2d21-493c-addb-b16e047bb7d7"), Material3dFamily.Powder, "EOS PEEK HP3", "PEEK"),
            new Material3dType(Guid.Parse("d74ec5fb-19ef-41f0-b595-e2cf819d3b3e"), Material3dFamily.Powder, "PA 1101", "PA11"),
            new Material3dType(Guid.Parse("f1447978-a9d9-4a51-bfa8-8620d9a95174"), Material3dFamily.Powder, "PA 1102 Black", "PA11"),
            new Material3dType(Guid.Parse("7990e554-4aeb-4781-adb5-4c1db4c31bfa"), Material3dFamily.Powder, "PA 2105", "PA12"),
            new Material3dType(Guid.Parse("1df654ec-265a-4dc7-b004-3d48cdafddba"), Material3dFamily.Powder, "PA 2200 Balance 1.0", "PA12"),
            new Material3dType(Guid.Parse("ce1ad7bc-23ee-487f-b8a3-23cc5407f2cd"), Material3dFamily.Powder, "PA 2200 Performance 1.0", "PA12"),
            new Material3dType(Guid.Parse("d1af5a71-4a41-4b0f-b48f-60cc734f9353"), Material3dFamily.Powder, "PA 2200 Speed 1.0", "PA12"),
            new Material3dType(Guid.Parse("3dbb8e2c-3920-4242-a2a1-653f490abdc1"), Material3dFamily.Powder, "PA 2200 Top Speed 1.0", "PA12"),
            new Material3dType(Guid.Parse("19aec2f7-8e22-4d98-9d25-836b3add4e86"), Material3dFamily.Powder, "PA 2201", "PA12"),
            new Material3dType(Guid.Parse("deee8df0-8888-47d4-9866-564decf9caf6"), Material3dFamily.Powder, "PA 2202 Black", "PA12"),
            new Material3dType(Guid.Parse("f1f2c1a3-c525-4ccb-a49e-01880a060af2"), Material3dFamily.Powder, "PA 2210 FR", "PA12 FR"),
            new Material3dType(Guid.Parse("3d6c6b2c-149c-4d6e-b20a-ca139686d4e3"), Material3dFamily.Powder, "PA 2241 FR", "PA12"),
            new Material3dType(Guid.Parse("f9e4ad77-64eb-440a-a88f-4fe69ce4c782"), Material3dFamily.Powder, "PA 2100 GF", "PA12-GB"),
            new Material3dType(Guid.Parse("6472498c-25e8-453e-b7f4-efe3f22008eb"), Material3dFamily.Powder, "PP 1101", "PA12-MED(Al)"),
            new Material3dType(Guid.Parse("135d2eb5-90b9-4133-9da7-1afbd632b2e0"), Material3dFamily.Powder, "PrimeCast 101", "PP"),
            new Material3dType(Guid.Parse("98b62619-14f5-4c9e-8518-797b9565c2fa"), Material3dFamily.Powder, "PrimePart® PLUS PA 2221", "PA12"),
            new Material3dType(Guid.Parse("69fd5614-779a-4df5-b7b4-29854daf75c5"), Material3dFamily.Powder, "PrimePart® ST PEBA 2301", "TPA"),
            new Material3dType(Guid.Parse("3c589b7e-6633-44e2-8d33-56e902ed0698"), Material3dFamily.Powder, "MISC"),

            // Misc 
            new Material3dType(Guid.Parse("349e42d7-b475-4862-a3ba-76c7dd1a1be6"), Material3dFamily.Misc, "MISC"),
        };

        public static List<string> MaterialAttributes = new()
        {
            // Filaments
            Strings.TemperatureNozzle,
            Strings.TemperatureHeatedBed,
            Strings.TemperatureDrying,
            Strings.DurationDrying,

            // Resin
            Strings.DurationCuring,
        };

        public static List<Manufacturer> DefaultManufacturers = new()
        {
            new Manufacturer()
            {
                Id = Guid.Parse("7a6cf9b5-d45f-4a85-93f9-501ba27c1063"),
                Name = "Prusa Research",
                Website = "http://www.prusa3d.com/#a_aid=AndreasReitberger",
                CountryCode = "CZ"
            },
            new Manufacturer()
            {
                Id = Guid.Parse("ce7f0e1d-ff6e-450a-9191-91c4758f2084"),
                Name = "Anycubic",
                Website = "https://www.anycubic.com/",
                CountryCode = "CN"
            },
            new Manufacturer()
            {
                Id = Guid.Parse("c235af99-3b16-470a-b2cf-16e0a8c9c88d"),
                Name = "Snapmaker",
                Website = "https://snapmaker.com/",
                CountryCode = "CN"
            },
            new Manufacturer()
            {
                Id = Guid.Parse("1661b6d7-88b0-41fd-8295-54103c4df102"),
                Name = "Elegoo",
                Website = "https://www.elegoo.com/",
                CountryCode = "CN"
            },
            new Manufacturer()
            {
                Id = Guid.Parse("e0af419c-08bc-4ed8-8688-af93f80a1825"),
                Name = "Formlabs",
                Website = "https://formlabs.com/",
                CountryCode = "US"
            },
            new Manufacturer()
            {
                Id = Guid.Parse("1d657883-2430-4b18-a07d-33b08c7b618a"),
                Name = "CR-3D",
                Website = "https://www.cr3d.de/",
                CountryCode = "DE"
            },
            new Manufacturer()
            {
                Id = Guid.Parse("5febfb8c-dcf2-49ec-bc71-6c0fa7ebdd3f"),
                Name = "Flashforge",
                Website = "https://www.flashforge.com/",
                CountryCode = "CN"
            },
            new Manufacturer()
            {
                Id = Guid.Parse("7dba880f-e003-465d-b137-24feed5ba60a"),
                Name = "Creality3D",
                Website = "https://www.creality3dofficial.eu/",
                CountryCode = "CN"
            },
            new Manufacturer()
            {
                Id = Guid.Parse("1b6da6be-4a75-4d62-b607-bd98926c984d"),
                Name = "innovatiQ",
                Website = "https://www.innovatiq.com/",
                CountryCode = "DE"
            },
            new Manufacturer()
            {
                Id = Guid.Parse("304a2d9c-5bd7-4018-9b3d-ecdcb2ba0130"),
                Name = "Zortrax",
                Website = "https://zortrax.com/",
                CountryCode = "PL"
            },
        };

        public static List<ExporterTemplate> DefaultTemplates = new()
        {
            new ExporterTemplate()
            {
                Id = Guid.NewGuid(),
                IsDefault = true,
                Name = Strings.DefaultExcelOfferExporterTemplate,
                TemplatePath = @"Resources\TemplatesExporter\export_template.xlsx",

                ExporterTarget = ExporterTarget.List,
                Settings = new ObservableCollection<ExporterSettings>()
                {
                    new ExporterSettings() {
                        Id = Guid.NewGuid(),
                        Coordinates = new ExcelCoordinates() {Column = "B", Row = 23},
                        Attribute = ExporterAttribute.Attributes.FirstOrDefault(attr => attr.Property == ExporterProperty.CalculationList && attr.Target == ExporterTarget.List),
                        WorkSheetName = "OfferTemplate"
                    }
                }
            },
            new ExporterTemplate()
            {
                Id = Guid.NewGuid(),
                IsDefault = true,
                Name = Strings.DefaultExcelSingleCalculationTemplate,
                TemplatePath = @"Resources\TemplatesExporter\export_single_template.xlsx",
                ExporterTarget = ExporterTarget.Single,
                Settings = new ObservableCollection<ExporterSettings>()
                {
                    new ExporterSettings() {
                        Id = Guid.NewGuid(),
                        Coordinates = new ExcelCoordinates() {Column = "B", Row = 3},
                        Attribute = ExporterAttribute.Attributes.FirstOrDefault(attr => attr.Property == ExporterProperty.CalculationPriceMaterial && attr.Target == ExporterTarget.Single),
                        WorkSheetName = "Data"
                    },
                    new ExporterSettings() {
                        Id = Guid.NewGuid(),
                        Coordinates = new ExcelCoordinates() {Column = "B", Row = 4},
                        Attribute = ExporterAttribute.Attributes.FirstOrDefault(attr => attr.Property == ExporterProperty.CalculationPriceEnergy && attr.Target == ExporterTarget.Single),
                        WorkSheetName = "Data"
                    },
                    new ExporterSettings() {
                        Id = Guid.NewGuid(),
                        Coordinates = new ExcelCoordinates() {Column = "B", Row = 5},
                        Attribute = ExporterAttribute.Attributes.FirstOrDefault(attr => attr.Property == ExporterProperty.CalculationPricePrinter && attr.Target == ExporterTarget.Single),
                        WorkSheetName = "Data"
                    },
                    new ExporterSettings() {
                        Id = Guid.NewGuid(),
                        Coordinates = new ExcelCoordinates() {Column = "B", Row = 6},
                        Attribute = ExporterAttribute.Attributes.FirstOrDefault(attr => attr.Property == ExporterProperty.CalculationPriceWorksteps && attr.Target == ExporterTarget.Single),
                        WorkSheetName = "Data"
                    },
                    new ExporterSettings() {
                        Id = Guid.NewGuid(),
                        Coordinates = new ExcelCoordinates() {Column = "B", Row = 7},
                        Attribute = ExporterAttribute.Attributes.FirstOrDefault(attr => attr.Property == ExporterProperty.CalculationPriceTax && attr.Target == ExporterTarget.Single),
                        WorkSheetName = "Data"
                    },
                    new ExporterSettings() {
                        Id = Guid.NewGuid(),
                        Coordinates = new ExcelCoordinates() {Column = "B", Row = 8},
                        Attribute = ExporterAttribute.Attributes.FirstOrDefault(attr => attr.Property == ExporterProperty.CalculationPriceHandling && attr.Target == ExporterTarget.Single),
                        WorkSheetName = "Data"
                    },
                    new ExporterSettings() {
                        Id = Guid.NewGuid(),
                        Coordinates = new ExcelCoordinates() {Column = "B", Row = 9},
                        Attribute = ExporterAttribute.Attributes.FirstOrDefault(attr => attr.Property == ExporterProperty.CalculationMargin && attr.Target == ExporterTarget.Single),
                        WorkSheetName = "Data"}
                }
            }
        };
        #endregion
    }
}
