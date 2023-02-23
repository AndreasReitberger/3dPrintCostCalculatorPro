using PrintCostCalculator3d.ViewModels.Dialogs;
using System.Windows.Controls;


namespace PrintCostCalculator3d.Views.Dialogs
{
    /// <summary>
    /// Interaktionslogik für NewMaterialDialog.xaml
    /// </summary>
    public partial class NewMaterialDialog : UserControl
    {
        public NewMaterialDialog()
        {
            //DataContext = new NewMaterialDialogViewModel();
            InitializeComponent();
        }

        protected override void OnInitialized(EventArgs e)
        {
            base.OnInitialized(e);
            //((NewMaterialDialogViewModel)DataContext)?.OnInitialized(e);
        }
    }
}
