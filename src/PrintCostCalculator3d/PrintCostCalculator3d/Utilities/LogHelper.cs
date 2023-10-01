using log4net;
using PrintCostCalculator3d.Models.Dispatch;

namespace PrintCostCalculator3d.Utilities
{
    public static class LogHelper
    {
        #region Methods

        public static void LogInfoThreadSave(ILog logger, string message) => DispatchManager.UpdateUIThreadSave(() => logger?.Info(message));
        
        public static void LogInfoFormatThreadSave(ILog logger, string message, params object[] args) => DispatchManager.UpdateUIThreadSave(() => logger?.InfoFormat(message, args));

        public static void LogWarningThreadSave(ILog logger, string message) => DispatchManager.UpdateUIThreadSave(() => logger?.Warn(message));

        public static void LogWarningFormatThreadSave(ILog logger, string message, params object[] args) => DispatchManager.UpdateUIThreadSave(() => logger?.WarnFormat(message, args));

        public static void LogErrorThreadSave(ILog logger, string message) => DispatchManager.UpdateUIThreadSave(() => logger?.Error(message));

        public static void LogErrorThreadSave(ILog logger, string message, Exception exception) => DispatchManager.UpdateUIThreadSave(() => logger?.Error(message, exception));

        public static void LogErrorFormatThreadSave(ILog logger, string message, params object[] args) => DispatchManager.UpdateUIThreadSave(() => logger?.ErrorFormat(message, args));

        #endregion
    }
}
