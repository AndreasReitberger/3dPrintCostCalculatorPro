namespace PrintCostCalculator3d
{
    public static class CalculationViewManager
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
