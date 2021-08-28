using System.Collections.Generic;

namespace PrintCostCalculator3d
{
    public static class RepetierModelViewManager
    {
        // List of all applications
        public static List<RepetierModelViewInfo> List => new List<RepetierModelViewInfo>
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
