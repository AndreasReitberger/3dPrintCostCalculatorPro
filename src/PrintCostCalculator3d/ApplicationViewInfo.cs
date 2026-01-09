namespace PrintCostCalculator3d
{
    public partial class ApplicationViewInfo : ObservableObject
    {
        [ObservableProperty]
        public partial ApplicationName? Name { get; set; }

        [ObservableProperty]
        public partial bool IsVisible { get; set; }

        public ApplicationViewInfo() { }

        public ApplicationViewInfo(ApplicationName name)
        {
            Name = name;
            IsVisible = true;
        }
    }
}
