using System.Windows;
using System.Windows.Controls;

namespace PrintCostCalculator3d
{
    public partial class FileViewInfo : ObservableObject
    {
        [ObservableProperty]
        string name = string.Empty;

        [ObservableProperty]
        string translatedName = string.Empty;

        [ObservableProperty]
        Canvas? icon;

        [ObservableProperty]
        string group = string.Empty;

        [ObservableProperty]
        string translatedGroup = string.Empty;

        [ObservableProperty]
        bool isVisible;

        [ObservableProperty]
        bool selected;

        [ObservableProperty]
        File3d? file;

        public FileViewInfo()
        {

        }

        public FileViewInfo(string name, Canvas icon, string group)
        {
            Name = TranslatedName = name;
            Icon = icon;
            Group = group;
            TranslatedGroup = group;
        }

        public FileViewInfo(string name, UIElement uiElement, string group)
        {
            Name = TranslatedName = name;
            var canvas = new Canvas();
            canvas.Children.Add(uiElement);
            Icon = canvas;
            Group = group;
            TranslatedGroup = group;
        }
    }
}
