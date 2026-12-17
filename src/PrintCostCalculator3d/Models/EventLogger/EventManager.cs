using CommunityToolkit.Mvvm.ComponentModel;
using PrintCostCalculator3d.Enums;
using System.Collections.ObjectModel;
using System.Linq;

namespace PrintCostCalculator3d.Models.EventLogger
{
    public partial class EventManager : ObservableObject
    {
        #region Instance
        static EventManager? _instance = null;
        static readonly object Lock = new();
        /// <summary>
        /// A static instance of the <c>EventManager</c>
        /// </summary>
        public static EventManager Instance
        {
            get
            {
                lock (Lock)
                {
                    _instance ??= new EventManager();
                }
                return _instance;
            }
            set
            {
                if (_instance == value) return;
                lock (Lock)
                {
                    _instance = value;
                }
            }

        }
        #endregion

        #region Properties

        [ObservableProperty]
        public partial bool HasCriticalError { get; set; } = false;

        [ObservableProperty]
        public partial ObservableCollection<AppEvent> Events { get; set; } = [];

        partial void OnEventsChanged(ObservableCollection<AppEvent> value)
        {
            if (value?.Count > 0)
            {
                HasCriticalError = value?.Where(error => error.Level == ErrorLevel.Critical).ToList().Count > 0;
            }
        }

        #endregion

        #region Ctor
        /// <summary>
        /// Default ctor, if now <c>Dispatcher</c> is provided, try to use the <c>Application.Current.Dispatcher</c>
        /// </summary>
        public EventManager()
        {

        }
        #endregion

        #region Methods
        /// <summary>
        /// Logs an <c>Exception</c>.
        /// </summary>
        /// <param name="exception"><c>Exception</c></param>
        public void LogError(Exception exception)
        {
            try
            {
                if (exception == null) return;
                // Log error
                DispatchManager.UpdateUIThreadSave(() =>
                {
                    Events.Add(new AppErrorEvent()
                    {
                        Message = exception.Message,
                        Exception = DebugLogger.GetLastInnerException(exception),
                        Level = ErrorLevel.Critical,
                        Type = (int)ErrorType.UnhandledException,
                    });
                });
            }
            catch (Exception)
            { }
        }

        /// <summary>
        /// Logs an <c>AppErrorEvent</c>.
        /// </summary>
        /// <param name="error"><c>AppErrorEvent</c></param>
        public void LogError(AppErrorEvent error)
        {
            // Log error
            DispatchManager.UpdateUIThreadSave(() =>
            {
                Events.Add(error);
            });
        }

        /// <summary>
        /// Logs an <c>AppInfoEvent</c>.
        /// </summary>
        /// <param name="info"><c>AppInfoEvent</c></param>
        public void LogInfo(AppInfoEvent info)
        {
            try
            {
                DispatchManager.UpdateUIThreadSave(() =>
                {
                    Events.Add(info);
#if DEBUG
                    Console.WriteLine($"Info logged: {info.Message}");
#endif
                });
            }
            catch (Exception)
            { }
        }

        /// <summary>
        /// Logs an <c>AppWarningEvent</c>.
        /// </summary>
        /// <param name="warning"><c>AppWarningEvent</c></param>
        public void LogWarning(AppWarningEvent warning)
        {
            try
            {
                DispatchManager.UpdateUIThreadSave(() =>
                {
                    Events.Add(warning);
#if DEBUG
                    Console.WriteLine($"Warning logged: {warning.Message}");
#endif
                });
            }
            catch (Exception)
            { }
        }

        /// <summary>
        /// Logs an <c>AppEvent</c>.
        /// </summary>
        /// <param name="appEvent"><c>AppEvent</c></param>
        public void LogEvent(AppEvent appEvent)
        {
            try
            {
                DispatchManager.UpdateUIThreadSave(() =>
                {
                    Events.Add(appEvent);
#if DEBUG
                    Console.WriteLine($"AppEvent logged: {appEvent.Message}");
#endif
                });
            }
            catch (Exception)
            { }
        }

        /// <summary>
        /// Clears the logs
        /// </summary>
        /// <param name="dispatcher"><c>IDispatcher</c>, to run log action thread safe/param>
        public void Clear()
        {
            DispatchManager.UpdateUIThreadSave(() => Events?.Clear());
        }
        #endregion
    }
}
