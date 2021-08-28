using GalaSoft.MvvmLight.Messaging;
using log4net;
using MahApps.Metro.Controls.Dialogs;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.ViewModels;
using PrintCostCalculator3d.Windows;

namespace PrintCostCalculator3d.Views
{
    /// <summary>
    /// Interaktionslogik für RepetierServerProControlPanelView.xaml
    /// </summary>
    public partial class RepetierServerProControlPanelView : UserControl
    {
        #region ViewModel
        readonly RepetierServerProControlPanelViewModel _viewModel; // = new RepetierServerProControlPanelViewModel(DialogCoordinator.Instance);
        static readonly ILog logger = LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);
        #endregion

        public RepetierServerProControlPanelView(string Printer = "")
        {
            InitializeComponent();
            DataContext = _viewModel = new RepetierServerProControlPanelViewModel(DialogCoordinator.Instance, Printer);
            // Register some events
            //Messenger.Default.Register<NotificationMessage>(this, NotificationMessageReceived);
        }

        #region Events
        void NotificationMessageReceived(NotificationMessage msg)
        {
            if (msg.Notification == "ShowWebCam")
            {
                try
                {
                    var type = msg.Sender.GetType();

                    IList items = (System.Collections.IList)msg.Sender;
                    var collection = items.Cast<string>();
                    ObservableCollection<string> uris = new ObservableCollection<string>(collection);

                    WebCamWindow viewer = new WebCamWindow(uris);
                    viewer.Owner = Application.Current.MainWindow;
                    viewer.Show();
                }
                catch (Exception exc)
                {
                    logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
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
            await _viewModel.OnViewVisible();
        }
        #endregion

    }
}
