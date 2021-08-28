using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PrintCostCalculator3d
{

    public static class RepetierPrinterViewManager
    {
        // List of all applications
        public static List<RepetierPrinterViewInfo> List => new List<RepetierPrinterViewInfo>
        {
            /*
            // General
            new StationViewInfo(Name.General, new PackIconModern{ Kind = PackIconModernKind.Box }, Group.General),

            // Applications
            new StationViewInfo(Name.IPScanner, ApplicationViewManager.GetIconByName(ApplicationViewManager.Name.IPScanner), Group.Applications),
            */
        };

        public static string TranslateGroup(Group group)
        {
            switch (group)
            {
                case Group.Misc:
                    return Resources.Localization.Strings.Misc;
                //return Resources.Localization.Strings.General;
                default:
                    return Resources.Localization.Strings.SettingsGroupNotFound;
            }
        }

        public enum Group
        {
            Misc,
        }
    }
}
