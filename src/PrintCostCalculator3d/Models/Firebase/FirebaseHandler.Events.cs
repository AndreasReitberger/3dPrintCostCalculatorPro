using CommunityToolkit.Mvvm.ComponentModel;

namespace PrintCostCalculator3d.Models.Firebase
{
    public partial class FirebaseHandler : ObservableObject
    {
        #region Events
        public event EventHandler? CurrentUserChanged;
        protected virtual void OnCurrentUserChangedEvent(CurrentUserChangedEventArgs e)
        {
            CurrentUserChanged?.Invoke(this, e);
        }

        public event EventHandler? UserDataChanged;
        protected virtual void OnUserDataChangedEvent(UserDataChangedEventArgs e)
        {
            UserDataChanged?.Invoke(this, e);
        }
        #endregion
    }
}
