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
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.ViewModels;
using PrintCostCalculator3d.Windows;
using AndreasReitberger;

namespace PrintCostCalculator3d.Views
{
    /// <summary>
    /// Interaktionslogik für OctoPrintControlPanelView.xaml
    /// </summary>
    public partial class OctoPrintControlPanelView : UserControl
    {
        #region ViewModel
        readonly OctoPrintControlPanelViewModel _viewModel; // = new RepetierServerProControlPanelViewModel(DialogCoordinator.Instance);
        static readonly ILog logger = LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);
        #endregion

        public OctoPrintControlPanelView(string Printer, OctoPrintServer Server)
        {
            InitializeComponent();
            DataContext = _viewModel = new OctoPrintControlPanelViewModel(DialogCoordinator.Instance, Printer, Server);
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
