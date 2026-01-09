using System.Windows;
using System.Windows.Controls;

namespace PrintCostCalculator3d
{
    public partial class SettingsViewInfo : ObservableObject
    {
        [ObservableProperty]
        public partial SettingsViewName Name { get; set; }

        [ObservableProperty]
        public partial string TranslatedName { get; set; } = string.Empty;

        [ObservableProperty]
        public partial Canvas? Icon { get; set; }

        [ObservableProperty]
        public partial SettingsViewManager.Group Group { get; set; }

        [ObservableProperty]
        public partial string TranslatedGroup { get; set; } = string.Empty;

        public SettingsViewInfo()
        {
        }

        public SettingsViewInfo(SettingsViewName name, Canvas icon, SettingsViewManager.Group group)
        {
            Name = name;
            TranslatedName = SettingsViewManager.TranslateName(name);
            Icon = icon;
            Group = group;
            TranslatedGroup = SettingsViewManager.TranslateGroup(group);
        }

        public SettingsViewInfo(SettingsViewName name, UIElement uiElement, SettingsViewManager.Group group)
        {
            Name = name;
            TranslatedName = SettingsViewManager.TranslateName(name);
            Canvas canvas = new Canvas();
            canvas.Children.Add(uiElement);
            Icon = canvas;
            Group = group;
            TranslatedGroup = SettingsViewManager.TranslateGroup(group);
        }
    }
}
