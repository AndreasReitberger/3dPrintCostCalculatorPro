namespace PrintCostCalculator3d
{
    public partial class ApplicationViewInfo : ObservableObject
    {
        [ObservableProperty]
        ApplicationName? name;

        [ObservableProperty]
        bool isVisible;

        public ApplicationViewInfo() { }

        public ApplicationViewInfo(ApplicationName name)
        {
            Name = name;
            IsVisible = true;
        }
    }
}
