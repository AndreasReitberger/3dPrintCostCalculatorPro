using System.Windows;
using System.Windows.Controls;

namespace PrintCostCalculator3d
{
    public partial class SlicerViewInfo : ObservableObject
    {
        [ObservableProperty]
        public partial string Name { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string TranslatedName { get; set; } = string.Empty;

        [ObservableProperty]
        public partial Canvas? Icon { get; set; }

        [ObservableProperty]
        public partial SlicerViewManager.Group Group { get; set; }

        [ObservableProperty]
        public partial string TranslatedGroup { get; set; } = string.Empty;

        [ObservableProperty]
        public partial bool IsVisible { get; set; }

        [ObservableProperty]
        public partial bool Selected { get; set; }

        [ObservableProperty]
        public partial Slicer3d? Slicer { get; set; }

        public SlicerViewInfo()
        {

        }

        public SlicerViewInfo(string name, Canvas icon, SlicerViewManager.Group group)
        {
            Name = TranslatedName = name;
            Icon = icon;
            Group = group;
            TranslatedGroup = SlicerViewManager.TranslateGroup(group);
        }

        public SlicerViewInfo(string name, UIElement uiElement, SlicerViewManager.Group group)
        {
            Name = TranslatedName = name;
            Canvas canvas = new Canvas();
            canvas.Children.Add(uiElement);
            Icon = canvas;
            Group = group;
            TranslatedGroup = SlicerViewManager.TranslateGroup(group);
        }
    }
}
