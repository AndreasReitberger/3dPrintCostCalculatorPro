using System.Windows;
using System.Windows.Controls;

namespace PrintCostCalculator3d
{
    public partial class CalculationViewInfo : ObservableObject
    {
        [ObservableProperty]
        public partial string Name { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string TranslatedName { get; set; } = string.Empty;

        [ObservableProperty]
        public partial Canvas? Icon { get; set; }

        [ObservableProperty]
        public partial CalculationViewManager.Group Group { get; set; }

        [ObservableProperty]
        public partial string TranslatedGroup { get; set; } = string.Empty;

        [ObservableProperty]
        public partial bool IsVisible { get; set; }

        [ObservableProperty]
        public partial bool Selected { get; set; }

        [ObservableProperty]
        public partial Calculation3dEnhanced? Calculation { get; set; }

        public CalculationViewInfo()
        {

        }

        public CalculationViewInfo(string name, Canvas icon, CalculationViewManager.Group group)
        {
            Name = TranslatedName = name;
            Icon = icon;
            Group = group;
            TranslatedGroup = CalculationViewManager.TranslateGroup(group);
        }

        public CalculationViewInfo(string name, UIElement uiElement, CalculationViewManager.Group group)
        {
            Name = TranslatedName = name;
            Canvas canvas = new();
            canvas.Children.Add(uiElement);
            Icon = canvas;
            Group = group;
            TranslatedGroup = CalculationViewManager.TranslateGroup(group);
        }
    }
}
