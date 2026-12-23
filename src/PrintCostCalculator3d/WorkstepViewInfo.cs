using System.Windows;
using System.Windows.Controls;

namespace PrintCostCalculator3d
{
    public partial class WorkstepViewInfo : ObservableObject
    {
        [ObservableProperty]
        public partial string Name { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string TranslatedName { get; set; } = string.Empty;

        [ObservableProperty]
        public partial Canvas? Icon { get; set; }

        [ObservableProperty]
        public partial WorkstepType Group { get; set; }

        [ObservableProperty]
        public partial string TranslatedGroup { get; set; } = string.Empty;

        [ObservableProperty]
        public partial bool IsVisible { get; set; }

        [ObservableProperty]
        public partial bool Selected { get; set; }

        [ObservableProperty]
        public partial Workstep? Workstep { get; set; }

        [ObservableProperty]
        public partial double Duration { get; set; }

        public WorkstepUsage CreateUsage()
        {
            var step = Workstep ?? throw new InvalidOperationException();
            bool hourly = step.CalculationType == CalculationType.PerHour;
            var parameter = new WorkstepUsageParameter
            {
                ParameterType = hourly ? WorkstepUsageParameterType.Duration : WorkstepUsageParameterType.Quantity,
                Value = hourly ? Duration : 1
            };
            return new WorkstepUsage
            {
                WorkstepId = step.Id, Workstep = step,
                UsageParameterId = parameter.Id, UsageParameter = parameter
            };
        }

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
            Canvas canvas = new();
            canvas.Children.Add(uiElement);
            Icon = canvas;
            Group = group;
            TranslatedGroup = WorkstepViewManager.TranslateGroup(group);
        }
    }
}
