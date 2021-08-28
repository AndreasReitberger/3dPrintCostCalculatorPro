// Contains code from: https://stackoverflow.com/questions/10168240/encrypting-decrypting-a-string-in-c-sharp 

using System;
using PrintCostCalculator3d.Utilities;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Security;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Serialization;
using System.Net;
using System.Web;
using System.Runtime.Serialization.Json;
using System.Management;
using System.Text.RegularExpressions;
using log4net;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Models.Events;
using System.Collections.Specialized;
using AndreasReitberger.Utilities;
using PrintCostCalculator3d.Models.WooCommerce;

namespace PrintCostCalculator3d.Models.Settings
{
    public class SharedLicenseManager : BaseModel
    {
        #region Variables
        public const string LicensesFileName = "Licenes";
        public const string LicensesExtension = "xml";

        public Regex FormatCheck = new Regex("^AR-((\\w{8})-){2}(\\w{8})$");
        public Regex FormatCheckEnvato = new Regex("^(\\w{8})-((\\w{4})-){3}(\\w{12})$", RegexOptions.IgnoreCase);

        static readonly ILog logger = LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);
        #endregion

        #region Properties
        // Collection with ID, Name, Username, Password
        ObservableCollection<LicenseInfo> _licenses = new ObservableCollection<LicenseInfo>();
        public ObservableCollection<LicenseInfo> Licenses
        {
            get => _licenses;
            set
            {
                if (_licenses == value) return;
                _licenses = value;
                if(Licenses != null)
                {
                    Licenses.CollectionChanged -= Licenses_CollectionChanged;
                    Licenses.CollectionChanged += Licenses_CollectionChanged;
                }
                OnPropertyChanged();
            }
        }

        bool _licenseIsValid = false;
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
        static SharedLicenseManager _instance;
        public static SharedLicenseManager Instance
        {
            get
            {
                if (_instance == null)
                    _instance = new SharedLicenseManager();
                return _instance;
            }
        }
        #endregion

        #region EventHandlers 
        public event EventHandler<LicenseStateChangedEventArgs> OnLicenseStateChanged;
        protected virtual void LicenseStateChanged(LicenseStateChangedEventArgs e)
        {
            OnLicenseStateChanged?.Invoke(this, e);
        }

        public event EventHandler<LicenseInfoChangedEventArgs> OnLicenseInfoChanged;
        protected virtual void LicenseInfoChanged(LicenseInfoChangedEventArgs e)
        {
            OnLicenseInfoChanged?.Invoke(this, e);
        }
        #endregion

        #region Constructor
        public SharedLicenseManager()
        {
            Licenses.CollectionChanged += Licenses_CollectionChanged;
        }


        #endregion

        #region Events
        void Licenses_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            LicensesChanged = true;
            var col = sender as ObservableCollection<LicenseInfo>;
            if (col == null || col.Count == 0)
                LicensesIsValid = IsLicenseValid(null);
            else
            {
                // Check next license if available
                LicensesIsValid = IsLicenseValid(col[0]);
           }
            //OnPropertyChanged(nameof(hasValidLicense));
        }
        #endregion

        // List with ID and Name
        public IEnumerable<LicenseInfo> LicenseInfoList
        {
            get { return Licenses.Select(x => new LicenseInfo(x.ID)); }
        }

        public LicenseInfo GetLicenseByID(Guid id)
        {
            return Licenses.FirstOrDefault(x => x.ID == id);
        }

        public bool hasValidLicense
        {
            get
            {
                if (!IsLoaded || Licenses.Count == 0)
                    return false;
                else if (Licenses.Count == 1 && Licenses[0].isValid)
                    return true;
                else
                    return false;
            }
        }

        public bool IsOnline { get => LicenseServerIsAvailable(); }
        bool LicenseServerIsAvailable()
        {
            try
            {
                using (var client = new WebClient())
                using (client.OpenRead(GlobalStaticConfiguration.licenseUri))
                    return true;
            }
            catch
            {
                return false;
            }
        }

        SecureString _masterPassword;

        public bool VerifyMasterPasword(SecureString license)
        {
            return SecureStringHelper.ConvertToString(_masterPassword).Equals(SecureStringHelper.ConvertToString(license));
        }

        public string GetLicensesFileName()
        {
            return $"{LicensesFileName}.{LicensesExtension}";
        }

        public string GetLicensesFilePath()
        {
            try
            {
                string licensePath = Path.Combine(SettingsManager.GetSettingsLocation(), GetLicensesFileName());
                logger.InfoFormat(Strings.EventFetchLicensePathFormated, licensePath);
                return licensePath;
            }
            catch (Exception exc)
            {
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
                return string.Empty;
            }
        }

        public bool Load(SecureString pasword)
        {
            try
            {
                byte[] xml = null;

                // Decrypt file
                if (File.Exists(GetLicensesFilePath()))
                {
                    var cipherWithSaltAndIv = File.ReadAllBytes(GetLicensesFilePath());

                    xml = Decrypt(cipherWithSaltAndIv, SecureStringHelper.ConvertToString(pasword));
                }

                // Save master pw for encryption
                SetMasterPassword(pasword);

                // Check if array is empty...
                if (xml != null && xml.Length > 0)
                    DeserializeFromByteArray(xml);

                Licenses.CollectionChanged += Licenses_CollectionChanged;

                IsLoaded = true;

                return true;
            }
            catch (CryptographicException exc)
            {
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
                return false;
            }
        }

        void DeserializeFromByteArray(byte[] xml)
        {
            var xmlSerializer = new XmlSerializer(typeof(List<LicenseInfoSerializable>));

            using (var memoryStream = new MemoryStream(xml))
            {
                ((List<LicenseInfoSerializable>)(xmlSerializer.Deserialize(memoryStream))).ForEach(license => 
                AddLicense(new LicenseInfo(license.ID, SecureStringHelper.ConvertToSecureString(license.License), license.isValid, license.LastLicenseCheck)));
            }
        }

        public void Save()
        {
            try
            {
                // Create the directory if it does not exist
                Directory.CreateDirectory(SettingsManager.GetSettingsLocation());
                // Serialize as xml (utf-8)
                byte[] credentials = SerializeToByteArray();

                // Encrypt with master pw and save file
                byte[] encrypted = Encrypt(credentials, SecureStringHelper.ConvertToString(_masterPassword));

                // Check if the path exists, create if not
                string path = GetLicensesFilePath();
                File.WriteAllBytes(path, encrypted);
                logger.InfoFormat(Strings.EventLicenseSavedSuccessfullyAtFormated, path);

                LicensesChanged = false;
            }
            catch (Exception exc)
            {
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
            }
        }

        byte[] SerializeToByteArray()
        {
            // Convert CredentialInfo to CredentialInfoSerializable
            var list = new List<LicenseInfoSerializable>();

            foreach (var info in Licenses)
            {
                list.Add(new LicenseInfoSerializable(info.ID, SecureStringHelper.ConvertToString(info.License), info.isValid, info.LastLicenseCheck));
            }

            var xmlSerializer = new XmlSerializer(typeof(List<LicenseInfoSerializable>));

            using (var memoryStream = new MemoryStream())
            {
                using (var streamWriter = new StreamWriter(memoryStream, Encoding.UTF8))
                {
                    xmlSerializer.Serialize(streamWriter, list);
                    return memoryStream.ToArray();
                }
            }
        }

        public void SetMasterPassword(SecureString masterPasword)
        {
            _masterPassword = masterPasword;
        }

        public void AddLicense(LicenseInfo license)
        {
            try
            {
                Licenses.Add(license);
                Save();
                logger.InfoFormat(Strings.EventLicenseAddFormated, license.ToString());
            }
            catch (Exception exc)
            {
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
            }
        }

        public void RemoveLicense(LicenseInfo license)
        {
            try
            {
                Licenses.Remove(license);
                Save();
                logger.InfoFormat(Strings.EventLicenseRemovedFormated, license.ToString());
            }
            catch (Exception exc)
            {
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
            }
        }

        #region Encryption / Decryption
        const int KeySize = 256;
        const int Iterations = 100000;

        static byte[] Encrypt(byte[] text, string password)
        {
            var salt = Generate256BitsOfRandomEntropy();
            var iv = Generate256BitsOfRandomEntropy();

            using (var rfc2898DeriveBytes = new Rfc2898DeriveBytes(password, salt, Iterations))
            {
                var key = rfc2898DeriveBytes.GetBytes(KeySize / 8); // 256 Bits / 8 Bits = 32 Bytes

                using (var rijndaelManaged = new RijndaelManaged())
                {
                    rijndaelManaged.BlockSize = 256;
                    rijndaelManaged.Mode = CipherMode.CBC;
                    rijndaelManaged.Padding = PaddingMode.PKCS7;

                    using (var encryptor = rijndaelManaged.CreateEncryptor(key, iv))
                    {
                        using (var memoryStream = new MemoryStream())
                        {
                            using (var cryptoStream = new CryptoStream(memoryStream, encryptor, CryptoStreamMode.Write))
                            {
                                cryptoStream.Write(text, 0, text.Length);
                                cryptoStream.FlushFinalBlock();

                                var cipher = salt;
                                cipher = cipher.Concat(iv).ToArray();
                                cipher = cipher.Concat(memoryStream.ToArray()).ToArray();

                                memoryStream.Close();
                                cryptoStream.Close();

                                return cipher;
                            }
                        }
                    }
                }
            }
        }

        static byte[] Decrypt(byte[] cipherWithSaltAndIv, string password)
        {
            var salt = cipherWithSaltAndIv.Take(KeySize / 8).ToArray(); // 256 bits / 8 bits = 32 bytes
            var iv = cipherWithSaltAndIv.Skip(KeySize / 8).Take(KeySize / 8).ToArray(); // Skip 32 bytes, take 32 Bytes iv
            var cipher = cipherWithSaltAndIv.Skip((KeySize / 8) * 2).Take(cipherWithSaltAndIv.Length - ((KeySize / 8) * 2)).ToArray(); // Skip 64 bytes, take cipher bytes (length - 64)

            using (var rfc2898DeriveBytes = new Rfc2898DeriveBytes(password, salt, Iterations))
            {
                var key = rfc2898DeriveBytes.GetBytes(KeySize / 8); // 256 Bits / 8 Bits = 32 Bytes

                using (var rijndaelManaged = new RijndaelManaged())
                {
                    rijndaelManaged.BlockSize = 256;
                    rijndaelManaged.Mode = CipherMode.CBC;
                    rijndaelManaged.Padding = PaddingMode.PKCS7;

                    using (var decryptor = rijndaelManaged.CreateDecryptor(key, iv))
                    {
                        using (var memoryStream = new MemoryStream(cipher))
                        {
                            using (var cryptoStream = new CryptoStream(memoryStream, decryptor, CryptoStreamMode.Read))
                            {
                                var text = new byte[cipher.Length];
                                cryptoStream.Read(text, 0, text.Length);

                                memoryStream.Close();
                                cryptoStream.Close();

                                return text;
                            }
                        }
                    }
                }
            }
        }
        static byte[] Generate256BitsOfRandomEntropy()
        {
            var randomBytes = new byte[32]; // 32 * 8 = 256 Bits.

            using (var rngCryptoServiceProvider = new RNGCryptoServiceProvider())
            {
                rngCryptoServiceProvider.GetBytes(randomBytes);
            }

            return randomBytes;
        }
        #endregion

        #region Verify / Check
        public bool VerifyLicenseFormat(string PurchaseCode)
        {
            if (PurchaseCode.Length == 0)
                return false;
            return Regex.IsMatch(PurchaseCode, "^AR-((\\w{8})-){2}(\\w{8})$", RegexOptions.IgnoreCase);
        }

         bool StatusLicenseEnvato(out string resultMessage, LicenseInfo License)
        {
            var builder = new UriBuilder(GlobalStaticConfiguration.author_sales_enpoint_uri);          
            var syncClient = new WebClient();
            syncClient.Headers.Add("Authorization", $"Bearer {GlobalStaticConfiguration.accesstoken}");
            syncClient.Headers.Add("User-Agent", "A software tool to calculate prices for 3D Prints.");

            ServicePointManager.Expect100Continue = true;
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            try
            {
                //GET DATA FROM PURCHASE CODE
                string data = QueryString(builder, SecureStringHelper.ConvertToString(License.License));
                var responseStream = syncClient.DownloadString(data);

                DataContractJsonSerializer js = new DataContractJsonSerializer(typeof(VerifyPurchaseCodeRespone));
                var ms = new MemoryStream(System.Text.ASCIIEncoding.ASCII.GetBytes(responseStream));

                VerifyPurchaseCodeRespone ar = (VerifyPurchaseCodeRespone)js.ReadObject(ms);
                //CHECK IF TE ITEM ID IS THE SAME AS SET FOR THIS TOOL
                if (ar.Item.Id == GlobalStaticConfiguration.ItemId)
                {
                    License.isValid = true;
                    resultMessage = "License is valid!";
                        return true;
                    }
                    else
                    {
                    resultMessage = "License is valid, but for a diffrent item";
                        return false;
                    }
                }
            catch (Exception exc)
            {
                resultMessage = "The purchase code you've provided is not valid for this application";
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
                return false;
            }
            
        }

        public bool ActivateLicenseWooSl(out string resultMessage, LicenseInfo lic)
        {
            if (!VerifyLicenseFormat(SecureStringHelper.ConvertToString(lic.License)))
            {
                throw new Exception("The license key format of \"" + SecureStringHelper.ConvertToString(lic.License) + "\" is invalid!");
            }
            ActivationResponseWooSl[] ar = ResponseWooSl(WooCommerceSoftwareLicenseAction.Activate, lic);
            try
            {
                if (ar == null)
                {
                    resultMessage = "No internet connection available...";
                    return false;
                }
                if (ar[0].Status == "success" && (ar[0].ErrorCode == "s100" || ar[0].ErrorCode == "s101"))
                {
                    //license is activated.
                    resultMessage = ar[0].ErrorMessage; // = ar.Sig;
                    return true;
                }
                else
                {
                    //could not activate the license.
                    resultMessage = ar[0].ErrorMessage; // = ar.Sig;
                    return false;
                }
            }
            catch (Exception ex)
            {
                resultMessage = ex.Message; // = ar.Sig;
                return false;
            }

        }
        /// <summary>
        /// Deactivates the license woo sl.
        /// </summary>
        /// <param name="resultMessage">The result message.</param>
        /// <returns></returns>
        public bool DeactivateLicenseWooSl(out string resultMessage, LicenseInfo lic)
        {
            ActivationResponseWooSl[] ar = ResponseWooSl(WooCommerceSoftwareLicenseAction.Deactivate, lic);
            try
            {
                if (ar == null)
                {
                    resultMessage = "No internet connection available...";
                    return false;
                }
                if (ar[0].Status == "success" && (ar[0].ErrorCode == "s201"))
                {
                    //license is activated.
                    resultMessage = ar[0].ErrorMessage; // = ar.Sig;
                    return true;
                }
                else
                {
                    //could not activate the license.
                    resultMessage = ar[0].ErrorMessage; // = ar.Sig;
                    return false;
                }
            }
            catch (Exception ex)
            {
                resultMessage = ex.Message; // = ar.Sig;
                return false;
            }

        }
        /// <summary>
        /// Statuses the license woo sl.
        /// </summary>
        /// <param name="resultMessage">The result message.</param>
        /// <returns></returns>
        public bool StatusLicenseWooSl(out string resultMessage, LicenseInfo lic)
        {
            ActivationResponseWooSl[] ar = ResponseWooSl(WooCommerceSoftwareLicenseAction.StatusCheck, lic);
            try
            {
                if (ar == null)
                {
                    DateTime dt = DateTime.Now.AddDays(-5);
                    if (lic.LastLicenseCheck != null && lic.LastLicenseCheck > dt)
                    {
                        resultMessage = "No internet connection available, however the date of the last check is valid";
                        return true;
                    }
                    else
                    {
                        resultMessage = "No internet connection available and the date of the last check is invalid. Connect to the internet to recheck your licence!";
                        return false;
                    }
                }
                if (ar[0].Status == "success" && (ar[0].ErrorCode == "s205"))
                {
                    //var curLic = GetLicenseByID(lic.ID).LastLicenseCheck = DateTime.Now;
                    //Save();
                    resultMessage = ar[0].ErrorMessage; // = ar.Sig;
                    return true;
                }
                else
                {
                    //could not activate the license.
                    resultMessage = ar[0].ErrorMessage; // = ar.Sig;
                    return false;
                }
            }
            catch (Exception exc)
            {
                resultMessage = exc.Message; // = ar.Sig;
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
                return false;
            }

        }
        /// <summary>
        /// Checks the plugin update license woo sl.
        /// </summary>
        /// <param name="resultMessage">The result message.</param>
        /// <returns></returns>
        public bool CheckPluginUpdateLicenseWooSl(out string resultMessage, LicenseInfo lic)
        {
            ActivationResponseWooSl[] ar = ResponseWooSl(WooCommerceSoftwareLicenseAction.PluginUpdate, lic);
            try
            {
                if (ar == null)
                {
                    resultMessage = "No internet connection available...";
                    return false;
                }
                if (ar[0].Status == "success" && (ar[0].ErrorCode == "s205"))
                {
                    //license is activated.
                    resultMessage = ar[0].ErrorMessage; // = ar.Sig;
                    return true;
                }
                else
                {
                    //could not activate the license.
                    resultMessage = ar[0].ErrorMessage; // = ar.Sig;
                    return false;
                }
            }
            catch (Exception ex)
            {
                resultMessage = ex.Message; // = ar.Sig;
                return false;
            }

        }
        /// <summary>
        /// Checks the theme update license woo sl.
        /// </summary>
        /// <param name="resultMessage">The result message.</param>
        /// <returns></returns>
        public bool CheckThemeUpdateLicenseWooSl(out string resultMessage, LicenseInfo lic)
        {
            ActivationResponseWooSl[] ar = ResponseWooSl(WooCommerceSoftwareLicenseAction.ThemeUpdate, lic);
            try
            {
                if (ar == null)
                {
                    resultMessage = "No internet connection available...";
                    return false;
                }
                if (ar[0].Status == "success" && (ar[0].ErrorCode == "s205"))
                {
                    //license is activated.
                    resultMessage = ar[0].ErrorMessage; // = ar.Sig;
                    return true;
                }
                else
                {
                    //could not activate the license.
                    resultMessage = ar[0].ErrorMessage; // = ar.Sig;
                    return false;
                }
            }
            catch (Exception ex)
            {
                resultMessage = ex.Message; // = ar.Sig;
                return false;
            }

        }
        /// <summary>
        /// Gets the code version license woo sl.
        /// </summary>
        /// <param name="resultMessage">The result message.</param>
        /// <returns></returns>
        public string GetCodeVersionLicenseWooSl(out string resultMessage, LicenseInfo lic)
        {
            CodeVersionResponseWooSl[] ar = CodeVersionWooSl(WooCommerceSoftwareLicenseAction.CodeVersion, lic);
            try
            {
                if (ar == null)
                {
                    resultMessage = "No internet connection available...";
                    return "NO_CONNECTION";
                }
                if (ar[0].Status == "success" && (ar[0].ErrorCode == "s403"))
                {
                    //license is activated.
                    resultMessage = "Version fetched successfully!";
                    return ar[0].versionMessage.Version;
                }
                else
                {
                    //could not activate the license.
                    resultMessage = "Error while getting the version";// ar[0].versionMessage[0]; // = ar.Sig;
                    return resultMessage;
                }
            }
            catch (Exception ex)
            {
                resultMessage = ex.Message; // = ar.Sig;
                return resultMessage;
            }

        }
        public string GetCodeVersionWooSl(out string resultMessage)
        {
            CodeVersionResponseWooSl[] ar = CodeVersionWooSl(WooCommerceSoftwareLicenseAction.CodeVersion);
            try
            {
                if (ar == null)
                {
                    resultMessage = "No internet connection available...";
                    return "NO_CONNECTION";
                }
                if (ar[0].Status == "success" && (ar[0].ErrorCode == "s403"))
                {
                    //license is activated.
                    resultMessage = "Version fetched successfully!";
                    return ar[0].versionMessage.Version;
                }
                else
                {
                    //could not activate the license.
                    resultMessage = "Error while getting the version";// ar[0].versionMessage[0]; // = ar.Sig;
                    return resultMessage;
                }
            }
            catch (Exception ex)
            {
                resultMessage = ex.Message; // = ar.Sig;
                return resultMessage;
            }

        }
        /// <summary>
        /// Deletes the key license woo sl.
        /// </summary>
        /// <param name="resultMessage">The result message.</param>
        /// <returns></returns>
        public bool DeleteKeyLicenseWooSl(out string resultMessage, LicenseInfo lic)
        {
            ActivationResponseWooSl[] ar = ResponseWooSl(WooCommerceSoftwareLicenseAction.DeleteKey, lic);
            try
            {
                if (ar[0].Status == "success" && (ar[0].ErrorCode == "s205"))
                {
                    //license is activated.
                    resultMessage = ar[0].ErrorMessage; // = ar.Sig;
                    RemoveLicense(lic);
                    Save();
                    return true;
                }
                else
                {
                    //could not activate the license.
                    resultMessage = ar[0].ErrorMessage; // = ar.Sig;
                    return false;
                }
            }
            catch (Exception ex)
            {
                resultMessage = ex.Message; // = ar.Sig;
                return false;
            }

        }
        #endregion

        #region Private
        static string QueryStringWooCommerceSl(UriBuilder builder, WooCommerceSoftwareLicenseAction action, LicenseInfo lic = null, string version = "")
        {
            var query = HttpUtility.ParseQueryString(builder.Query);
            query["woo_sl_action"] = action.Value;
            if(lic != null)
                query["licence_key"] = SecureStringHelper.ConvertToString(lic.License);
            query["product_unique_id"] = GlobalStaticConfiguration.licenseProductName;
            if (action == WooCommerceSoftwareLicenseAction.PluginUpdate || action == WooCommerceSoftwareLicenseAction.ThemeUpdate)
                query["version"] = version;
            if (lic != null && action != WooCommerceSoftwareLicenseAction.DeleteKey)
                query["domain"] = lic.ID.ToString();
            builder.Query = query.ToString();
            return builder.ToString();
        }
        static string QueryString(UriBuilder builder, string PurchaseCode)
        {
            //build the query string.
            var query = HttpUtility.ParseQueryString(builder.Query);
            query["code"] = PurchaseCode;
            builder.Query = query.ToString();
            return builder.ToString();
        }
        static ActivationResponseWooSl[] ResponseWooSl(WooCommerceSoftwareLicenseAction action, LicenseInfo lic)
        {
            var builder = new UriBuilder(GlobalStaticConfiguration.licenseUri);
            var syncClient = new WebClient();
            ServicePointManager.Expect100Continue = true;
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            string query;
            try
            {
                string responseStream = syncClient.DownloadString(query = QueryStringWooCommerceSl(builder, action, lic));
                using (var ms = new MemoryStream(Encoding.Unicode.GetBytes(responseStream)))
                {
                    DataContractJsonSerializer js = new DataContractJsonSerializer(typeof(ActivationResponseWooSl[]));
                    return (ActivationResponseWooSl[])js.ReadObject(ms);
                }
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                return null;
            }
        }
        /// <summary>
        /// Codes the version woo sl.
        /// </summary>
        /// <param name="action">The action.</param>
        /// <returns></returns>
        static CodeVersionResponseWooSl[] CodeVersionWooSl(WooCommerceSoftwareLicenseAction action, LicenseInfo lic = null)
        {
            var builder = new UriBuilder(GlobalStaticConfiguration.licenseUri);
            var syncClient = new WebClient();
            ServicePointManager.Expect100Continue = true;
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            try
            {
                string query;
                string responseStream = syncClient.DownloadString(query = QueryStringWooCommerceSl(builder, action, lic));
                using (var ms = new MemoryStream(Encoding.Unicode.GetBytes(responseStream)))
                {
                    DataContractJsonSerializer js = new DataContractJsonSerializer(typeof(CodeVersionResponseWooSl[]));
                    return (CodeVersionResponseWooSl[])js.ReadObject(ms);
                }
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                return null;
            }
        }

        public Guid GetCurrentGUID()
        {
            Guid uuid = Guid.NewGuid();

            ManagementClass mc = new ManagementClass("Win32_ComputerSystemProduct");
            ManagementObjectCollection moc = mc.GetInstances();

            foreach (ManagementObject mo in moc)
            {
                uuid = Guid.Parse(mo.Properties["UUID"].Value.ToString());
                break;
            }
            return uuid;
        }

        public bool IsLicenseValid(LicenseInfo License)
        {
            try
            {
                if (LicensesChanged)
                    LicensesChanged = false;
                if (License == null) return false;
                // Our own license
                if (FormatCheck.IsMatch(SecureStringHelper.ConvertToString(License.License)))
                {
                    // Check if already a check has been performed today
                    if (License.isValid && License.LastLicenseCheck.Date == DateTime.Now.Date)
                    {
                        return true;
                    }
                    // If not, do the check
                    else
                    {
                        string mes;
                        License.isValid = StatusLicenseWooSl(out mes, License);
                        logger.Info(string.Format(Strings.EventLicenseCheckMessageFormated, mes));
                        License.LastLicenseCheck = DateTime.Now;
                        return License.isValid;
                    }
                }
                // Envato license
                else if (FormatCheckEnvato.IsMatch(SecureStringHelper.ConvertToString(License.License)))
                {
                    string mes;
                    License.isValid = StatusLicenseEnvato(out mes, License);
                    License.LastLicenseCheck = DateTime.Now;
                    return License.isValid;
                }
                // Format is invalid
                else
                {
                    return false;
                }
            }
            catch (Exception exc)
            {
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
                return false;
            }
        }
        #endregion
    }
}
