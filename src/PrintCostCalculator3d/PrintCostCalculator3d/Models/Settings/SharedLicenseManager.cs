// Contains code from: https://stackoverflow.com/questions/10168240/encrypting-decrypting-a-string-in-c-sharp 

using AndreasReitberger.Core.Utilities;
using log4net;
using Newtonsoft.Json;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Dispatch;
using PrintCostCalculator3d.Models.Events;
using PrintCostCalculator3d.Models.WooCommerce;
using PrintCostCalculator3d.Resources.Localization;
using RestSharp;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using System.Linq;
#if NETFRAMEWORK
using System.Management;
#endif
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Xml.Serialization;
using Aes = System.Security.Cryptography.Aes;

namespace PrintCostCalculator3d.Models.Settings
{
    public class SharedLicenseManager : BaseModel
    {
        #region Variables
        public const string LicensesFileName = "Licenes";
        public const string LicensesExtension = "xml";

        public Regex FormatCheck = new("^AR-((\\w{8})-){2}(\\w{8})$");
        public Regex FormatCheckEnvato = new("^(\\w{8})-((\\w{4})-){3}(\\w{12})$", RegexOptions.IgnoreCase);

        static readonly ILog logger = LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);

        RestClient restClient;
        RestClient restClientEnvato;
        #endregion

        #region Properties
        // Collection with ID, Name, Username, Password
        ObservableCollection<LicenseInfo> _licenses = new();
        public ObservableCollection<LicenseInfo> Licenses
        {
            get => _licenses;
            set
            {
                if (_licenses == value) return;
                _licenses = value;
                if (Licenses != null)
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
            restClient = new RestClient($"https://{GlobalStaticConfiguration.LicenseUri}");
            restClientEnvato = new RestClient($"{GlobalStaticConfiguration.AuthorSalesEnpointUri}");
        }
        #endregion

        #region Events
        void Licenses_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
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

        // List with ID and Name
        public IEnumerable<LicenseInfo> LicenseInfoList => Licenses.Select(x => new LicenseInfo(x.ID));

        public LicenseInfo GetLicenseByID(Guid id) => Licenses?.FirstOrDefault(x => x?.ID == id);

        public bool HasValidLicense => !IsLoaded || Licenses.Count == 0 ? false : Licenses.Count == 1 && Licenses[0].IsLicenseActive;

        public bool IsOnline => LicenseServerIsAvailable();
        bool LicenseServerIsAvailable()
        {
            try
            {
                using (WebClient client = new())
                using (client.OpenRead(GlobalStaticConfiguration.LicenseUri))
                {
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }

        SecureString _masterPassword;

        public bool VerifyMasterPasword(SecureString license) => SecureStringHelper.ConvertToString(_masterPassword).Equals(SecureStringHelper.ConvertToString(license));

        public string GetLicensesFileName() => $"{LicensesFileName}.{LicensesExtension}";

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

        [Obsolete("Use LoadFromDatabase instead")]
        public bool Load(SecureString pasword)
        {
            try
            {
                byte[] xml = Array.Empty<byte>();
                byte[] cipherWithSaltAndIv = Array.Empty<byte>();

                // Decrypt file
                if (File.Exists(GetLicensesFilePath()))
                {
                    cipherWithSaltAndIv = File.ReadAllBytes(GetLicensesFilePath());
                    xml = Decrypt(cipherWithSaltAndIv, SecureStringHelper.ConvertToString(pasword));
                }

                // Save master pw for encryption
                SetMasterPassword(pasword);

                // Check if array is empty...
                if (xml?.Length > 0)
                {
                    try
                    {
                        DeserializeFromByteArray(xml);
                    }
                    catch (Exception)
                    {
                        /*
                        try
                        {
                            //logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
                            xml = Decrypt(cipherWithSaltAndIv, SecureStringHelper.ConvertToString(pasword));
                            DeserializeFromByteArray(xml);
                            Save();
                        }
                        catch(Exception)
                        {

                        }
                        */
                    }
                }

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
        public bool LoadFromDatabase()
        {
            try
            {
#if EncryptLicense
                StringEncryptionService encryptor = new();
                byte[] encryptedJsonObject = DatabaseHandler.Instance
                            .GetSettingsObject<byte[]>(ApplicationSettingsKey.Licenses);
                ObservableCollection <LicenseInfo> licenses = new(FromSerializeableList(JsonConvert
                    .DeserializeObject<List<LicenseInfoSerializable>>(encryptor.Decrypt(encryptedJsonObject, SecureStringHelper.ConvertToString(_masterPassword)))));
#else
                string jsonLicense = DatabaseHandler.Instance
                            .GetSettingsObject<string>(ApplicationSettingsKey.Licenses);

                ObservableCollection<LicenseInfo> licenses = new(FromSerializeableList(JsonConvert
                    .DeserializeObject<List<LicenseInfoSerializable>>(jsonLicense)));
#endif

                foreach (var license in licenses)
                {
                    AddLicense(license);
                }
                Licenses.CollectionChanged += Licenses_CollectionChanged;
                IsLoaded = true;
                return true;
            }
            catch (Exception exc)
            {
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
                return false;
            }
        }

        [Obsolete("Use the database instead of saving as a file")]
        void DeserializeFromByteArray(byte[] xml)
        {
            XmlSerializer xmlSerializer = new(typeof(List<LicenseInfoSerializable>));

            using MemoryStream memoryStream = new(xml);
            ((List<LicenseInfoSerializable>)xmlSerializer.Deserialize(memoryStream)).ForEach(license =>
                AddLicense(new LicenseInfo(license.ID, SecureStringHelper.ConvertToSecureString(license.License), license.isValid, license.LastLicenseCheck)));
        }

        [Obsolete("Use SaveToDatabase instead")]
        public void Save()
        {
            try
            {
                // Create the directory if it does not exist
                _ = Directory.CreateDirectory(SettingsManager.GetSettingsLocation());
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

        public void SaveToDatabase()
        {
            try
            {
#if EncryptLicense
                StringEncryptionService encryptor = new();
                byte[] encrpytedJsonString = encryptor.Encrypt(
                    JsonConvert.SerializeObject(ToSerializeableList(Licenses?.ToList())), SecureStringHelper.ConvertToString(_masterPassword));
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Licenses, encrpytedJsonString);
                var t = encryptor.Decrypt(encrpytedJsonString, SecureStringHelper.ConvertToString(_masterPassword));
#else
                string JsonString = JsonConvert.SerializeObject(ToSerializeableList(Licenses?.ToList()));
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Licenses, JsonString);
#endif
                logger.InfoFormat(Strings.EventLicenseSavedSuccessfullyAtFormated, "Database");
                LicensesChanged = false;
            }
            catch (Exception exc)
            {
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
            }
        }

        List<LicenseInfoSerializable> ToSerializeableList(List<LicenseInfo> licenses)
        {
            List<LicenseInfoSerializable> list = new();
            licenses?.ForEach(lic => list.Add(new LicenseInfoSerializable(lic.ID, SecureStringHelper.ConvertToString(lic.License), lic.IsLicenseActive, lic.LastLicenseCheck)));
            return list;
        }

        List<LicenseInfo> FromSerializeableList(List<LicenseInfoSerializable> licenses)
        {
            List<LicenseInfo> list = new();
            licenses?.ForEach(lic => list.Add(new LicenseInfo(lic.ID, SecureStringHelper.ConvertToSecureString(lic.License), lic.isValid, lic.LastLicenseCheck)));
            return list;
        }

        [Obsolete("Remove in .net7 version")]
        byte[] SerializeToByteArray()
        {
            // Convert CredentialInfo to CredentialInfoSerializable
            List<LicenseInfoSerializable> list = new();

            foreach (LicenseInfo info in Licenses)
            {
                list.Add(new LicenseInfoSerializable(info.ID, SecureStringHelper.ConvertToString(info.License), info.IsLicenseActive, info.LastLicenseCheck));
            }

            XmlSerializer xmlSerializer = new(typeof(List<LicenseInfoSerializable>));
            using MemoryStream memoryStream = new();
            using StreamWriter streamWriter = new(memoryStream, Encoding.UTF8);
            xmlSerializer.Serialize(streamWriter, list);
            return memoryStream.ToArray();
        }

        public void SetMasterPassword(SecureString masterPasword)
        {
            _masterPassword = masterPasword;
        }

        public void AddLicense(LicenseInfo license)
        {
            try
            {
                DispatchManager.UpdateUIThreadSave(() =>
                {
                    try
                    {
#if DEBUG
                        logger.InfoFormat(
                            Strings.EventLicenseDiagnosticsFormated, SecureStringHelper.ConvertToString(license.License),
                            license.ID,
                            $"Started to add new license to the applicaiton."
                            );
#endif
                        LicenseInfo lic = Licenses?.FirstOrDefault(l => l.ID == license.ID);
                        if (lic != null)
                        {

                            lic = license;
                        }
                        else
                        {
                            Licenses.Add(license);
                        }
                        SaveToDatabase();
#if DEBUG
                        logger.InfoFormat(
                            Strings.EventLicenseDiagnosticsFormated, SecureStringHelper.ConvertToString(license.License),
                            license.ID,
                            $"License added successfully to the application."
                            );
#else
                        logger.InfoFormat(Strings.EventLicenseAddFormated, license.ToString());
#endif
                    }
                    catch (Exception exc)
                    {
#if DEBUG
                        logger.InfoFormat(
                            Strings.EventLicenseDiagnosticsFormated, SecureStringHelper.ConvertToString(license.License),
                            license.ID,
                            $"Exception while saving license: {exc.Message}"
                            );
#else
                        logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
#endif
                    }
                });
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
                DispatchManager.UpdateUIThreadSave(() =>
                {
                    Licenses.Remove(license);
                    SaveToDatabase();
                    logger.InfoFormat(Strings.EventLicenseRemovedFormated, license.ToString());
                });
            }
            catch (Exception exc)
            {
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
            }
        }

        #region Encryption / Decryption

        const int keySize = 256;
        // NET7 only supports 128 bits as BlockSize
        const int keySize128 = 128;
        const int iterations = 100000;

        /*
        // Source: https://ianvink.wordpress.com/2022/12/03/a-straightforward-way-in-c-net-to-encrypt-and-decrypt-a-string-using-aes/
        static string EncryptString(string plaintext, string password)
        {
            // Convert the plaintext string to a byte array
            byte[] plaintextBytes = System.Text.Encoding.UTF8.GetBytes(plaintext);

            // Derive a new password using the PBKDF2 algorithm and a random salt
            Rfc2898DeriveBytes passwordBytes = new(password, 20);

            // Use the password to encrypt the plaintext
            Aes encryptor = Aes.Create();
            encryptor.Key = passwordBytes.GetBytes(32);
            encryptor.IV = passwordBytes.GetBytes(16);
            encryptor.Mode = CipherMode.CBC;
            encryptor.Padding = PaddingMode.PKCS7;
            using MemoryStream ms = new();
            using (CryptoStream cs = new(ms, encryptor.CreateEncryptor(), CryptoStreamMode.Write))
            {
                cs.Write(plaintextBytes, 0, plaintextBytes.Length);
            }
            return Convert.ToBase64String(ms.ToArray());
        }

        // Source: https://ianvink.wordpress.com/2022/12/03/a-straightforward-way-in-c-net-to-encrypt-and-decrypt-a-string-using-aes/
        static string DecryptString(string encrypted, string password)
        {
            // Convert the encrypted string to a byte array
            byte[] encryptedBytes = Convert.FromBase64String(encrypted);

            // Derive the password using the PBKDF2 algorithm
            Rfc2898DeriveBytes passwordBytes = new(password, 20);

            // Use the password to decrypt the encrypted string
            Aes encryptor = Aes.Create();
            encryptor.Key = passwordBytes.GetBytes(32);
            encryptor.IV = passwordBytes.GetBytes(16);
            encryptor.Mode = CipherMode.CBC;
            encryptor.Padding = PaddingMode.PKCS7;
            using MemoryStream ms = new();
            using (CryptoStream cs = new(ms, encryptor.CreateDecryptor(), CryptoStreamMode.Write))
            {
                cs.Write(encryptedBytes, 0, encryptedBytes.Length);
            }
            return System.Text.Encoding.UTF8.GetString(ms.ToArray());
        }
        */

        static string EncryptString(string text, string password)
        {
            byte[] textBytes = Encoding.UTF8.GetBytes(text);
            byte[] salt = Generate128BitsOfRandomEntropy();
            byte[] iv = Generate128BitsOfRandomEntropy();

            using Rfc2898DeriveBytes rfc2898DeriveBytes = new(password, salt, iterations);
            byte[] key = rfc2898DeriveBytes.GetBytes(keySize128 / 8); // 128 Bits / 8 Bits = 16 Bytes

            using var aes = Aes.Create();
            aes.BlockSize = keySize128;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;

            using ICryptoTransform encryptor = aes.CreateEncryptor(key, iv);
            using MemoryStream memoryStream = new();
            using CryptoStream cryptoStream = new(memoryStream, encryptor, CryptoStreamMode.Write);
            cryptoStream.Write(textBytes, 0, textBytes.Length);
            cryptoStream.FlushFinalBlock();

            byte[] cipher = salt;
            cipher = cipher.Concat(iv).ToArray();
            cipher = cipher.Concat(memoryStream.ToArray()).ToArray();

            memoryStream.Close();
            cryptoStream.Close();

            return Convert.ToBase64String(cipher);
        }

        static string DecryptString(string encryptedText, string password)
        {
            byte[] cipherWithSaltAndIv = Encoding.UTF8.GetBytes(encryptedText);
            byte[] salt = cipherWithSaltAndIv.Take(keySize128 / 8).ToArray(); // 128 bits / 8 bits = 16 bytes
            byte[] iv = cipherWithSaltAndIv.Skip(keySize128 / 8).Take(keySize128 / 8).ToArray(); // Skip 16 bytes, take 16 Bytes iv
            byte[] cipher = cipherWithSaltAndIv.Skip((keySize128 / 8) * 2).Take(cipherWithSaltAndIv.Length - ((keySize128 / 8) * 2)).ToArray(); // Skip 64 bytes, take cipher bytes (length - 64)

            using Rfc2898DeriveBytes rfc2898DeriveBytes = new(password, salt, iterations);
            byte[] key = rfc2898DeriveBytes.GetBytes(keySize128 / 8); // 128 Bits / 8 Bits = 16 Bytes

            using var aes = Aes.Create();
            aes.BlockSize = keySize128;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;

            using ICryptoTransform decryptor = aes.CreateDecryptor(key, iv);
            using MemoryStream memoryStream = new(cipher);
            using CryptoStream cryptoStream = new(memoryStream, decryptor, CryptoStreamMode.Read);
            byte[] text = new byte[cipher.Length];
            cryptoStream.Read(text, 0, text.Length);

            memoryStream.Close();
            cryptoStream.Close();

            return Convert.ToBase64String(text);
        }

#if NETFRAMEWORK
        static byte[] Encrypt(byte[] text, string password)
        {
            byte[] salt = Generate256BitsOfRandomEntropy();
            byte[] iv = Generate256BitsOfRandomEntropy();

            using Rfc2898DeriveBytes rfc2898DeriveBytes = new(password, salt, iterations);
            byte[] key = rfc2898DeriveBytes.GetBytes(keySize / 8); // 256 Bits / 8 Bits = 32 Bytes

            using RijndaelManaged rijndaelManaged = new();
            rijndaelManaged.BlockSize = 256;
            rijndaelManaged.Mode = CipherMode.CBC;
            rijndaelManaged.Padding = PaddingMode.PKCS7;

            using ICryptoTransform encryptor = rijndaelManaged.CreateEncryptor(key, iv);
            using MemoryStream memoryStream = new();
            using CryptoStream cryptoStream = new(memoryStream, encryptor, CryptoStreamMode.Write);
            cryptoStream.Write(text, 0, text.Length);
            cryptoStream.FlushFinalBlock();

            byte[] cipher = salt;
            cipher = cipher.Concat(iv).ToArray();
            cipher = cipher.Concat(memoryStream.ToArray()).ToArray();

            memoryStream.Close();
            cryptoStream.Close();

            return cipher;
        }

        static byte[] Decrypt(byte[] cipherWithSaltAndIv, string password)
        {
            byte[] salt = cipherWithSaltAndIv.Take(keySize / 8).ToArray(); // 256 bits / 8 bits = 32 bytes
            byte[] iv = cipherWithSaltAndIv.Skip(keySize / 8).Take(keySize / 8).ToArray(); // Skip 32 bytes, take 32 Bytes iv
            byte[] cipher = cipherWithSaltAndIv.Skip((keySize / 8) * 2).Take(cipherWithSaltAndIv.Length - ((keySize / 8) * 2)).ToArray(); // Skip 64 bytes, take cipher bytes (length - 64)

            using Rfc2898DeriveBytes rfc2898DeriveBytes = new(password, salt, iterations);
            byte[] key = rfc2898DeriveBytes.GetBytes(keySize / 8); // 256 Bits / 8 Bits = 32 Bytes

            using RijndaelManaged rijndaelManaged = new();
            rijndaelManaged.BlockSize = 256;
            rijndaelManaged.Mode = CipherMode.CBC;
            rijndaelManaged.Padding = PaddingMode.PKCS7;

            using ICryptoTransform decryptor = rijndaelManaged.CreateDecryptor(key, iv);
            using MemoryStream memoryStream = new(cipher);
            using CryptoStream cryptoStream = new(memoryStream, decryptor, CryptoStreamMode.Read);
            byte[] text = new byte[cipher.Length];
            cryptoStream.Read(text, 0, text.Length);

            memoryStream.Close();
            cryptoStream.Close();

            return text;
        }
#else
        static byte[] Encrypt(byte[] text, string password)
        {
            byte[] salt = Generate256BitsOfRandomEntropy();
            byte[] iv = Generate256BitsOfRandomEntropy();
            //byte[] iv = Generate128BitsOfRandomEntropy();

            using Rfc2898DeriveBytes rfc2898DeriveBytes = new(password, salt, iterations);
            byte[] key = rfc2898DeriveBytes.GetBytes(keySize / 8); // 256 Bits / 8 Bits = 32 Bytes

            //using RijndaelManaged aes = new();
            using var aes = Aes.Create();
            aes.BlockSize = 256;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;

            using ICryptoTransform encryptor = aes.CreateEncryptor(key, iv);
            using MemoryStream memoryStream = new();
            using CryptoStream cryptoStream = new(memoryStream, encryptor, CryptoStreamMode.Write);
            cryptoStream.Write(text, 0, text.Length);
            cryptoStream.FlushFinalBlock();

            byte[] cipher = salt;
            cipher = cipher.Concat(iv).ToArray();
            cipher = cipher.Concat(memoryStream.ToArray()).ToArray();

            memoryStream.Close();
            cryptoStream.Close();

            return cipher;
        }

        static byte[] Decrypt(byte[] cipherWithSaltAndIv, string password)
        {
            byte[] salt = cipherWithSaltAndIv.Take(keySize / 8).ToArray(); // 256 bits / 8 bits = 32 bytes
            byte[] iv = cipherWithSaltAndIv.Skip(keySize / 8).Take(keySize / 2 / 8).ToArray(); // Skip 32 bytes, take 32 Bytes iv
            byte[] cipher = cipherWithSaltAndIv.Skip((keySize / 8) * 2).Take(cipherWithSaltAndIv.Length - ((keySize / 8) * 2)).ToArray(); // Skip 64 bytes, take cipher bytes (length - 64)

            using Rfc2898DeriveBytes rfc2898DeriveBytes = new(password, salt, iterations);
            byte[] key = rfc2898DeriveBytes.GetBytes(keySize / 8); // 256 Bits / 8 Bits = 32 Bytes

            //using RijndaelManaged aes = new();
            using var aes = Aes.Create();
            aes.BlockSize = 256;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;

            using ICryptoTransform decryptor = aes.CreateDecryptor(key, iv);
            using MemoryStream memoryStream = new(cipher);
            using CryptoStream cryptoStream = new(memoryStream, decryptor, CryptoStreamMode.Read);
            byte[] text = new byte[cipher.Length];
            cryptoStream.Read(text, 0, text.Length);

            memoryStream.Close();
            cryptoStream.Close();

            return text;
        }
#endif

        static byte[] Generate256BitsOfRandomEntropy()
        {
            byte[] randomBytes = new byte[32]; // 32 * 8 = 256 Bits.

            using (RNGCryptoServiceProvider rngCryptoServiceProvider = new())
            {
                rngCryptoServiceProvider.GetBytes(randomBytes);
            }

            return randomBytes;
        }
        static byte[] Generate128BitsOfRandomEntropy()
        {
            byte[] randomBytes = new byte[16]; // 16 * 8 = 128 Bits.

            using (RNGCryptoServiceProvider rngCryptoServiceProvider = new())
            {
                rngCryptoServiceProvider.GetBytes(randomBytes);
            }

            return randomBytes;
        }
        #endregion

        #region Verify / Check
        public bool VerifyLicenseFormat(string PurchaseCode)
        {
            return PurchaseCode.Length == 0 ? false : Regex.IsMatch(PurchaseCode, "^AR-((\\w{8})-){2}(\\w{8})$", RegexOptions.IgnoreCase);
        }

        public async Task<Tuple<bool, string>> StatusLicenseEnvatoAsync(LicenseInfo license)
        {
            /*
            UriBuilder builder = new(GlobalStaticConfiguration.AuthorSalesEnpointUri);
            WebClient syncClient = new();
            syncClient.Headers.Add("Authorization", $"Bearer {GlobalStaticConfiguration.AccessToken}");
            syncClient.Headers.Add("User-Agent", "A software tool to calculate prices for 3D Prints.");

            ServicePointManager.Expect100Continue = true;
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            */
            try
            {
                UriBuilder builder = new(GlobalStaticConfiguration.AuthorSalesEnpointUri);
                string command = QueryString(builder, SecureStringHelper.ConvertToString(license.License), true);
#if DEBUG
                logger.InfoFormat(
                    Strings.EventLicenseDiagnosticsFormated, SecureStringHelper.ConvertToString(license.License),
                    license.ID,
                    $"Query license state from Envato: uri = '{builder.Uri}', command = '{command}'."
                    );
#endif

                string jsonResult = await BaseEnvatoRestApiCallAsync(command, Method.Get, new(10000));

#if DEBUG
                logger.InfoFormat(
                    Strings.EventLicenseDiagnosticsFormated, SecureStringHelper.ConvertToString(license.License),
                    license.ID,
                    $"JSON result received from Envato verification: json = '{jsonResult}'."
                    );
#endif

                VerifyPurchaseCodeRespone result = JsonConvert.DeserializeObject<VerifyPurchaseCodeRespone>(jsonResult);

                //GET DATA FROM PURCHASE CODE
                /*
                string data = QueryString(builder, SecureStringHelper.ConvertToString(License.License));
                string responseStream = syncClient.DownloadString(data);

                DataContractJsonSerializer js = new(typeof(VerifyPurchaseCodeRespone));
                MemoryStream ms = new(Encoding.ASCII.GetBytes(responseStream));

                VerifyPurchaseCodeRespone ar = (VerifyPurchaseCodeRespone)js.ReadObject(ms);
                */

#if DEBUG
                logger.InfoFormat(
                    Strings.EventLicenseDiagnosticsFormated, SecureStringHelper.ConvertToString(license.License),
                    license.ID,
                    $"Verification result received from Envato: => {result}"
                    );
#endif

                //CHECK IF TE ITEM ID IS THE SAME AS SET FOR THIS TOOL
                if (result?.Item?.Id == GlobalStaticConfiguration.ItemId)
                {
                    license.IsLicenseActive = true;
                    //resultMessage = "License is valid!";
                    return new(true, "License is valid!");
                }
                else
                {
                    return new(false, "License is valid, but for a diffrent item");
                }
            }
            catch (Exception exc)
            {
#if DEBUG
                logger.InfoFormat(
                    Strings.EventLicenseDiagnosticsFormated, SecureStringHelper.ConvertToString(license.License),
                    license.ID,
                    $"Failed to verify license from Envato."
                    );
#else
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
#endif
                return new(false, exc.Message);
            }
        }

        public async Task<Tuple<bool, string>> ActivateLicenseWooSlAsync(LicenseInfo license)
        {
            if (!VerifyLicenseFormat(SecureStringHelper.ConvertToString(license.License)))
            {
                throw new Exception("The license key format of \"" + SecureStringHelper.ConvertToString(license.License) + "\" is invalid!");
            }

#if DEBUG
            logger.InfoFormat(
                Strings.EventLicenseDiagnosticsFormated, SecureStringHelper.ConvertToString(license.License),
                license.ID,
                $"Start to activate license with the license server '{GlobalStaticConfiguration.LicenseUri}'."
                );
#endif

            ActivationResponseWooSl[] ar = await ResponseWooSlAsync(WooCommerceSoftwareLicenseAction.Activate, license);
            try
            {
#if DEBUG
                logger.InfoFormat(
                    Strings.EventLicenseDiagnosticsFormated, SecureStringHelper.ConvertToString(license.License),
                    license.ID,
                    $"Response received from license server: {ar}"
                    );
#endif
                if (ar == null)
                {
#if DEBUG
                    logger.InfoFormat(
                        Strings.EventLicenseDiagnosticsFormated, SecureStringHelper.ConvertToString(license.License),
                        license.ID,
                        $"License server response was null, meaining no internet connection was avilable."
                        );
#endif
                    return new(false, "No internet connection available...");
                }
                else
                {
#if DEBUG
                    logger.InfoFormat(
                        Strings.EventLicenseDiagnosticsFormated, SecureStringHelper.ConvertToString(license.License),
                        license.ID,
                        $"License server response was valid: result = '{ar[0].Status}' / message = '{ar[0].ErrorMessage}'"
                        );
#endif
                    if (ar[0].Status == "success" && (ar[0].ErrorCode == "s100" || ar[0].ErrorCode == "s101"))
                    {
                        //license is activated.
                        return new(true, ar[0].ErrorMessage);
                    }
                    else
                    {
                        //could not activate the license.
                        return new(false, ar[0].ErrorMessage);
                    }
                }
            }
            catch (Exception ex)
            {
#if DEBUG
                logger.InfoFormat(
                    Strings.EventLicenseDiagnosticsFormated, SecureStringHelper.ConvertToString(license.License),
                    license.ID,
                    $"Exception while activating the license: {ex.Message}."
                    );
#endif
                return new(false, ex.Message);
            }

        }
        /// <summary>
        /// Deactivates the license woo sl.
        /// </summary>
        /// <param name="resultMessage">The result message.</param>
        /// <returns></returns>
        public async Task<Tuple<bool, string>> DeactivateLicenseWooSlAsync(LicenseInfo lic)
        {
            ActivationResponseWooSl[] ar = await ResponseWooSlAsync(WooCommerceSoftwareLicenseAction.Deactivate, lic);
            try
            {
                if (ar == null)
                {
                    return new(false, "No internet connection available...");
                }
                if (ar[0].Status == "success" && (ar[0].ErrorCode == "s201"))
                {
                    //license is activated.
                    return new(true, ar[0].ErrorMessage);
                }
                else
                {
                    //could not activate the license.
                    return new(false, ar[0].ErrorMessage);
                }
            }
            catch (Exception ex)
            {
                return new(false, ex.Message);
            }

        }
        /// <summary>
        /// Statuses the license woo sl.
        /// </summary>
        /// <param name="resultMessage">The result message.</param>
        /// <returns></returns>
        public async Task<Tuple<bool, string>> StatusLicenseWooSlAsync(LicenseInfo lic)
        {
            ActivationResponseWooSl[] ar = await ResponseWooSlAsync(WooCommerceSoftwareLicenseAction.StatusCheck, lic);
            try
            {
                if (ar == null)
                {
                    DateTime dt = DateTime.Now.AddDays(-5);
                    if (lic.LastLicenseCheck != null && lic.LastLicenseCheck > dt)
                    {
                        return new(true, "No internet connection available, however the date of the last check is valid");
                    }
                    else
                    {
                        return new(false, "No internet connection available and the date of the last check is invalid. Connect to the internet to recheck your licence!");
                    }
                }
                if (ar[0].Status == "success" && (ar[0].ErrorCode == "s205" || ar[0].ErrorCode == "s215"))
                {
                    return new(true, $"{ar[0].ErrorCode}|{ar[0].ErrorMessage}");
                }
                else
                {
                    //could not activate the license.
                    return new(false, $"{ar[0].ErrorCode}|{ar[0].ErrorMessage}");
                }
            }
            catch (Exception exc)
            {
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
                return new(false, exc.Message);
            }

        }
        /// <summary>
        /// Checks the plugin update license woo sl.
        /// </summary>
        /// <param name="resultMessage">The result message.</param>
        /// <returns></returns>
        public async Task<Tuple<bool, string>> CheckPluginUpdateLicenseWooSlAsync(LicenseInfo lic)
        {
            ActivationResponseWooSl[] ar = await ResponseWooSlAsync(WooCommerceSoftwareLicenseAction.PluginUpdate, lic);
            try
            {
                if (ar == null)
                {
                    return new(false, "No internet connection available...");
                }
                if (ar[0].Status == "success" && (ar[0].ErrorCode == "s205"))
                {
                    //license is activated.
                    return new(true, ar[0].ErrorMessage);
                }
                else
                {
                    //could not activate the license.
                    return new(false, ar[0].ErrorMessage);
                }
            }
            catch (Exception ex)
            {
                return new(false, ex.Message);
            }

        }
        /// <summary>
        /// Checks the theme update license woo sl.
        /// </summary>
        /// <param name="resultMessage">The result message.</param>
        /// <returns></returns>
        public async Task<Tuple<bool, string>> CheckThemeUpdateLicenseWooSlAsync(LicenseInfo lic)
        {
            ActivationResponseWooSl[] ar = await ResponseWooSlAsync(WooCommerceSoftwareLicenseAction.ThemeUpdate, lic);
            try
            {
                if (ar == null)
                {
                    return new(false, "No internet connection available...");
                }
                if (ar[0].Status == "success" && (ar[0].ErrorCode == "s205"))
                {
                    //license is activated.
                    return new(true, ar[0].ErrorMessage);
                }
                else
                {
                    //could not activate the license.
                    return new(false, ar[0].ErrorMessage);
                }
            }
            catch (Exception ex)
            {
                return new(false, ex.Message);
            }

        }

        /// <summary>
        /// Gets the code version license woo sl.
        /// </summary>
        /// <param name="resultMessage">The result message.</param>
        /// <returns></returns>
        public async Task<Tuple<string, string>> GetCodeVersionLicenseWooSlAsync(LicenseInfo lic)
        {
            CodeVersionResponseWooSl[] ar = await CodeVersionWooSlAsync(WooCommerceSoftwareLicenseAction.CodeVersion, lic);
            try
            {
                if (ar == null)
                {
                    return new("NO_CONNECTION", "No internet connection available...");
                }
                if (ar[0].Status == "success" && (ar[0].ErrorCode == "s403"))
                {
                    //license is activated.
                    return new(ar[0].VersionMessage.Version, "Version fetched successfully!");
                }
                else
                {
                    //could not activate the license.
                    return new("", "Error while getting the version");
                }
            }
            catch (Exception ex)
            {
                return new("", ex.Message);
            }

        }
        public async Task<Tuple<string, string>> GetCodeVersionWooSlAsync()
        {
            CodeVersionResponseWooSl[] ar = await CodeVersionWooSlAsync(WooCommerceSoftwareLicenseAction.CodeVersion);
            try
            {
                if (ar == null)
                {
                    return new("NO_CONNECTION", "No internet connection available...");
                }
                if (ar[0].Status == "success" && (ar[0].ErrorCode == "s403"))
                {
                    //license is activated.
                    return new(ar[0].VersionMessage.Version, "Version fetched successfully!");
                }
                else
                {
                    //could not activate the license.
                    return new("", "Error while getting the version");
                }
            }
            catch (Exception ex)
            {
                return new("", ex.Message);
            }

        }
        /// <summary>
        /// Deletes the key license woo sl.
        /// </summary>
        /// <param name="resultMessage">The result message.</param>
        /// <returns></returns>
        public async Task<Tuple<bool, string>> DeleteKeyLicenseWooSlAsync(LicenseInfo lic)
        {
            ActivationResponseWooSl[] ar = await ResponseWooSlAsync(WooCommerceSoftwareLicenseAction.DeleteKey, lic);
            try
            {
                if (ar[0].Status == "success" && (ar[0].ErrorCode == "s205"))
                {
                    RemoveLicense(lic);
                    SaveToDatabase();
                    return new(true, ar[0].ErrorMessage);
                }
                else
                {
                    return new(false, ar[0].ErrorMessage);
                }
            }
            catch (Exception ex)
            {
                return new(false, ex.Message);
            }

        }
        #endregion

        #region Private
        async Task<string> BaseRestApiCallAsync(
            string command,
            Method method = Method.Get,
            Dictionary<string, string> parameters = null,
            CancellationTokenSource cts = default
            )
        {
            string result = string.Empty;
            if (cts == default)
            {
                cts = new(10000);
            }

            RestRequest request = new(command, method);
            request.RequestFormat = DataFormat.Json;
            if (parameters?.Count > 0)
            {
                foreach (var pair in parameters) {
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

        async Task<string> BaseEnvatoRestApiCallAsync(string command, Method method = Method.Get, CancellationTokenSource cts = default)
        {
            string result = string.Empty;
            if (cts == default)
            {
                cts = new(10000);
            }

            RestRequest request = new(command, method);
            request.RequestFormat = RestSharp.DataFormat.Json;

            ServicePointManager.Expect100Continue = true;
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;

            request.AddHeader("Authorization", $"Bearer {GlobalStaticConfiguration.AccessToken}");
            //request.AddHeader("User-Agent", "A software tool to calculate prices for 3D Prints.");

            Uri fullUri = restClientEnvato.BuildUri(request);

            RestResponse respone = await restClientEnvato.ExecuteAsync(request, cts.Token).ConfigureAwait(false);
            if (respone.StatusCode == HttpStatusCode.OK && respone.ResponseStatus == ResponseStatus.Completed)
            {
                result = respone.Content;
            }
            return result;
        }

        static string QueryStringWooCommerceSl(UriBuilder builder, WooCommerceSoftwareLicenseAction action, LicenseInfo lic = null, string version = "", bool exludeBaseUri = false)
        {
            var query = HttpUtility.ParseQueryString(builder.Query);
            query["woo_sl_action"] = action.Value;
            if (lic != null)
                query["licence_key"] = SecureStringHelper.ConvertToString(lic.License);
            query["product_unique_id"] = GlobalStaticConfiguration.LicenseProductName;
            if (action == WooCommerceSoftwareLicenseAction.PluginUpdate || action == WooCommerceSoftwareLicenseAction.ThemeUpdate)
                query["version"] = version;
            if (lic != null && action != WooCommerceSoftwareLicenseAction.DeleteKey)
                query["domain"] = lic.ID.ToString();
            builder.Query = query.ToString();

            if (exludeBaseUri)
                return builder.Query;
            else
                return builder.ToString();
        }
        static string QueryString(UriBuilder builder, string PurchaseCode, bool exludeBaseUri = false)
        {
            //build the query string.
            NameValueCollection query = HttpUtility.ParseQueryString(builder.Query);
            query["code"] = PurchaseCode;
            builder.Query = query.ToString();

            if (exludeBaseUri)
                return builder.Query;
            else
                return builder.ToString();
        }
        async Task<ActivationResponseWooSl[]> ResponseWooSlAsync(WooCommerceSoftwareLicenseAction action, LicenseInfo license)
        {
            try
            {
                UriBuilder builder = new(GlobalStaticConfiguration.LicenseUri);
                string command = string.Empty; //QueryStringWooCommerceSl(builder, action, license, "", true);

#if DEBUG
                logger.InfoFormat(
                    Strings.EventLicenseDiagnosticsFormated, SecureStringHelper.ConvertToString(license.License),
                    license.ID,
                    $"WooCommerce: Query action = '{action.Value}', uri = '{builder.Uri}', command = '{command}' ."
                    );
#endif
                /*
                 query["woo_sl_action"] = action.Value;
                if (lic != null)
                    query["licence_key"] = SecureStringHelper.ConvertToString(lic.License);
                query["product_unique_id"] = GlobalStaticConfiguration.LicenseProductName;
                if (action == WooCommerceSoftwareLicenseAction.PluginUpdate || action == WooCommerceSoftwareLicenseAction.ThemeUpdate)
                    query["version"] = version;
                if (lic != null && action != WooCommerceSoftwareLicenseAction.DeleteKey)
                    query["domain"] = lic.ID.ToString();
                 */
                Dictionary<string, string> parameters = new() {
                    { "woo_sl_action", action.Value },
                    { "product_unique_id", GlobalStaticConfiguration.LicenseProductName },
                    { "licence_key", SecureStringHelper.ConvertToString(license.License) },
                };  
                if(action != WooCommerceSoftwareLicenseAction.DeleteKey) {
                    parameters.Add("domain", license.ID.ToString());
                }
                string jsonResult = await BaseRestApiCallAsync(command, Method.Get, parameters, new(10000));

#if DEBUG
                logger.InfoFormat(
                    Strings.EventLicenseDiagnosticsFormated, SecureStringHelper.ConvertToString(license.License),
                    license.ID,
                    $"WooCommerce: Json result received: json = {jsonResult}."
                    );
#endif

                ActivationResponseWooSl[] result = JsonConvert.DeserializeObject<ActivationResponseWooSl[]>(jsonResult);
                return result;
                /*
                WebClient syncClient = new();
                ServicePointManager.Expect100Continue = true;
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
                string query;
            
                string responseStream = syncClient.DownloadString(query = QueryStringWooCommerceSl(builder, action, lic));
                using MemoryStream ms = new(Encoding.Unicode.GetBytes(responseStream));
                DataContractJsonSerializer js = new(typeof(ActivationResponseWooSl[]));
                return (ActivationResponseWooSl[])js.ReadObject(ms);
                */
            }
            catch (Exception exc)
            {
#if DEBUG
                logger.InfoFormat(
                    Strings.EventLicenseDiagnosticsFormated, SecureStringHelper.ConvertToString(license.License),
                    license.ID,
                    $"Exception while quering WooCommerce: {exc.Message}."
                    );
#else
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
#endif
                return null;
            }
        }
        /// <summary>
        /// Codes the version woo sl.
        /// </summary>
        /// <param name="action">The action.</param>
        /// <returns></returns>
        async Task<CodeVersionResponseWooSl[]> CodeVersionWooSlAsync(WooCommerceSoftwareLicenseAction action, LicenseInfo license = null)
        {
            /*
            UriBuilder builder = new(GlobalStaticConfiguration.LicenseUri);
            WebClient syncClient = new();
            ServicePointManager.Expect100Continue = true;
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            */
            try
            {
                UriBuilder builder = new(GlobalStaticConfiguration.LicenseUri);
                string command = QueryStringWooCommerceSl(builder, action, license, "", true);
                string jsonResult = await BaseRestApiCallAsync(command, Method.Get, new(10000));
                //CodeVersionResponseWooSl resultTest = JsonConvert.DeserializeObject<CodeVersionResponseWooSl>(jsonResult);
                CodeVersionResponseWooSl[] result = JsonConvert.DeserializeObject<CodeVersionResponseWooSl[]>(jsonResult);
                return result;
                /*
                string query;
                string responseStream = syncClient.DownloadString(query = QueryStringWooCommerceSl(builder, action, lic));
                using MemoryStream ms = new(Encoding.Unicode.GetBytes(responseStream));
                DataContractJsonSerializer js = new(typeof(CodeVersionResponseWooSl[]));
                return (CodeVersionResponseWooSl[])js.ReadObject(ms);
                */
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
#if NETFRAMEWORK
            /**/
            ManagementClass mc = new("Win32_ComputerSystemProduct");
            ManagementObjectCollection moc = mc.GetInstances();

            foreach (ManagementObject mo in moc)
            {
                uuid = Guid.Parse(mo.Properties["UUID"].Value.ToString());
                break;
            }
#else

            string? AssemblyID = Assembly.GetEntryAssembly()?.GetCustomAttribute<GuidAttribute>()?.Value;
            _ = Guid.TryParse(AssemblyID, out uuid);
#endif
            return uuid;

        }

        public async Task<bool> IsLicenseValidAsync(LicenseInfo License)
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
                    if (License.IsLicenseActive && License.LastLicenseCheck.Date == DateTime.Now.Date)
                    {
                        return true;
                    }
                    // If not, do the check
                    else
                    {
                        Tuple<bool, string> result = await StatusLicenseWooSlAsync(License);
                        /*
                        if(result?.Item2?.Split('|')?.FirstOrDefault() == "e204")
                        {
                            // If it is a multi-license, check first if a activation is still free.
                            result = await ActivateLicenseWooSlAsync(License);
                            result = await StatusLicenseWooSlAsync(License);
                        }
                        */
                        License.IsLicenseActive = result.Item1;
                        logger.Info(string.Format(Strings.EventLicenseCheckMessageFormated, result.Item2));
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
