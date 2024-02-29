namespace PrintCostCalculator3d
{

    public static class RepetierPrinterViewManager
    {
        public static string TranslateGroup(Group group)
        {
            return group switch
            {
                Group.Misc => Resources.Localization.Strings.Misc,
                //return Resources.Localization.Strings.General;
                _ => Resources.Localization.Strings.SettingsGroupNotFound,
            };
        }

        public enum Group
        {
            Misc,
        }
    }
}
