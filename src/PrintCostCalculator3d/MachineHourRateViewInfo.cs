using System.Windows;
using System.Windows.Controls;

namespace PrintCostCalculator3d
{
    public partial class MachineHourRateViewInfo : ObservableObject
    {
        [ObservableProperty]
        public partial string Name { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string TranslatedName { get; set; } = string.Empty;

        [ObservableProperty]
        public partial Canvas? Icon { get; set; }

        [ObservableProperty]
        public partial MachineHourRateViewManager.Group Group { get; set; }

        [ObservableProperty]
        public partial string TranslatedGroup { get; set; } = string.Empty;

        [ObservableProperty]
        public partial bool IsVisible { get; set; }

        [ObservableProperty]
        public partial bool Selected { get; set; }

        [ObservableProperty]
        public partial HourlyMachineRate? MachineHourRate { get; set; }

        public MachineHourRateViewInfo()
        {

        }

        public MachineHourRateViewInfo(string name, Canvas icon, MachineHourRateViewManager.Group group)
        {
            Name = TranslatedName = name;
            Icon = icon;
            Group = group;
            TranslatedGroup = MachineHourRateViewManager.TranslateGroup(group);
        }

        public MachineHourRateViewInfo(string name, UIElement uiElement, MachineHourRateViewManager.Group group)
        {
            Name = TranslatedName = name;
            Canvas canvas = new Canvas();
            canvas.Children.Add(uiElement);
            Icon = canvas;
            Group = group;
            TranslatedGroup = MachineHourRateViewManager.TranslateGroup(group);
        }
    }
}
