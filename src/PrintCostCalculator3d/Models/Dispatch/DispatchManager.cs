using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace PrintCostCalculator3d.Models.Dispatch
{
    public static class DispatchManager
    {
        #region Properties
        public static void UpdateUIThreadSave(Action action, bool forceUiThread = false)
        {
            if (Application.Current?.Dispatcher is not null && Application.Current.Dispatcher.Thread != Thread.CurrentThread || forceUiThread)
            {
                Application.Current.Dispatcher.Invoke(() =>
                {
                    action?.Invoke();
                });
            }
            else
            {
                action?.Invoke();
            }
        }
        public static async Task UpdateUIThreadSaveAsync(Action action, bool forceUiThread = false)
        {
            if (Application.Current?.Dispatcher is not null && Application.Current.Dispatcher.Thread != Thread.CurrentThread || forceUiThread)
            {
                await Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    action?.Invoke();
                });
            }
            else
            {
                action?.Invoke();
            }
        }
        public static async Task UpdateINewTaskAsync(Action action)
        {
            await Task.Run(() =>
            {
                action?.Invoke();
            });
        }
        #endregion
    }
}
