using PrintCostCalculator3d.Resources.Localization;

namespace PrintCostCalculator3d
{
    public static class MaterialViewManager
    {
        public static string TranslateGroup(Material3dTypes group)
        {
            return group switch
            {
                Material3dTypes.Filament => Strings.Filament,
                Material3dTypes.Resin => Strings.Resin,
                Material3dTypes.Powder => Strings.Powder,
                Material3dTypes.Misc => Strings.Misc,
                _ => Strings.SettingsGroupNotFound,
            };
        }
    }
}
