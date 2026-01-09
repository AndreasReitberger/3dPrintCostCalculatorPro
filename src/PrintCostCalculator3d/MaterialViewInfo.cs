using System.Windows;
using System.Windows.Controls;

namespace PrintCostCalculator3d
{
    public partial class MaterialViewInfo : ObservableObject
    {
        [ObservableProperty]
        public partial string Name { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string TranslatedName { get; set; } = string.Empty;

        [ObservableProperty]
        public partial Canvas? Icon { get; set; }

        [ObservableProperty]
        public partial Material3dTypes Group { get; set; }

        [ObservableProperty]
        public partial string TranslatedGroup { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string ComponentName { get; set; } = string.Empty;

        [ObservableProperty]
        public partial bool Selected { get; set; }

        [ObservableProperty]
        public partial Material3d? Material { get; set; }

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
            Canvas canvas = new Canvas();
            canvas.Children.Add(uiElement);
            Icon = canvas;
            Group = group;
            TranslatedGroup = MaterialViewManager.TranslateGroup(group);
        }
    }
}
