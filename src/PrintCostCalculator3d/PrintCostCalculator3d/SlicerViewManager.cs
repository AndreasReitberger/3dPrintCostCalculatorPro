using PrintCostCalculator3d.Models;
using PrintCostCalculator3d.Resources.Localization;

namespace PrintCostCalculator3d
{
    public static class SlicerViewManager
    {
        public static string TranslateGroup(Group group)
        {
            return group switch
            {
                Group.GUI => Strings.GUI,
                Group.CLI => Strings.CLI,
                _ => Strings.SettingsGroupNotFound,
            };
        }

        public enum Group
        {
            [LocalizedDescription("GUI", typeof(Strings))]
            GUI,
            [LocalizedDescription("CLI", typeof(Strings))]
            CLI,
        }
    }
}
