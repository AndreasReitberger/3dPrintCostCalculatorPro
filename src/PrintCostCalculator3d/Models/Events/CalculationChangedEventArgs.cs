namespace PrintCostCalculator3d.Models.Events
{
    public class CalculationChangedEventArgs : EventArgs
    {
        public Calculation3dEnhanced? NewCalculation { get; set; }
        public Calculation3dEnhanced? PreviousCalculation { get; set; }
    }
}
