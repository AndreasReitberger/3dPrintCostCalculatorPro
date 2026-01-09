using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Resources.Localization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

namespace PrintCostCalculator3d.Models.Database
{
    public partial class DatabaseHandler
    {
        #region Methods

        #region Public

        #region File paths
        static string GetIsPortableFilePath(DatabaseKind kind) => Path.Combine(SettingsManager.GetApplicationLocation(), GetIsPortableFileName(kind));

        public static string GetDatabaseFilePath(DatabaseKind kind) => Path.Combine(GetDatabaseLocation(kind), GetDatabaseFileName(kind));

        public static string GetCustomSettingsLocation() => Properties.Settings.Default.Database_CustomDatabaseLocation;

        #endregion

        #region Database File Storage
        public static string GetDefaultDatabaseLocation()
        {
            try
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    SettingsManager.GetApplicationName(), GlobalStaticConfiguration.Database_FolderName);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
                return string.Empty;
            }
        }

        public static string GetPortableSettingsLocation()
        {
            return Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? throw new InvalidOperationException(), GlobalStaticConfiguration.Database_FolderName);
        }

        public static string GetDatabaseFileName(DatabaseKind kind)
        {
            try
            {
                //string fileName = $"Data.{GlobalStaticConfiguration.Database_FileExtension}";
                string fileName = kind switch
                {
                    DatabaseKind.Settings => $"{GlobalStaticConfiguration.Database_SettingsStorageFile}.{GlobalStaticConfiguration.Database_FileExtension}",
                    DatabaseKind.Presets => $"{GlobalStaticConfiguration.Database_SettingsPresetsFile}.{GlobalStaticConfiguration.Database_FileExtension}",
                    _ => $"{GlobalStaticConfiguration.Database_DataStorageFile}.{GlobalStaticConfiguration.Database_FileExtension}",
                };
                return fileName;
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
                return string.Empty;
            }
        }

        public static string GetIsPortableFileName(DatabaseKind kind)
        {
            try
            {
                string fileName = kind switch
                {
                    DatabaseKind.Settings => $"{GlobalStaticConfiguration.Database_SettingsStorageFile}.portable.{GlobalStaticConfiguration.Database_FileExtension}",
                    DatabaseKind.Presets => $"{GlobalStaticConfiguration.Database_SettingsPresetsFile}.portable.{GlobalStaticConfiguration.Database_FileExtension}",
                    _ => $"{GlobalStaticConfiguration.Database_DataStorageFile}.portable.{GlobalStaticConfiguration.Database_FileExtension}",
                };
                return fileName;
                //return $"{(kind == DatabaseKind.Data ? GlobalStaticConfiguration.Database_DataStorageFile : GlobalStaticConfiguration.Database_SettingsStorageFile)}.portable.{GlobalStaticConfiguration.Database_FileExtension}"; ;
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
                return string.Empty;
            }
        }

        public static bool GetIsPortable(DatabaseKind kind) => File.Exists(GetIsPortableFilePath(kind));

        public static string GetDatabaseLocation(DatabaseKind kind) => GetIsPortable(kind) ? GetPortableSettingsLocation() : GetDatabaseLocationNotPortable();

        public static string GetDatabaseLocationNotPortable()
        {
            string settingsLocation = GetCustomSettingsLocation();

            if (!string.IsNullOrEmpty(settingsLocation) && Directory.Exists(settingsLocation))
                return settingsLocation;

            return GetDefaultDatabaseLocation();
        }

        public static Task MoveDatabaseAsync(string sourceLocation, string targedLocation, bool overwrite, string[] filesTargedLocation)
        {
            return Task.Run(() => MoveDatabase(sourceLocation, targedLocation, overwrite, filesTargedLocation));
        }

        static void MoveDatabase(string sourceLocation, string targedLocation, bool overwrite, string[]? filesTargedLocation = null)
        {
            if (!Directory.Exists(sourceLocation)) return;
            string[] sourceFiles = Directory.GetFiles(sourceLocation);
            // Create the dircetory and copy the files to the new location
            _ = Directory.CreateDirectory(targedLocation);
            foreach (string file in sourceFiles)
            {
                // Skip if file exists and user don't want to overwrite it
                if (!overwrite && (filesTargedLocation ?? throw new ArgumentNullException(nameof(filesTargedLocation))).Any(x => Path.GetFileName(x) == Path.GetFileName(file)))
                {
                    continue;
                }
                File.Copy(file, Path.Combine(targedLocation, Path.GetFileName(file)), overwrite);
            }

            // Delete the old files
            foreach (string file in sourceFiles)
            {
                // Try to delete the file
                try { File.Delete(file); }
                catch (Exception)
                { continue; }
            }

            // Delete the folder, if it is not the default settings locations and does not contain any files or directories
            if (sourceLocation != GetDefaultDatabaseLocation() && Directory.GetFiles(sourceLocation).Length == 0 && Directory.GetDirectories(sourceLocation).Length == 0)
            {
                Directory.Delete(sourceLocation);
            }
        }

        public static Task MakePortableAsync(DatabaseKind kind, bool isPortable, bool overwrite)
        {
            return Task.Run(() => MakePortable(kind, isPortable, overwrite));
        }

        public static void MakePortable(DatabaseKind kind, bool isPortable, bool overwrite)
        {
            if (isPortable)
            {
                MoveDatabase(GetDatabaseLocationNotPortable(), GetPortableSettingsLocation(), overwrite);

                // After moving the files, set the indicator that the settings are now portable
                File.Create(GetIsPortableFilePath(kind));
            }
            else
            {
                MoveDatabase(GetPortableSettingsLocation(), GetDatabaseLocationNotPortable(), overwrite);

                // Remove the indicator after moving the files...
                try { File.Delete(GetIsPortableFilePath(kind)); } catch (Exception) { }
            }
        }

        /*
        static void InitDefault()
        {
            // Init new Settings with default data
            //Reset();
            Task.Run(async() => await TryClearAllTableAsync());
        }

        public static void Reset()
        {
            InitDefault();
            SettingsManager.ForceRestart = true;
        }
        */
        #endregion

        #endregion

        #endregion
    }
}