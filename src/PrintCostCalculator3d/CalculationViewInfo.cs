using System.Windows;
using System.Windows.Controls;

namespace PrintCostCalculator3d
{
    public partial class CalculationViewInfo : ObservableObject
    {
        [ObservableProperty]
        string name = string.Empty;

        [ObservableProperty]
        string translatedName = string.Empty;

        [ObservableProperty]
        Canvas? icon;

        [ObservableProperty]
        CalculationViewManager.Group group;

        [ObservableProperty]
        string translatedGroup = string.Empty;

        [ObservableProperty]
        bool isVisible;

        [ObservableProperty]
        bool selected;

        [ObservableProperty]
        Calculation3d? calculation;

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
            var canvas = new Canvas();
            canvas.Children.Add(uiElement);
            Icon = canvas;
            Group = group;
            TranslatedGroup = CalculationViewManager.TranslateGroup(group);
        }
    }
}
