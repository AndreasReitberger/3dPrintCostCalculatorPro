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
using System.Threading.Tasks;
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
        static readonly ILog logger = LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);
        public DashboardTabContentType TabContentType { get; set; }
        #endregion


        //public DashboardStlViewerView(string Name = "")
        public DashboardStlViewerView(DashboardTabContentType Name)
        {
            InitializeComponent();
            TabContentType = Name;
            DataContext = _viewModel = new DashboardStlViewerViewModel(DialogCoordinator.Instance, Name);

            WeakReferenceMessenger.Default.Register<DashboardStlViewerView, NotificationMessage>(this, static (r, m) => r.NotificationMessageReceived(m));
        }
        public DashboardStlViewerView(DashboardTabContentType Name, Stl stlFile)
        {
            InitializeComponent();
            TabContentType = Name;
            DataContext = _viewModel = new DashboardStlViewerViewModel(DialogCoordinator.Instance, Name, stlFile);

            WeakReferenceMessenger.Default.Register<DashboardStlViewerView, NotificationMessage>(this, static (r, m) => r.NotificationMessageReceived(m));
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
