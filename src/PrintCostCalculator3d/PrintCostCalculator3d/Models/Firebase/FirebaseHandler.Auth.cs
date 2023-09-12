using CommunityToolkit.Mvvm.ComponentModel;
using Firebase.Auth;
using Firebase.Auth.Providers;
using Firebase.Auth.Repository;
using Firebase.Database;
using PrintCostCalculator3d.Models.Settings;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Threading.Tasks;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.StartPanel;

namespace PrintCostCalculator3d.Models.Firebase
{
    public partial class FirebaseHandler : ObservableObject
    {
        #region Variables

        protected FirebaseAuthClient authClient;

        #endregion

        #region Properties

        [ObservableProperty]
        FirebaseAuthConfig config;
        partial void OnConfigChanged(FirebaseAuthConfig value)
        {
            authClient = new(value);
        }

        [ObservableProperty]
        UserCredential currentUser;
        partial void OnCurrentUserChanged(UserCredential value)
        {
            OnCurrentUserChangedEvent(new()
            {
                User = value,
                LoggedIn = value?.OperationType == OperationType.SignIn && value?.User != null,
            });
            if (value is null)
            {
                Token = string.Empty;
            }
        }
        partial void OnCurrentUserChanging(UserCredential value)
        {
            Unsubscribe<object>();
        }

        [ObservableProperty]
        string token;
        partial void OnTokenChanged(string value)
        {
            //Unsubscribe<object>();
            // Force client to be refreshed with a new token
            client = null;
        }

        [ObservableProperty]
        ConcurrentDictionary<string, Tuple<object, Type>> cloudSettings = new();
        partial void OnCloudSettingsChanged(ConcurrentDictionary<string, Tuple<object, Type>> value)
        {

        }

        #endregion

        #region Ctor
        public FirebaseHandler(string authenticationKey, string uri, string api) : base()
        {
            apiKey = api;
            authKey = authenticationKey;
            baseUri = uri;
            Instance = this;
        }
        public FirebaseHandler(string authenticationKey, string uri, string api, FirebaseAuthConfig config) : base()
        {
            Config = config;
            apiKey = api;
            authKey = authenticationKey;
            baseUri = uri;
            Instance = this;
        }
        #endregion

        #region Config
        public void UseDefaultConfig()
        {
            Config = GetDefaultAuthConfig();
            authClient = new FirebaseAuthClient(Config);
        }
        public FirebaseAuthConfig GetDefaultAuthConfig()
        {
            return new()
            {
                ApiKey = apiKey,
                AuthDomain = authDomain,
                Providers = new FirebaseAuthProvider[]
                {
                    new EmailProvider(),
                    new GoogleProvider().AddScopes("email"),
                },
                UserRepository = new FileUserRepository(GlobalStaticConfiguration.App_Secret),
            };
        }
        #endregion

        #region Login / Logout Handling
        public FirebaseClient ConnectWithLogin(Func<Task<string>> login)
        {
            return new(baseUri, new FirebaseOptions
            {
                AuthTokenAsyncFactory = login,
            });
        }

        public FirebaseClient ConnectWithToken(string token)
        {
            return new(baseUri, new FirebaseOptions
            {
                AuthTokenAsyncFactory = () => Task.FromResult(token)
            });
        }

        public async Task<UserCredential> LoginAnonymouslyAsync()
        {
            CurrentUser = await authClient?.SignInAnonymouslyAsync();
            Token = await GetUserTokenAsync(CurrentUser);
            return CurrentUser;
        }

        /// <summary>
        /// Login method for the <c>Subscribe</c> method.
        /// </summary>
        /// <param name="username">Username</param>
        /// <param name="password">Corresponding password</param>
        /// <returns>Token</returns>
        public async Task<string> LoginSubscribeAndGetTokenAsync(string username, string password)
        {
            // Avoid multiple logins if the session is actually still valid and the user hasn't changed
            if (CurrentUser?.User?.Info?.Email == username && CurrentUser?.User?.Credential.IsExpired() is false)
            {
                return CurrentUser?.User?.Credential?.IdToken;
            }
            CurrentUser = await authClient?.SignInWithEmailAndPasswordAsync(username, password);
            // Refresh the token, so that the client is updated afterwards
            Token = await CurrentUser?.User?.GetIdTokenAsync();
            return Token;
        }

        public async Task<string> LoginAndGetTokenAsync(string username, string password, Func<Tuple<string, Tuple<object, Type>>, Task> onDataChanged = null)
        {
            UserCredential user = await LoginWithEmailAndPasswordAsync(username, password, onDataChanged);
            return await user?.User?.GetIdTokenAsync();
        }

        public async Task<UserCredential> LoginWithEmailAndPasswordAsync(string username, string password, Func<Tuple<string, Tuple<object, Type>>, Task> onDataChanged = null)
        {
            CurrentUser = await authClient?.SignInWithEmailAndPasswordAsync(username, password);
            Token = await GetUserTokenAsync(CurrentUser);
            CloudSettings = await GetAppSettingsConcurrentDictionaryAsync();
            SubscribeUserSettings(username: username, password: password, onDataChanged);

            return CurrentUser;
        }

        public async Task<UserCredential> RegisterWithEmailAndPasswordAsync(string username, string password, string displayName, Func<Tuple<string, Tuple<object, Type>>, Task> onDataChanged = null)
        {
            CurrentUser = await authClient?.CreateUserWithEmailAndPasswordAsync(username, password, displayName);
            Token = await GetUserTokenAsync(CurrentUser);
            CloudSettings = await GetAppSettingsConcurrentDictionaryAsync();
            SubscribeUserSettings(username: username, password: password, onDataChanged);

            return CurrentUser;
        }

        public static Task<string> GetUserTokenAsync(UserCredential user) => user?.User?.GetIdTokenAsync();

        public void Logout()
        {
            authClient?.SignOut();
            CurrentUser = null;
        }
        #endregion

    }
}