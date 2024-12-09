namespace PrintCostCalculator3d.Views.Dialogs
{
    /// <summary>
    /// Interaktionslogik für LicenseDialog.xaml
    /// </summary>
    public partial class NewLicenseDialog
    {
        public NewLicenseDialog()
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
