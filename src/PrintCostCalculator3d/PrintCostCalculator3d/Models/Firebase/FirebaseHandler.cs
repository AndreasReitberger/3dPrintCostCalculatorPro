using Firebase.Database;
using Firebase.Database.Query;
using Newtonsoft.Json.Linq;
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
        public void Subscribe<T>(Action<Tuple<string, T>> action, string child = "settings")
        {
            // Don't sync user data for anonymous logins
            if (CurrentUser?.User?.IsAnonymous == true) return;
            client = ConnectWithToken(Token);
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

        public void Unsubscribe<T>(string child = "settings")
        {
            if (client is null || CurrentUser is null) return;
            IDisposable observable = client
                .Child("users")
                .Child(CurrentUser.User.Uid)
                .Child(child)
                .AsObservable<T>()
                .Subscribe();
        }

        public void SubscribeUserSettings(Func<Tuple<string, Tuple<object, Type>>, Task> onDataChanged = null)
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
            });
        }
        #endregion

        #endregion
    }
}