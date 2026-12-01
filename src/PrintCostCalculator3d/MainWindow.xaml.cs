#if MEF
using AndreasReitberger.Interfaces;
using System.ComponentModel.Composition;
#endif

using log4net;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Models;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.ViewModels;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using EventManager = PrintCostCalculator3d.Models.EventLogger.EventManager;

namespace PrintCostCalculator3d
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
#if MEF
    [Export(typeof(IMainAppView))]
    public partial class MainWindow : IMainAppView
#else
    public partial class MainWindow : INotifyPropertyChanged
#endif
    {
        #region PropertyChangedEventHandler
        public event PropertyChangedEventHandler? PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
        #endregion

        #region Variables
        //Needed to log events
        readonly Logger Logger = Logger.Instance;
        static readonly ILog logger = LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);
        //static readonly NVOptimusEnabler nvEnabler = new();
        //FirebaseHandler FirebaseHandler;
#if !OpenSource
        SharedLicenseManager LicenseManager;
#endif
        readonly MainAppViewModel _viewModel;
        #endregion

        #region Constructor, window load and close events
        public MainWindow()
        {
            try
            {
                InitializeComponent();
#if MEF
                // Initialition is done in the module controller
#else
                _viewModel = new(DialogCoordinator.Instance);
                _viewModel.InitMainView(this, DialogCoordinator.Instance);

                DataContext = _viewModel;
#endif
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        // Hide window after it shows up... not nice, but otherwise the hotkeys do not work
        protected override async void OnContentRendered(EventArgs e)
        {
            base.OnContentRendered(e);
#if MEF
            // Set the ViewModel from the DataContext   
            if (DataContext is MainAppViewModel mvm)
                _viewModel = mvm;
#endif
            await _viewModel?.RenderMainWindowContentAsync();
        }

        void BringWindowToFront()
        {
            if (WindowState == WindowState.Minimized)
            {
                WindowState = WindowState.Normal;
            }
            Activate();
        }
        #endregion

        #region Events
        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            Application.Current.Shutdown();
        }
        async void MetroWindowMain_Closing(object? sender, CancelEventArgs e)
        {
            // Can happen if multiple instances are disallowed
            if (_viewModel is not null)
                await _viewModel?.OnWindowCloseAsync(e);
        }

        void MetroWindowMain_StateChanged(object? sender, EventArgs e)
        {
            if (WindowState != WindowState.Minimized)
                return;
            /*
            if (SettingsManager.Current.Window_MinimizeToTrayInsteadOfTaskbar)
                HideWindowToTray();
                */
        }

        #endregion

        #region Bugfixes
        void ScrollViewer_ManipulationBoundaryFeedback(object? sender, ManipulationBoundaryFeedbackEventArgs e)
        {
            e.Handled = true;
        }
        #endregion

        #region Window helper
        // Move the window when the user hold the title...
        void HeaderBorder_MouseDown(object? sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
                DragMove();
        }
        #endregion
    }
}
