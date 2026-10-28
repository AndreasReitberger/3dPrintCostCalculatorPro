using AndreasReitberger.API.Print3dServer.Core.Interfaces;
using AndreasReitberger.API.Repetier.Models;
using System.Windows;
using System.Windows.Controls;

namespace PrintCostCalculator3d
{
    public partial class RepetierModelViewInfo : ObservableObject
    {
        [ObservableProperty]
        public partial string Name { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string TranslatedName { get; set; } = string.Empty;

        [ObservableProperty]
        public partial Canvas? Icon { get; set; }

        [ObservableProperty]
        public partial RepetierModelViewManager.Group Group { get; set; }

        [ObservableProperty]
        public partial string GroupName { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string TranslatedGroup { get; set; } = string.Empty;

        [ObservableProperty]
        public partial bool IsVisible { get; set; }

        [ObservableProperty]
        public partial bool Selected { get; set; }

        [ObservableProperty]
        public partial IGcode? Model { get; set; }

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
            Canvas canvas = new();
            canvas.Children.Add(uiElement);
            Icon = canvas;
            Group = group;
            TranslatedGroup = RepetierModelViewManager.TranslateGroup(group);
        }
        public RepetierModelViewInfo(string name, UIElement uiElement, string group)
        {
            Name = TranslatedName = name;
            Canvas canvas = new();
            canvas.Children.Add(uiElement);
            Icon = canvas;
            GroupName = group;
        }
    }
}
