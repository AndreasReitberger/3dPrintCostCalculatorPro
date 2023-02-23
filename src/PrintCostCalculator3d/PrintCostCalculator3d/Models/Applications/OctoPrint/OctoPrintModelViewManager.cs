using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PrintCostCalculator3d.Models.Applications
{
    public static class OctoPrintModelViewManager
    {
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
