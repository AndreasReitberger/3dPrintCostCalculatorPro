using System.Collections.Generic;
using System.Linq;


namespace PrintCostCalculator3d.Models.Documentation
{
    public partial class DocumentationManager : ObservableObject
    {
        public const string DocumentationBaseUrl = @"https://ar3dp.de/en/docs/3d-druckkosten-kalkulator/";

        public static List<DocumentationInfo> List =>
        [
            new DocumentationInfo(DocumentationIdentifier.MachineHourRateCalculator, @"module/maschinenstundensatz-berechnen"),
            new DocumentationInfo(DocumentationIdentifier.RepetierServerProDashboard, @"module/repetier-server-pro-dashboard/"),
            new DocumentationInfo(DocumentationIdentifier.OctoPrintDashboard, @"module/octoprint-dashboard/"),
            new DocumentationInfo(DocumentationIdentifier._3dPrintCostCalculation, @"module/druckkosten-kalkulator/"),
            new DocumentationInfo(DocumentationIdentifier._3dPrinters, @"module/3d-drucker/"),
            new DocumentationInfo(DocumentationIdentifier._3dMaterials, @"module/materialien/"),
            new DocumentationInfo(DocumentationIdentifier.AdditionalWorkSteps, @"module/zusaetzliche-arbeitsschritte-verwalten/"),

            //Dialogs
            new DocumentationInfo(DocumentationIdentifier.SlicerDialog, @"slicer/slicer-integrieren/"),
            new DocumentationInfo(DocumentationIdentifier.GcodeParser, @"parser/gcode-parser/"),

            new DocumentationInfo(DocumentationIdentifier.FirebaseSync, @"einstellungen/migration-der-daten-fuer-version-3-0/"),

        ];

        // Get localized documentation url (if available), else return the english page
        public static string CreateUrl(DocumentationIdentifier documentationIdentifier)
        {
            DocumentationInfo? info = List.FirstOrDefault(x => x.Identifier == documentationIdentifier);
            string url = DocumentationBaseUrl;
            if (info is not null)
                url += info.Path;
            return url;
        }

        public static void OpenDocumentation(DocumentationIdentifier documentationIdentifier)
        {
            // Source: https://stackoverflow.com/a/54763978/10083577
            new Process
            {
                StartInfo = new ProcessStartInfo(CreateUrl(documentationIdentifier))
                {
                    UseShellExecute = true
                }
            }.Start();
        }

        #region ICommands & Actions
        //public static ICommand OpenDocumentationCommand => new RelayCommand(OpenDocumentationAction);
        //[RelayCommand]
        void OpenDocumentation(object documentationIdentifier)
        {
            if (documentationIdentifier is not null)
                OpenDocumentation((DocumentationIdentifier)documentationIdentifier);
        }

        public static DocumentationIdentifier GetIdentifierByAppliactionName(ApplicationName? name)
        {
            return name switch
            {
                ApplicationName.None => DocumentationIdentifier.Default,
                ApplicationName.MachineHourRateCalc => DocumentationIdentifier.MachineHourRateCalculator,
                ApplicationName.RepetierServerProDashboard => DocumentationIdentifier.RepetierServerProDashboard,
                ApplicationName.OctoPrintDashboard => DocumentationIdentifier.OctoPrintDashboard,
                //case ApplicationName._3dPrintingCalcualtion:
                //    return DocumentationIdentifier._3dPrintCostCalculation;
                ApplicationName.Printers => DocumentationIdentifier._3dPrinters,
                ApplicationName.Materials => DocumentationIdentifier._3dMaterials,
                ApplicationName.Worksteps => DocumentationIdentifier.AdditionalWorkSteps,
                _ => DocumentationIdentifier.Default,
            };
        }
        #endregion
    }
}
