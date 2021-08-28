using PrintCostCalculator3d.ViewModels;
using MahApps.Metro.Controls.Dialogs;
using System;
using System.Collections.Generic;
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

namespace PrintCostCalculator3d.Views
{
    /// <summary>
    /// Interaktionslogik für CalculateMachineHourRateView.xaml
    /// </summary>
    public partial class CalculateMachineHourRateView : UserControl
    {
        #region ViewModel
        readonly CalculateMachineHourRateViewModel _viewModel = new CalculateMachineHourRateViewModel(DialogCoordinator.Instance);
        #endregion

        #region Constructor
        public CalculateMachineHourRateView()
        {
            InitializeComponent();
            DataContext = _viewModel;
        }
        #endregion

        #region Methods
        public void OnViewHide()
        {
            _viewModel.OnViewHide();
        }

        public void OnViewVisible()
        {
            _viewModel.OnViewVisible();
        }
        #endregion
    }
}
