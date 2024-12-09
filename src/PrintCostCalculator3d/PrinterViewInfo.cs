using System.Windows;
using System.Windows.Controls;

namespace PrintCostCalculator3d
{
    public partial class PrinterViewInfo : ObservableObject
    {
        [ObservableProperty]
        string name = string.Empty;
        [ObservableProperty]
        string translatedName = string.Empty;
        [ObservableProperty]
        Canvas? icon;
        [ObservableProperty]
        Printer3dType group;
        [ObservableProperty]
        string translatedGroup = string.Empty;
        [ObservableProperty]
        bool isVisible;
        [ObservableProperty]
        bool selected;
        [ObservableProperty]
        Printer3d? printer;

        public PrinterViewInfo()
        {

        }

        public PrinterViewInfo(string name, Canvas icon, Printer3dType group)
        {
            Name = TranslatedName = name;
            Icon = icon;
            Group = group;
            TranslatedGroup = PrinterViewManager.TranslateGroup(group);
        }

        public PrinterViewInfo(string name, UIElement uiElement, Printer3dType group)
        {
            Name = TranslatedName = name;
            var canvas = new Canvas();
            canvas.Children.Add(uiElement);
            Icon = canvas;
            Group = group;
            TranslatedGroup = PrinterViewManager.TranslateGroup(group);
        }
    }
}
