using AndreasReitberger.API.Repetier.Models;
using System.Windows;
using System.Windows.Controls;

namespace PrintCostCalculator3d
{
    public partial class RepetierModelViewInfo : ObservableObject
    {
        [ObservableProperty]
        string name = string.Empty;
        [ObservableProperty]
        string translatedName = string.Empty;
        [ObservableProperty]
        Canvas? icon;
        [ObservableProperty]
        RepetierModelViewManager.Group group;
        [ObservableProperty]
        string groupName = string.Empty;
        [ObservableProperty]
        string translatedGroup = string.Empty;
        [ObservableProperty]
        bool isVisible;
        [ObservableProperty]
        bool selected;
        [ObservableProperty]
        RepetierModel? model;

        public RepetierModelViewInfo()
        {

        }

        public RepetierModelViewInfo(string name, Canvas icon, RepetierModelViewManager.Group group)
        {
            Name = TranslatedName = name;
            Icon = icon;
            Group = group;
            TranslatedGroup = RepetierModelViewManager.TranslateGroup(group);
        }
        public RepetierModelViewInfo(string name, Canvas icon, string group)
        {
            Name = TranslatedName = name;
            Icon = icon;
            GroupName = group;
        }

        public RepetierModelViewInfo(string name, UIElement uiElement, RepetierModelViewManager.Group group)
        {
            Name = TranslatedName = name;
            var canvas = new Canvas();
            canvas.Children.Add(uiElement);
            Icon = canvas;
            Group = group;
            TranslatedGroup = RepetierModelViewManager.TranslateGroup(group);
        }
        public RepetierModelViewInfo(string name, UIElement uiElement, string group)
        {
            Name = TranslatedName = name;
            var canvas = new Canvas();
            canvas.Children.Add(uiElement);
            Icon = canvas;
            GroupName = group;
        }
    }
}
