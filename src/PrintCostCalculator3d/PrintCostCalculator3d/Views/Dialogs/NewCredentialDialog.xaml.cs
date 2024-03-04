using System.Windows.Controls;

namespace PrintCostCalculator3d.Views.Dialogs
{
    /// <summary>
    /// Interaktionslogik für CredentialDialog.xaml
    /// </summary>
    public partial class NewCredentialDialog : UserControl
    {
        public NewCredentialDialog()
        {
            InitializeComponent();
        }

        void UserControl_Loaded(object? sender, System.Windows.RoutedEventArgs e)
        {
            // Need to be in loaded event, focusmanger won't work...
            TextBoxName.Focus();
        }
    }
}
