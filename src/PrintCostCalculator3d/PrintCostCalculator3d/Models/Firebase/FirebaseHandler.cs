using Firebase.Database;
using Firebase.Database.Query;
using Newtonsoft.Json.Linq;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using System.Threading.Tasks;

namespace PrintCostCalculator3d.Models.Firebase
{
    public partial class FirebaseHandler
    {
        #region Variablse
        readonly string apiKey = FirebaseSetup.ApiKey();
        readonly string authDomain = FirebaseSetup.AuthDomain();
        readonly string authKey = FirebaseSetup.AuthKey();
        readonly string baseUri = FirebaseSetup.BaseUri();

        protected FirebaseClient client;
        #endregion

        #region Instance
        static FirebaseHandler _instance;
        public static FirebaseHandler Instance
        {
            get
            {
                _instance ??= new();
                return _instance;
            }
            set
            {
                if (_instance == value) return;
                _instance = value;
            }
        }
        #endregion

        #region Constructor
        public FirebaseHandler()
        {
            apiKey = FirebaseSetup.ApiKey();
            authDomain = FirebaseSetup.AuthDomain();

            authKey = FirebaseSetup.AuthKey();
            baseUri = FirebaseSetup.BaseUri();
            UseDefaultConfig();
            Instance = this;
        }
        public FirebaseHandler(string authenticationKey) : base()
        {
            authKey = authenticationKey;
            Instance = this;
        }
        public FirebaseHandler(string authenticationKey, string uri) : base()
        {
            authKey = authenticationKey;
            baseUri = uri;
            Instance = this;
        }

        #endregion

        #region Methods

        #region Subscription
        public void Subscribe<T>(Action<Tuple<string, T>> action, string username, string password, string child = "settings")
        {
            try
            {
                // Don't sync user data for anonymous logins
                if (CurrentUser?.User?.IsAnonymous == true) return;
                if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password)) return;
                // Auth must be a function, otherwise the expired token cannot be refreshed.
                client = ConnectWithLogin(() => LoginSubscribeAndGetTokenAsync(username, password));
                IDisposable observable = client
                    .Child("users")
                    .Child(CurrentUser.User.Uid)
                    .Child(child)
                    .AsObservable<T>()
                    .Subscribe(data =>
                    {
                        action?.Invoke(new Tuple<string, T>(data.Key, data.Object));
                    });
            }
            catch (Exception exc)
            {
                // Log error
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public void Unsubscribe<T>(string child = "settings")
        {
            try
            {
                if (client is null || CurrentUser is null) return;
                IDisposable observable = client
                    .Child("users")
                    .Child(CurrentUser.User.Uid)
                    .Child(child)
                    .AsObservable<T>()
                    .Subscribe();
            }
            catch (Exception exc)
            {
                // Log error
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public void SubscribeUserSettings(string username, string password, Func<Tuple<string, Tuple<object, Type>>, Task> onDataChanged = null)
        {
            try
            {
                Subscribe<object>(async (p) =>
                {
                    if (p.Item2 is JObject json)
                    {
                        bool fire = false;
                        Tuple<object, Type> data = JsonConvertHelper.ToObject<Tuple<object, Type>>(json.ToString());
                        if (CloudSettings.TryGetValue(p.Item1, out Tuple<object, Type> value))
                        {
                            if (!value.Equals(data))
                            {
                                CloudSettings?.TryUpdate(p.Item1, data, value);
                                fire = true;
                            }
                        }
                        else
                        {
                            CloudSettings?.TryAdd(p.Item1, data);
                            fire = true;
                        }
                        if (fire)
                        {
                            // Pass back the changed data package to the caller
                            await onDataChanged?.Invoke(new(p.Item1, data));
                            OnUserDataChangedEvent(new()
                            {
                                User = CurrentUser,
                                SettingsKey = p.Item1,
                                ChangedSetting = data,
                            });
                        }
                    }
                }, username: username, password: password);
            }
            catch (Exception exc)
            {
                // Log error
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        #endregion

        #endregion
    }
}