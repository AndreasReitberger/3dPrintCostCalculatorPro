namespace PrintCostCalculator3d.Views.Dialogs
{
    /// <summary>
    /// Interaktionslogik für LicensesSetMasterPasswordDialog.xaml
    /// </summary>
    public partial class LicensesSetMasterPasswordDialog
    {
        public LicensesSetMasterPasswordDialog()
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
