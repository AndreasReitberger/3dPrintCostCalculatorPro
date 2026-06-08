using AndreasReitberger.API.Print3dServer.Core.Interfaces;
using AndreasReitberger.API.Repetier.Models;
using System.Windows;
using System.Windows.Controls;

namespace PrintCostCalculator3d
{
    public partial class RepetierPrinterViewInfo : ObservableObject
    {
        [ObservableProperty]
        public partial string Name { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string TranslatedName { get; set; } = string.Empty;

        [ObservableProperty]
        public partial Canvas? Icon { get; set; }

        [ObservableProperty]
        public partial RepetierPrinterViewManager.Group Group { get; set; }

        [ObservableProperty]
        public partial string GroupName { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string TranslatedGroup { get; set; } = string.Empty;

        [ObservableProperty]
        public partial bool IsVisible { get; set; }

        [ObservableProperty]
        public partial bool Selected { get; set; }

        [ObservableProperty]
        public partial IPrinter3d? Printer { get; set; }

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
            Canvas canvas = new();
            canvas.Children.Add(uiElement);
            Icon = canvas;
            Group = group;
            TranslatedGroup = RepetierPrinterViewManager.TranslateGroup(group);
        }
        public RepetierPrinterViewInfo(string name, UIElement uiElement, string group)
        {
            Name = TranslatedName = name;
            Canvas canvas = new();
            canvas.Children.Add(uiElement);
            Icon = canvas;
            GroupName = group;
        }
    }
}
