// Contains code from: https://stackoverflow.com/questions/10168240/encrypting-decrypting-a-string-in-c-sharp 
#if OpenSource
using AndreasReitberger.Core.Utilities;
using DeviceId;
using log4net;
using PrintCostCalculator3d.Models.Events;
using PrintCostCalculator3d.Models.WooCommerce;
using PrintCostCalculator3d.Resources.Localization;
using RestSharp;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using System.Linq;
using System.Management;
using System.Net;
using System.Net.Http;
using System.Security;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Aes = System.Security.Cryptography.Aes;

namespace PrintCostCalculator3d.Models.Settings
{
    public class VersionManager : BaseModel
    {
        #region Variables
        public const string LicensesFileName = "Licenes";
        public const string LicensesExtension = "xml";

        public Regex FormatCheck = new("^AR-((\\w{8})-){2}(\\w{8})$");

        static readonly ILog logger = LogManager.GetLogger(typeof(VersionManager));

        static readonly HttpClient httpClient = new();
        RestClient restClient;
        #endregion

        #region Properties
        // Collection with ID, Name, Username, Password
        ObservableCollection<LicenseInfo> _licenses = [];
        public ObservableCollection<LicenseInfo> Licenses
        {
            get => _licenses;
            set
            {
                if (_licenses == value) return;
                _licenses = value;
                if (Licenses is not null)
                {
                    Licenses.CollectionChanged -= Licenses_CollectionChanged;
                    Licenses.CollectionChanged += Licenses_CollectionChanged;
                }
                OnPropertyChanged();
            }
        }

        bool _licenseIsValid = true;

        public bool LicensesIsValid
        {
            get => _licenseIsValid;
            set
            {
                if (_licenseIsValid == value) return;
                _licenseIsValid = value;
                LicenseStateChanged(new LicenseStateChangedEventArgs()
                {
                    IsLicenseValid = value,
                });
                OnPropertyChanged();
            }
        }

        bool _licensesChanged = false;
        public bool LicensesChanged
        {
            get => _licensesChanged;
            set
            {
                if (_licensesChanged == value) return;
                _licensesChanged = value;
                OnPropertyChanged();
            }
        }

        bool _isLoaded = false;
        public bool IsLoaded
        {
            get => _isLoaded;
            set
            {
                if (_isLoaded == value) return;
                _isLoaded = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region SingleInstance
        static VersionManager? _instance;
        public static VersionManager Instance
        {
            get
            {
                _instance ??= new VersionManager();
                return _instance;
            }
            set
            {
                if (_instance == value) return;
                _instance = value;
            }
        }
        #endregion

        #region EventHandlers 
        public event EventHandler<LicenseStateChangedEventArgs>? OnLicenseStateChanged;
        protected virtual void LicenseStateChanged(LicenseStateChangedEventArgs e)
        {
            OnLicenseStateChanged?.Invoke(this, e);
        }

        public event EventHandler<LicenseInfoChangedEventArgs>? OnLicenseInfoChanged;
        protected virtual void LicenseInfoChanged(LicenseInfoChangedEventArgs e)
        {
            OnLicenseInfoChanged?.Invoke(this, e);
        }
        #endregion

        #region Constructor
        public VersionManager()
        {
            Licenses.CollectionChanged += Licenses_CollectionChanged;
            restClient = new RestClient($"https://{GlobalStaticConfiguration.LicenseUri}");
#if !OpenSource
            restClientEnvato = new RestClient($"{GlobalStaticConfiguration.AuthorSalesEnpointUri}");
#endif
        }
        public VersionManager(string wooCommerceEndpoint)
        {
            Licenses.CollectionChanged += Licenses_CollectionChanged;
            restClient = new RestClient(wooCommerceEndpoint);
#if !OpenSource
            restClientEnvato = new RestClient($"{GlobalStaticConfiguration.AuthorSalesEnpointUri}");
#endif
        }
        #endregion

        #region Events
        void Licenses_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            LicensesChanged = true;
            if (sender is not ObservableCollection<LicenseInfo> col || col.Count == 0)
            {
                DispatchManager.UpdateUIThreadSave(async () => LicensesIsValid = await IsLicenseValidAsync(null), true);
            }
            else
            {
                // Check next license if available
                DispatchManager.UpdateUIThreadSave(async () => LicensesIsValid = await IsLicenseValidAsync(col[0]), true);
            }
            //OnPropertyChanged(nameof(hasValidLicense));
        }
        #endregion

        #region Methods
        // List with ID and Name
        public IEnumerable<LicenseInfo> LicenseInfoList => Licenses.Select(x => new LicenseInfo(x.ID));

        public LicenseInfo? GetLicenseByID(Guid id) => Licenses?.FirstOrDefault(x => x?.ID == id);

        public bool HasValidLicense => !IsLoaded || Licenses.Count == 0 ? false : Licenses.Count == 1 && Licenses[0].IsLicenseActive;

        public async Task<bool> IsOnlineAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                using HttpResponseMessage response = await httpClient.GetAsync(
                    $"https://{GlobalStaticConfiguration.LicenseUri}",
                    HttpCompletionOption.ResponseHeadersRead,
                    cancellationToken).ConfigureAwait(false);
                return response.IsSuccessStatusCode;
            }
            catch (HttpRequestException)
            {
                return false;
            }
            catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return false;
            }
        }

        SecureString? _masterPassword;

        public bool VerifyMasterPasword(SecureString license) =>
            _masterPassword is not null &&
            SecureStringHelper.ConvertToString(_masterPassword).Equals(SecureStringHelper.ConvertToString(license));

        public string GetLicensesFileName() => $"{LicensesFileName}.{LicensesExtension}";

        public string GetLicensesFilePath()
        {
            try
            {
                string licensePath = Path.Combine(SettingsManager.GetSettingsLocation(), GetLicensesFileName());
                LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventFetchLicensePathFormated, licensePath));
                return licensePath;
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
                return string.Empty;
            }
        }

        #endregion

        #region Verify / Check
        public bool VerifyLicenseFormat(string? PurchaseCode) =>
            !string.IsNullOrEmpty(PurchaseCode) &&
            Regex.IsMatch(PurchaseCode, "^AR-((\\w{8})-){2}(\\w{8})$", RegexOptions.IgnoreCase);

        /// <summary>
        /// Checks the plugin update license woo sl.
        /// </summary>
        /// <param name="resultMessage">The result message.</param>
        /// <returns></returns>
        public async Task<Tuple<bool, string>> CheckPluginUpdateLicenseWooSlAsync(LicenseInfo lic)
        {
            ActivationResponseWooSl[]? ar = await ResponseWooSlAsync(WooCommerceSoftwareLicenseAction.PluginUpdate, lic);
            if (ar is not { Length: > 0 } || ar[0] is not { } response)
                return new(false, "The license server returned no response.");

            bool isActivated = response.Status == "success" && response.ErrorCode == "s205";
            return new(isActivated, response.ErrorMessage);
        }
        /// <summary>
        /// Checks the theme update license woo sl.
        /// </summary>
        /// <param name="resultMessage">The result message.</param>
        /// <returns></returns>
        public async Task<Tuple<bool, string>> CheckThemeUpdateLicenseWooSlAsync(LicenseInfo lic)
        {
            ActivationResponseWooSl[]? ar = await ResponseWooSlAsync(WooCommerceSoftwareLicenseAction.ThemeUpdate, lic);
            if (ar is not { Length: > 0 } || ar[0] is not { } response)
                return new(false, "The license server returned no response.");

            bool isActivated = response.Status == "success" && response.ErrorCode == "s205";
            return new(isActivated, response.ErrorMessage);
        }

        /// <summary>
        /// Gets the code version license woo sl.
        /// </summary>
        /// <param name="resultMessage">The result message.</param>
        /// <returns></returns>
        public async Task<Tuple<string, string>> GetCodeVersionLicenseWooSlAsync(LicenseInfo lic)
        {
            CodeVersionResponseWooSl[]? ar = await CodeVersionWooSlAsync(WooCommerceSoftwareLicenseAction.CodeVersion, lic);
            if (ar is not { Length: > 0 } || ar[0] is not { } response)
                return new("NO_CONNECTION", "The license server returned no response.");

            if (response.Status == "success" && response.ErrorCode == "s403" && response.VersionMessage is not null)
                return new(response.VersionMessage.Version, "Version fetched successfully!");

            return new(response.Status, "Error while getting the version");
        }
        public async Task<Tuple<string, string>> GetCodeVersionWooSlAsync()
        {
            CodeVersionResponseWooSl[]? ar = await CodeVersionWooSlAsync(WooCommerceSoftwareLicenseAction.CodeVersion);
            if (ar is not { Length: > 0 } || ar[0] is not { } response)
                return new("NO_CONNECTION", "The license server returned no response.");

            if (response.Status == "success" && response.ErrorCode == "s403" && response.VersionMessage is not null)
                return new(response.VersionMessage.Version, "Version fetched successfully!");

            return new(response.Status, "Error while getting the version");
        }
        #endregion

        #region Private
        async Task<string?> BaseRestApiCallAsync(
            string command,
            Method method = Method.Get,
            Dictionary<string, string>? parameters = null,
            CancellationTokenSource? cts = default
            )
        {
            string? result = string.Empty;
            if (cts == default)
            {
                cts = new(10000);
            }

            RestRequest request = new(command, method)
            {
                RequestFormat = DataFormat.Json
            };
            if (parameters?.Count > 0)
            {
                foreach (KeyValuePair<string, string> pair in parameters)
                {
                    request.AddQueryParameter(pair.Key, pair.Value);
                }
            }

            Uri fullUri = restClient.BuildUri(request);
            RestResponse respone = await restClient.ExecuteAsync(request, cts.Token).ConfigureAwait(false);
            if (respone.StatusCode == HttpStatusCode.OK && respone.ResponseStatus == ResponseStatus.Completed)
            {
                result = respone?.Content;
            }
            return result;
        }
#if !OpenSource
        async Task<string?> BaseEnvatoRestApiCallAsync(
            string command,
            Method method = Method.Get,
            Dictionary<string, string>? parameters = null,
            CancellationTokenSource? cts = default)
        {
            string? result = string.Empty;
            if (cts == default)
            {
                cts = new(10000);
            }

            RestRequest request = new(command, method)
            {
                RequestFormat = DataFormat.Json
            };
            ServicePointManager.Expect100Continue = true;
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;

            request.AddHeader("Authorization", $"Bearer {GlobalStaticConfiguration.AccessToken}");
            if (parameters?.Count > 0)
            {
                foreach (KeyValuePair<string, string> pair in parameters)
                {
                    request.AddQueryParameter(pair.Key, pair.Value);
                }
            }
            Uri fullUri = restClientEnvato.BuildUri(request);
            RestResponse respone = await restClientEnvato.ExecuteAsync(request, cts.Token).ConfigureAwait(false);
            if (respone.StatusCode == HttpStatusCode.OK && respone.ResponseStatus == ResponseStatus.Completed)
            {
                result = respone.Content;
            }
            return result;
        }
#endif

        async Task<ActivationResponseWooSl[]?> ResponseWooSlAsync(WooCommerceSoftwareLicenseAction action, LicenseInfo license)
        {
            try
            {
                UriBuilder builder = new(GlobalStaticConfiguration.LicenseUri);
                string command = string.Empty; //QueryStringWooCommerceSl(builder, action, license, "", true);

#if DEBUG || EnhancedDebugging
                LogHelper.LogInfoThreadSave(logger, string.Format(
                    Strings.EventLicenseDiagnosticsFormated, SecureStringHelper.ConvertToString(license.License),
                    license.ID,
                    $"WooCommerce: Query action = '{action.Value}', uri = '{builder.Uri}', command = '{command}' ."
                    ));
#endif
                Dictionary<string, string> parameters = new() {
                    { "woo_sl_action", action.Value },
                    { "product_unique_id", GlobalStaticConfiguration.LicenseProductName },
                    { "licence_key", SecureStringHelper.ConvertToString(license.License) },
                };
                if (action != WooCommerceSoftwareLicenseAction.DeleteKey)
                {
                    parameters.Add("domain", license.ID.ToString());
                }
                string? jsonResult = await BaseRestApiCallAsync(command, Method.Get, parameters, new(10000));

#if DEBUG || EnhancedDebugging
                LogHelper.LogInfoThreadSave(logger, string.Format(
                    Strings.EventLicenseDiagnosticsFormated, SecureStringHelper.ConvertToString(license.License),
                    license.ID,
                    $"WooCommerce: Json result received: json = {jsonResult}."
                    ));
#endif

                ActivationResponseWooSl[] result = JsonConvertHelper.ToObject<ActivationResponseWooSl[]>(jsonResult ?? "");
                return result;
            }
            catch (Exception exc)
            {
#if DEBUG || EnhancedDebugging
                LogHelper.LogErrorThreadSave(logger, string.Format(
                    Strings.EventLicenseDiagnosticsFormated, SecureStringHelper.ConvertToString(license.License),
                    license.ID,
                    $"Exception while quering WooCommerce: {exc.Message}."
                    ));
#else
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
#endif
                return null;
            }
        }

        /// <summary>
        /// Codes the version woo sl.
        /// </summary>
        /// <param name="action">The action.</param>
        /// <returns></returns>
        async Task<CodeVersionResponseWooSl[]?> CodeVersionWooSlAsync(WooCommerceSoftwareLicenseAction action, LicenseInfo? license = null)
        {
            try
            {
                UriBuilder builder = new(GlobalStaticConfiguration.LicenseUri);
                string command = string.Empty; // QueryStringWooCommerceSl(builder, action, license, "", true);
                Dictionary<string, string> parameters = new() {
                    { "woo_sl_action", action.Value },
                    { "product_unique_id", GlobalStaticConfiguration.LicenseProductName },
                };
                if (license?.License is not null)
                {
                    parameters.Add(
                    "licence_key", SecureStringHelper.ConvertToString(license.License));
                    if (action != WooCommerceSoftwareLicenseAction.DeleteKey)
                    {
                        parameters.Add("domain", license.ID.ToString());
                    }
                }
                string? jsonResult = await BaseRestApiCallAsync(command, Method.Get, parameters, new(10000));
                if (string.IsNullOrWhiteSpace(jsonResult))
                    return [];

                CodeVersionResponseWooSl[] result = JsonConvertHelper.ToObject<CodeVersionResponseWooSl[]>(jsonResult, []);
                return result;
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
                return null;
            }
        }

        [Obsolete("Replace with `GenerateUUID()` in a later version.")]
        public Guid GetCurrentGUID()
        {
            Guid uuid = Guid.NewGuid();
            try
            {
                ManagementClass mc = new("Win32_ComputerSystemProduct");
                ManagementObjectCollection moc = mc.GetInstances();

                foreach (ManagementObject mo in moc.Cast<ManagementObject>())
                {
                    if (Guid.TryParse(mo.Properties["UUID"].Value?.ToString(), out Guid parsedUuid))
                        uuid = parsedUuid;
                    break;
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }

            return uuid;
        }

        public string GenerateUUID()
        {
            try
            {
                DeviceIdBuilder deviceId = new DeviceIdBuilder()
                    //.AddMachineName()
                    //.AddOsVersion()
                    .OnWindows(windows => windows
                        .AddProcessorId()
                        .AddMotherboardSerialNumber()
                        //.AddSystemDriveSerialNumber()
                        );
                string id = deviceId.ToString();
                return id;
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            return string.Empty;
        }

        public async Task<bool> IsLicenseValidAsync(LicenseInfo? License)
        {
            try
            {
#if !OpenSource
                if (LicensesChanged)
                    LicensesChanged = false;
                if (License == null) return false;
                // Our own license
                if (FormatCheck.IsMatch(SecureStringHelper.ConvertToString(License.License)))
                {
                    // Check if already a check has been performed today
                    if (License.IsLicenseActive && License.LastLicenseCheck.Date == DateTime.Now.Date)
                    {
                        return true;
                    }
                    // If not, do the check
                    else
                    {
                        Tuple<bool, string> result = await StatusLicenseWooSlAsync(License);
                        License.IsLicenseActive = result.Item1;
                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventLicenseCheckMessageFormated, result.Item2));
                        License.LastLicenseCheck = DateTime.Now;
                        return License.IsLicenseActive;
                    }
                }
                // Envato license
                else if (FormatCheckEnvato.IsMatch(SecureStringHelper.ConvertToString(License.License)))
                {
                    Tuple<bool, string> resultEnvato = await StatusLicenseEnvatoAsync(License);
                    License.IsLicenseActive = resultEnvato.Item1;
                    License.LastLicenseCheck = DateTime.Now;
                    return License.IsLicenseActive;
                }
                // Format is invalid
                else
                {
                    return false;
                }
#else
                await Task.Delay(10);
                return true;
#endif
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
                return false;
            }
        }
        #endregion
    }
}
#endif