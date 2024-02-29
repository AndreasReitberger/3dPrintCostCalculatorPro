using System.Windows;
using System.Windows.Controls;

namespace PrintCostCalculator3d
{
    public partial class MaterialViewInfo : ObservableObject
    {
        [ObservableProperty]
        string name = string.Empty;

        [ObservableProperty]
        string translatedName = string.Empty;

        [ObservableProperty]
        Canvas? icon;

        [ObservableProperty]
        Material3dTypes group;

        [ObservableProperty]
        string translatedGroup = string.Empty;

        [ObservableProperty]
        string componentName = string.Empty;

        [ObservableProperty]
        bool selected;

        [ObservableProperty]
        Material3d? material;

        public MaterialViewInfo()
        {

        }

        public MaterialViewInfo(string name, Canvas icon, Material3dTypes group)
        {
            Name = TranslatedName = name;
            Icon = icon;
            Group = group;
            TranslatedGroup = MaterialViewManager.TranslateGroup(group);
        }

        public MaterialViewInfo(string name, UIElement uiElement, Material3dTypes group)
        {
            Name = TranslatedName = name;
            var canvas = new Canvas();
            canvas.Children.Add(uiElement);
            Icon = canvas;
            Group = group;
            TranslatedGroup = MaterialViewManager.TranslateGroup(group);
        }
    }
}
