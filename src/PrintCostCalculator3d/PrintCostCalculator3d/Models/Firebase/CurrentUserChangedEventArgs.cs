using Firebase.Auth;
using Newtonsoft.Json;

namespace PrintCostCalculator3d.Models.Firebase
{
    public partial class CurrentUserChangedEventArgs : EventArgs
    {
        #region Properties
        public UserCredential User { get; set; }

        public bool LoggedIn { get; set; } = false;
        #endregion

        #region Overrides
        public override string ToString()
        {
            return JsonConvertHelper.ToSettingsString(this);
        }
        #endregion
    }
}
