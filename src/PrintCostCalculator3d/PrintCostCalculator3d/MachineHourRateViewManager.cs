namespace PrintCostCalculator3d
{
    public static class MachineHourRateViewManager
    {
        public static string TranslateGroup(Group group)
        {
            return group switch
            {
                Group.MISC => Resources.Localization.Strings.Misc,
                _ => Resources.Localization.Strings.SettingsGroupNotFound,
            };
        }

        public enum Group
        {
            MISC,
        }
    }
}
