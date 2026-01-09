using CommunityToolkit.Mvvm.ComponentModel;
#if AppCenter
using Microsoft.AppCenter.Analytics;
using Microsoft.AppCenter.Crashes;
#endif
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
        public partial bool AllowCrashAnalyticsData { get; set; } = true;

        [ObservableProperty]
        public partial bool AllowAnalyticsData { get; set; } = true;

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
        /// Logs an <c>Exception</c> and reports it further to <c>AppCenter</c>,
        /// if configured.
        /// </summary>
        /// <param name="exception"><c>Exception</c></param>
        /// <param name="forceReport"><c>true</c>, to force report to <c>ApPCenter</c></param>
        /// <param name="dispatcher"><c>IDispatcher</c>, to run log action thread safe/param>
#if DEBUG
        public void LogError(Exception exception, bool forceReport = true)
#else
        public void LogError(Exception exception, bool forceReport = false)
#endif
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
                    if (AllowCrashAnalyticsData || forceReport)
                    {
#if AppCenter
                        Crashes.TrackError(exception);
#endif
                    }

                });
            }
            catch (Exception)
            { }
        }

        /// <summary>
        /// Logs an <c>AppErrorEvent</c> and reports it further to <c>AppCenter</c>,
        /// if configured.
        /// </summary>
        /// <param name="error"><c>AppErrorEvent</c></param>
        /// <param name="forceReport"><c>true</c>, to force report to <c>ApPCenter</c></param>
        /// <param name="dispatcher"><c>IDispatcher</c>, to run log action thread safe/param>
#if DEBUG
        public void LogError(AppErrorEvent error, bool forceReport = true)
#else
        public void LogError(AppErrorEvent error, bool forceReport = false)
#endif
        {
            // Log error
            DispatchManager.UpdateUIThreadSave(() =>
            {
                Events.Add(error);
#if DEBUG && AppCenter
                Crashes.TrackError(error?.Exception);
#endif
                if (AllowCrashAnalyticsData || forceReport)
                {
#if AppCenter
                    Crashes.TrackError(error?.Exception);
#endif
                }
            });
        }

        /// <summary>
        /// Logs an <c>AppInfoEvent</c> and reports it further to <c>AppCenter</c>,
        /// if configured.
        /// </summary>
        /// <param name="info"><c>AppInfoEvent</c></param>
        /// <param name="forceReport"><c>true</c>, to force report to <c>ApPCenter</c></param>
        /// <param name="dispatcher"><c>IDispatcher</c>, to run log action thread safe/param>
#if DEBUG
        public void LogInfo(AppInfoEvent info, bool forceReport = true)
#else
        public void LogInfo(AppInfoEvent info, bool forceReport = false)
#endif
        {
            try
            {
                DispatchManager.UpdateUIThreadSave(() =>
                {
                    Events.Add(info);
#if DEBUG
                    Console.WriteLine($"Info logged: {info.Message}");
#endif
                    if (AllowAnalyticsData || forceReport)
                    {
#if AppCenter
                        Analytics.TrackEvent($"Info:{info.Message}");
#endif
                    }
                });
            }
            catch (Exception)
            { }
        }

        /// <summary>
        /// Logs an <c>AppWarningEvent</c> and reports it further to <c>AppCenter</c>,
        /// if configured.
        /// </summary>
        /// <param name="warning"><c>AppWarningEvent</c></param>
        /// <param name="forceReport"><c>true</c>, to force report to <c>ApPCenter</c></param>
        /// <param name="dispatcher"><c>IDispatcher</c>, to run log action thread safe/param>
        public void LogWarning(AppWarningEvent warning, bool forceReport = false)
        {
            try
            {
                DispatchManager.UpdateUIThreadSave(() =>
                {
                    Events.Add(warning);
#if DEBUG
                    Console.WriteLine($"Warning logged: {warning.Message}");
#else
                    if (AllowAnalyticsData || forceReport)
                    {
#if AppCenter
                        Analytics.TrackEvent($"Warning:{warning.Message}");
#endif
                    }
#endif
                });
            }
            catch (Exception)
            { }
        }

        /// <summary>
        /// Logs an <c>AppEvent</c> and reports it further to <c>AppCenter</c>,
        /// if configured.
        /// </summary>
        /// <param name="appEvent"><c>AppEvent</c></param>
        /// <param name="forceReport"><c>true</c>, to force report to <c>ApPCenter</c></param>
        /// <param name="dispatcher"><c>IDispatcher</c>, to run log action thread safe/param>
#if DEBUG
        public void LogEvent(AppEvent appEvent, bool forceReport = true)
#else
        public void LogEvent(AppEvent appEvent, bool forceReport = false)
#endif
        {
            try
            {
                DispatchManager.UpdateUIThreadSave(() =>
                {
                    Events.Add(appEvent);
#if DEBUG
                    Console.WriteLine($"AppEvent logged: {appEvent.Message}");
#endif
                    if (AllowAnalyticsData || forceReport)
                    {
#if AppCenter
                        Analytics.TrackEvent($"Event:{appEvent.Message}");
#endif
                    }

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
