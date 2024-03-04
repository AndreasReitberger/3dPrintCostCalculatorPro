using System.Windows;
using System.Windows.Controls;

namespace PrintCostCalculator3d.Views.Firebase
{
    /// <summary>
    /// Interaktionslogik für SearchFirebaseDataDialogView.xaml
    /// </summary>
    public partial class FirebaseRegisterDialogView : UserControl
    {
        public FirebaseRegisterDialogView()
        {
            InitializeComponent();
        }

        void UserControl_Loaded(object? sender, RoutedEventArgs e)
        {
            // Need to be in loaded event, focusmanger won't work...
            //PasswordBoxPassword.Focus();
        }
    }
}
