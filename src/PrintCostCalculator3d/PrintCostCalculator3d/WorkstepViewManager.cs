namespace PrintCostCalculator3d
{
    public static class WorkstepViewManager
    {
        public static string TranslateGroup(WorkstepType group)
        {
            return group switch
            {
                WorkstepType.Pre => Resources.Localization.Strings.Pre,
                //return Resources.Localization.Strings.General;
                WorkstepType.Post => Resources.Localization.Strings.Post,
                WorkstepType.Misc => Resources.Localization.Strings.Misc,
                _ => Resources.Localization.Strings.SettingsGroupNotFound,
            };
        }
    }
}
