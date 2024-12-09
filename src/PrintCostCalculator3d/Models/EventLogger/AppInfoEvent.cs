using PrintCostCalculator3d.Enums;

namespace PrintCostCalculator3d.Models.EventLogger
{
    public class AppInfoEvent : AppEvent
    {
        #region Properties

        #endregion

        #region Constructor
        public AppInfoEvent()
        {
            Level = ErrorLevel.Info;
        }
        #endregion
    }
}
