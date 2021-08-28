using PrintCostCalculator3d.ViewModels._3dPrinting;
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

namespace PrintCostCalculator3d.Views._3dPrinting
{
    /// <summary>
    /// Interaktionslogik für _3dPrintingWorkstepView.xaml
    /// </summary>
    public partial class _3dPrintingWorkstepView : UserControl
    {
        #region ViewModel
        readonly _3dPrintingWorkstepViewModel _viewModel = new _3dPrintingWorkstepViewModel(DialogCoordinator.Instance);
        #endregion
        public _3dPrintingWorkstepView()
        {
            InitializeComponent();
            DataContext = this._viewModel;
        }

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
