using Firebase.Auth;
using Firebase.Database;
using Firebase.Database.Query;
using log4net;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace PrintCostCalculator3d.Models.Firebase
{
    public static class UserCredentialExtension
    {
        #region Logger
        public static readonly ILog logger = LogManager.GetLogger(type: System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);
        #endregion

        #region Methods

        public static async Task SaveUserSettingsAsync(this UserCredential user, FirebaseClient client, Dictionary<string, Tuple<object, Type>> settings, string child = "settings")
        {
            try
            {
                await client
                    .Child("users")
                    .Child(user.User.Uid)
                    .Child(child)
                    .PutAsync(settings);
            }
            catch (Exception exc)
            {
                // Log error
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public static async Task<Dictionary<string, Tuple<object, Type>>> GetAppSettingsAsync(this UserCredential user, FirebaseClient client, string child = "settings")
        {
            Dictionary<string, Tuple<object, Type>> result = new();
            try
            {
                ChildQuery t = client
                    .Child("users")
                    .Child(user.User.Uid)
                    .Child(child)
                    ;
                string listJson = await t.OnceAsJsonAsync();
                result = JsonConvertHelper.ToObject<Dictionary<string, Tuple<object, Type>>>(listJson);
            }
            catch (Exception exc)
            {
                // Log error
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            return result;
        }
        #endregion
    }
}