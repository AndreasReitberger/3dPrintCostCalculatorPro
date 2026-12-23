using AndreasReitberger.Print3d.SQLite;
using PrintCostCalculator3d.Enums;

namespace PrintCostCalculator3d.Models.Messaging
{
    public class CalculationsChangedMessage
    {
        #region Properties
        public Calculation3dEnhanced? Calculation { get; set; }
        public MessagingAction Action { get; set; } = MessagingAction.Add;
        #endregion
    }
}
