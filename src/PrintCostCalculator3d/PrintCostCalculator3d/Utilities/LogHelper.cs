using log4net;
using PrintCostCalculator3d.Models.Dispatch;

namespace PrintCostCalculator3d.Utilities
{
    public static class LogHelper
    {
        #region Methods

        public static void LogInfoThreadSave(ILog logger, string message)
        {
            DispatchManager.UpdateUIThreadSave(() => logger?.Info(message));
        }

        public static void LogErrorThreadSave(ILog logger, string message)
        {
            DispatchManager.UpdateUIThreadSave(() => logger?.Error(message));
        }

        #endregion
    }
}
