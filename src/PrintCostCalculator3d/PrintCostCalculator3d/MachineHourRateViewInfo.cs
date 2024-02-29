using System.Windows;
using System.Windows.Controls;

namespace PrintCostCalculator3d
{
    public partial class MachineHourRateViewInfo : ObservableObject
    {
        [ObservableProperty]
        string name = string.Empty;

        [ObservableProperty]
        string translatedName = string.Empty;

        [ObservableProperty]
        Canvas? icon;

        [ObservableProperty]
        MachineHourRateViewManager.Group group;

        [ObservableProperty]
        string translatedGroup = string.Empty;

        [ObservableProperty]
        bool isVisible;

        [ObservableProperty]
        bool selected;

        [ObservableProperty]
        HourlyMachineRate? machineHourRate;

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
            var canvas = new Canvas();
            canvas.Children.Add(uiElement);
            Icon = canvas;
            Group = group;
            TranslatedGroup = MachineHourRateViewManager.TranslateGroup(group);
        }
    }
}
