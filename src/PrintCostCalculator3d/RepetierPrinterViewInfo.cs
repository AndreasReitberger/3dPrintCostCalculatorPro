using AndreasReitberger.API.Repetier.Models;
using System.Windows;
using System.Windows.Controls;

namespace PrintCostCalculator3d
{
    public partial class RepetierPrinterViewInfo : ObservableObject
    {
        [ObservableProperty]
        string name = string.Empty;
        [ObservableProperty]
        string translatedName = string.Empty;
        [ObservableProperty]
        Canvas? icon;
        [ObservableProperty]
        RepetierPrinterViewManager.Group group;
        [ObservableProperty]
        string groupName = string.Empty;
        [ObservableProperty]
        string translatedGroup = string.Empty;
        [ObservableProperty]
        bool isVisible;
        [ObservableProperty]
        bool selected;
        [ObservableProperty]
        RepetierPrinter? printer;

        public RepetierPrinterViewInfo()
        {

        }

        public RepetierPrinterViewInfo(string name, Canvas icon, RepetierPrinterViewManager.Group group)
        {
            Name = TranslatedName = name;
            Icon = icon;
            Group = group;
            TranslatedGroup = RepetierPrinterViewManager.TranslateGroup(group);
        }
        public RepetierPrinterViewInfo(string name, Canvas icon, string group)
        {
            Name = TranslatedName = name;
            Icon = icon;
            GroupName = group;
        }

        public RepetierPrinterViewInfo(string name, UIElement uiElement, RepetierPrinterViewManager.Group group)
        {
            Name = TranslatedName = name;
            var canvas = new Canvas();
            canvas.Children.Add(uiElement);
            Icon = canvas;
            Group = group;
            TranslatedGroup = RepetierPrinterViewManager.TranslateGroup(group);
        }
        public RepetierPrinterViewInfo(string name, UIElement uiElement, string group)
        {
            Name = TranslatedName = name;
            var canvas = new Canvas();
            canvas.Children.Add(uiElement);
            Icon = canvas;
            GroupName = group;
        }
    }
}
