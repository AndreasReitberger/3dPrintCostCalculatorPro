using System.Windows;
using System.Windows.Controls;

namespace PrintCostCalculator3d.Views.Dialogs
{
    /// <summary>
    /// Interaktionslogik für CredentialsMasterPasswordDialog.xaml
    /// </summary>
    public partial class CredentialsMasterPasswordDialog : UserControl
    {
        public CredentialsMasterPasswordDialog()
        {
            InitializeComponent();
        }
        void UserControl_Loaded(object? sender, RoutedEventArgs e)
        {
            // Need to be in loaded event, focusmanger won't work...
            PasswordBoxPassword.Focus();
        }
    }
}
