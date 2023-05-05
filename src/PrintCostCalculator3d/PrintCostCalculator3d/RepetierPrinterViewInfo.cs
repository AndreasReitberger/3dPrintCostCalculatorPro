using AndreasReitberger.API.Repetier.Models;
using AndreasReitberger.Models;
using System;
using System.Windows;
using System.Windows.Controls;

namespace PrintCostCalculator3d
{
    public class RepetierPrinterViewInfo
    {
        public String Name { get; set; }
        public string TranslatedName { get; set; }
        public Canvas Icon { get; set; }
        public RepetierPrinterViewManager.Group Group { get; set; }
        public string GroupName { get; set; }
        public string TranslatedGroup { get; set; }
        public bool IsVisible { get; set; }
        public bool Selected
        { get; set; }
        public RepetierPrinter Printer
        { get; set; }

        public RepetierPrinterViewInfo()
        {

        }

        public RepetierPrinterViewInfo(String name, Canvas icon, RepetierPrinterViewManager.Group group)
        {
            Name = TranslatedName = name;
            Icon = icon;
            Group = group;
            TranslatedGroup = RepetierPrinterViewManager.TranslateGroup(group);
        }
        public RepetierPrinterViewInfo(String name, Canvas icon, string group)
        {
            Name = TranslatedName = name;
            Icon = icon;
            GroupName = group;
        }

        public RepetierPrinterViewInfo(String name, UIElement uiElement, RepetierPrinterViewManager.Group group)
        {
            Name = TranslatedName = name;
            var canvas = new Canvas();
            canvas.Children.Add(uiElement);
            Icon = canvas;
            Group = group;
            TranslatedGroup = RepetierPrinterViewManager.TranslateGroup(group);
        }
        public RepetierPrinterViewInfo(String name, UIElement uiElement, string group)
        {
            Name = TranslatedName = name;
            var canvas = new Canvas();
            canvas.Children.Add(uiElement);
            Icon = canvas;
            GroupName = group;
        }
    }
}
