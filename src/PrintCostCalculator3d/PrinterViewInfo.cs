using System.Windows;
using System.Windows.Controls;

namespace PrintCostCalculator3d
{
    public partial class PrinterViewInfo : ObservableObject
    {
        [ObservableProperty]
        public partial string Name { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string TranslatedName { get; set; } = string.Empty;

        [ObservableProperty]
        public partial Canvas? Icon { get; set; }

        [ObservableProperty]
        public partial Printer3dType Group { get; set; }

        [ObservableProperty]
        public partial string TranslatedGroup { get; set; } = string.Empty;

        [ObservableProperty]
        public partial bool IsVisible { get; set; }

        [ObservableProperty]
        public partial bool Selected { get; set; }

        [ObservableProperty]
        public partial Printer3d? Printer { get; set; }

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
            Canvas canvas = new Canvas();
            canvas.Children.Add(uiElement);
            Icon = canvas;
            Group = group;
            TranslatedGroup = PrinterViewManager.TranslateGroup(group);
        }
    }
}
