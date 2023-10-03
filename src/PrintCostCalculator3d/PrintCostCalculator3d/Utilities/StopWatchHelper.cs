using log4net;
using PrintCostCalculator3d.Models.Dispatch;
using System.Diagnostics;

namespace PrintCostCalculator3d.Utilities
{
    public static class StopWatchHelper
    {
        #region Methods
        public static void Start(ref Stopwatch stopwatch, string methodName, ILog logger)
        {
            stopwatch?.Start();
            string msg = $"Performance: Start => {methodName}: {DateTime.Now})";
            DispatchManager.UpdateUIThreadSave(() =>
            {
                logger?.Info(msg);
                Debug.WriteLine(msg);
            });
        }

        public static void Stop(ref Stopwatch stopwatch, string methodName, ILog logger)
        {
            stopwatch?.Start();
            string msg = $"Performance: Done => {methodName}: {DateTime.Now} (Duration: {stopwatch?.Elapsed})";
            DispatchManager.UpdateUIThreadSave(() =>
            {
                logger?.Info(msg);
                Debug.WriteLine(msg);
            });
        }
        #endregion
    }
}
