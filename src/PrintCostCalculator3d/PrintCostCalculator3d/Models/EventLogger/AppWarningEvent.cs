using PrintCostCalculator3d.Enums;

namespace PrintCostCalculator3d.Models.EventLogger
{
    public class AppWarningEvent : AppEvent
    {
        #region Properties

        #endregion

        #region Constructor
        public AppWarningEvent()
        {
            Level = ErrorLevel.Warning;
        }
        #endregion
    }
}
