using CommunityToolkit.Mvvm.Messaging;
using HelixToolkit.Wpf.SharpDX;
using HelixToolkit.SharpDX.Core;
using log4net;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Messaging;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.ViewModels.Dashboard;
using System;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using PrintCostCalculator3d.Models;

namespace PrintCostCalculator3d.Views.Dashboard
{
    /// <summary>
    /// Interaktionslogik für DashboardStlViewerView.xaml
    /// </summary>
    public partial class DashboardStlViewerView : UserControl
    {
        #region ViewModel
        readonly DashboardStlViewerViewModel _viewModel;
        static readonly ILog logger = LogManager.GetLogger(typeof(DashboardStlViewerView));
        bool _autoZoomScheduled;
        public DashboardTabContentType TabContentType { get; set; }
        #endregion


        //public DashboardStlViewerView(string Name = "")
        public DashboardStlViewerView(DashboardTabContentType Name)
        {
            InitializeComponent();
            TabContentType = Name;
            DataContext = _viewModel = new DashboardStlViewerViewModel(DialogCoordinator.Instance, Name);

            WeakReferenceMessenger.Default.Register<DashboardStlViewerView, NotificationMessage>(this, static (r, m) => r.NotificationMessageReceived(m));
            InitializeAutoZoom();
        }
        public DashboardStlViewerView(DashboardTabContentType Name, Stl stlFile)
        {
            InitializeComponent();
            TabContentType = Name;
            DataContext = _viewModel = new DashboardStlViewerViewModel(DialogCoordinator.Instance, Name, stlFile);

            WeakReferenceMessenger.Default.Register<DashboardStlViewerView, NotificationMessage>(this, static (r, m) => r.NotificationMessageReceived(m));
            InitializeAutoZoom();
        }

        void InitializeAutoZoom()
        {
            _viewModel.PropertyChanged += ViewModel_PropertyChanged;
            Loaded += View_Loaded;
            SizeChanged += View_SizeChanged;
        }

        void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(DashboardStlViewerViewModel.IsSceneLoaded))
            {
                return;
            }

            if (!_viewModel.IsSceneLoaded)
            {
                _autoZoomScheduled = false;
                return;
            }

            ZoomLoadedSceneToFit();
        }

        void View_Loaded(object sender, RoutedEventArgs e) => ZoomLoadedSceneToFit();

        void View_SizeChanged(object sender, SizeChangedEventArgs e) => ZoomLoadedSceneToFit();

        void ZoomLoadedSceneToFit()
        {
            if (_autoZoomScheduled || !_viewModel.IsSceneLoaded || !IsLoaded ||
                view3d.ActualWidth <= 0 || view3d.ActualHeight <= 0)
            {
                return;
            }

            _autoZoomScheduled = true;
            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, new Action(() =>
            {
                if (!_viewModel.IsSceneLoaded || !IsLoaded ||
                    view3d.ActualWidth <= 0 || view3d.ActualHeight <= 0)
                {
                    _autoZoomScheduled = false;
                    return;
                }

                try
                {
                    view3d.Camera.ZoomExtents(view3d, 1);
                }
                catch (Exception exc)
                {
                    _autoZoomScheduled = false;
                    LogHelper.LogErrorFormatThreadSave(logger, Strings.EventExceptionOccurredFormated, exc.Message, exc.TargetSite);
                }
            }));
        }

        #region Messages
        void NotificationMessageReceived(NotificationMessage msg)
        {
            if (msg.Notification == "ResetCameraStl")
            {
                try
                {
                    view3d.Camera.Reset();
                    view3d.Camera.ZoomExtents(view3d, 1);
                }
                catch (Exception exc)
                {
                    LogHelper.LogErrorFormatThreadSave(logger, Strings.EventExceptionOccurredFormated, exc.Message, exc.TargetSite);
                }

            }
            else if (msg.Notification == "ZoomToFitStl")
            {
                try
                {
                    view3d.Camera.ZoomExtents(view3d, 1);
                }
                catch (Exception exc)
                {
                    LogHelper.LogErrorFormatThreadSave(logger, Strings.EventExceptionOccurredFormated, exc.Message, exc.TargetSite);
                }

            }
        }
        #endregion

        #region Methods
        public void CloseTab()
        {
            _viewModel.PropertyChanged -= ViewModel_PropertyChanged;
            Loaded -= View_Loaded;
            SizeChanged -= View_SizeChanged;
            _viewModel.OnClose();
        }
        public void OnViewHide()
        {
            _viewModel.OnViewHide();
        }

        public async Task OnViewVisibleAsync()
        {
            await _viewModel.OnViewVisibleAsync();
        }
        #endregion
    }
}
