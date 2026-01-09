using System.Windows;
using System.Windows.Controls;

namespace PrintCostCalculator3d
{
    public partial class FileViewInfo : ObservableObject
    {
        [ObservableProperty]
        public partial string Name { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string TranslatedName { get; set; } = string.Empty;

        [ObservableProperty]
        public partial Canvas? Icon { get; set; }

        [ObservableProperty]
        public partial string Group { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string TranslatedGroup { get; set; } = string.Empty;

        [ObservableProperty]
        public partial bool IsVisible { get; set; }

        [ObservableProperty]
        public partial bool Selected { get; set; }

        [ObservableProperty]
        public partial File3d? File { get; set; }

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
            Canvas canvas = new Canvas();
            canvas.Children.Add(uiElement);
            Icon = canvas;
            Group = group;
            TranslatedGroup = group;
        }
    }
}
