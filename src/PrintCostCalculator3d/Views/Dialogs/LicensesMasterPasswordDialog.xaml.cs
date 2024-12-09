using System.Windows.Controls;

namespace PrintCostCalculator3d.Views.Dialogs
{
    /// <summary>
    /// Interaktionslogik für LicensesMasterPasswordDialog.xaml
    /// </summary>
    public partial class LicensesMasterPasswordDialog : UserControl
    {
        public LicensesMasterPasswordDialog()
        {
            InitializeComponent();
        }
        void UserControl_Loaded(object? sender, System.Windows.RoutedEventArgs e)
        {
            // Need to be in loaded event, focusmanger won't work...
            PasswordBoxPassword.Focus();
        }
    }
}
