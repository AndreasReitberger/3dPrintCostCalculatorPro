using System.Windows;
using System.Windows.Controls;

namespace PrintCostCalculator3d
{
    public partial class WorkstepViewInfo : ObservableObject
    {
        [ObservableProperty]
        string name = string.Empty;
        [ObservableProperty]
        string translatedName = string.Empty;
        [ObservableProperty]
        Canvas? icon;
        [ObservableProperty]
        WorkstepType group;
        [ObservableProperty]
        string translatedGroup = string.Empty;
        [ObservableProperty]
        bool isVisible;
        [ObservableProperty]
        bool selected;
        [ObservableProperty]
        Workstep? workstep;

        public WorkstepViewInfo()
        {

        }

        public WorkstepViewInfo(string name, Canvas icon, WorkstepType group)
        {
            Name = TranslatedName = name;
            Icon = icon;
            Group = group;
            TranslatedGroup = WorkstepViewManager.TranslateGroup(group);
        }

        public WorkstepViewInfo(string name, UIElement uiElement, WorkstepType group)
        {
            Name = TranslatedName = name;
            var canvas = new Canvas();
            canvas.Children.Add(uiElement);
            Icon = canvas;
            Group = group;
            TranslatedGroup = WorkstepViewManager.TranslateGroup(group);
        }
    }
}
