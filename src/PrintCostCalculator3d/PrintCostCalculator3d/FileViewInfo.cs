using System.Windows;
using System.Windows.Controls;

namespace PrintCostCalculator3d
{
    public class FileViewInfo
    {
        public string Name { get; set; }
        public string TranslatedName { get; set; }
        public Canvas Icon { get; set; }
        public string Group { get; set; }
        public string TranslatedGroup { get; set; }
        public bool IsVisible { get; set; }
        public bool Selected
        { get; set; }
        public File3d File
        { get; set; }

        public FileViewInfo()
        {

        }

        public FileViewInfo(String name, Canvas icon, string group)
        {
            Name = TranslatedName = name;
            Icon = icon;
            Group = group;
            TranslatedGroup = group;
            //TranslatedGroup = WorkstepViewManager.TranslateGroup(group);
        }

        public FileViewInfo(String name, UIElement uiElement, string group)
        {
            Name = TranslatedName = name;
            var canvas = new Canvas();
            canvas.Children.Add(uiElement);
            Icon = canvas;
            Group = group;
            TranslatedGroup = group;
            //TranslatedGroup = WorkstepViewManager.TranslateGroup(group);
        }
    }
}
