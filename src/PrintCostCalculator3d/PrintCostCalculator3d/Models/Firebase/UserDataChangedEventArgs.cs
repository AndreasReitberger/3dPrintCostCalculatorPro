using Firebase.Auth;
using Newtonsoft.Json;

namespace PrintCostCalculator3d.Models.Firebase
{
    public partial class UserDataChangedEventArgs : EventArgs
    {
        #region Properties
        public UserCredential User { get; set; }
        public string SettingsKey { get; set; }
        public Tuple<object, Type> ChangedSetting { get; set; }

        #endregion

        #region Overrides
        public override string ToString()
        {
            return JsonConvertHelper.ToSettingsString(this);
        }
        #endregion
    }
}
