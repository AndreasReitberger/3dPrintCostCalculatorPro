using System.Windows;
using System.Windows.Controls;

namespace PrintCostCalculator3d
{
    public partial class SlicerViewInfo : ObservableObject
    {
        [ObservableProperty]
        string name = string.Empty;
        [ObservableProperty]
        string translatedName = string.Empty;
        [ObservableProperty]
        Canvas? icon;
        [ObservableProperty]
        SlicerViewManager.Group group;
        [ObservableProperty]
        string translatedGroup = string.Empty;
        [ObservableProperty]
        bool isVisible;
        [ObservableProperty]
        bool selected;
        [ObservableProperty]
        Slicer3d? slicer;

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
            var canvas = new Canvas();
            canvas.Children.Add(uiElement);
            Icon = canvas;
            Group = group;
            TranslatedGroup = SlicerViewManager.TranslateGroup(group);
        }
    }
}
