using System.Threading.Tasks;
using System.Windows;

namespace PrintCostCalculator3d.Models.Dispatch
{
    public static class DispatchManager
    {
        public static void UpdateUIThreadSave(Action action, bool forceUiThread = false)
        {
            var dispatcher = Application.Current?.Dispatcher;
            if (dispatcher != null && (forceUiThread || !dispatcher.CheckAccess()))
                dispatcher.Invoke(action);
            else
                action();
        }

        public static async Task UpdateUIThreadSaveAsync(Action action, bool forceUiThread = false)
        {
            var dispatcher = Application.Current?.Dispatcher;
            if (dispatcher != null && (forceUiThread || !dispatcher.CheckAccess()))
                await dispatcher.InvokeAsync(action);
            else
                action();
        }

        // Await both the dispatcher operation and the asynchronous callback.
        public static async Task UpdateUIThreadSaveAsync(Func<Task> action, bool forceUiThread = false)
        {
            var dispatcher = Application.Current?.Dispatcher;
            if (dispatcher != null && (forceUiThread || !dispatcher.CheckAccess()))
                await dispatcher.InvokeAsync(action).Task.Unwrap();
            else
                await action();
        }
    }
}
