using AndreasReitberger.Core.Utilities;
using AndreasReitberger.Print3d.SQLite.Interfaces;
using AndreasReitberger.Print3d.SQLite.MaterialAdditions;
using AndreasReitberger.Print3d.SQLite.PrinterAdditions;
using log4net;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Presets;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Resources.Localization;
using SQLite;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

namespace PrintCostCalculator3d.Models.Database
{
    public partial class DatabasePresetsHandler : BaseModel, IDatabaseHandler
    {
        #region Logger
        static readonly ILog logger = LogManager.GetLogger(typeof(DatabasePresetsHandler));
        #endregion

        #region Instance
        static DatabasePresetsHandler? _instance = null;
        static readonly object Lock = new();
        public static DatabasePresetsHandler Instance
        {
            get
            {
                lock (Lock)
                {
                    _instance ??= new DatabasePresetsHandler();
                }
                return _instance;
            }
            set
            {
                if (_instance == value) return;
                lock (Lock)
                {
                    _instance = value;
                }
            }
        }
        #endregion

        #region Properties
        bool _isInitialized = false;
        public bool IsInitialized
        {
            get => _isInitialized;
            private set
            {
                if (_isInitialized == value) return;
                _isInitialized = value;
                OnPropertyChanged();
            }
        }

        string _databasePath = "";
        public string DatabasePath
        {
            get => _databasePath;
            private set
            {
                if (_databasePath == value) return;
                _databasePath = value;
                OnPropertyChanged();
            }
        }

        SQLiteConnection? _database;
        public SQLiteConnection Database
        {
            get => _database ?? throw new InvalidOperationException("The presets database connection has not been initialized.");
            private set
            {
                if (_database == value) return;
                _database = value;
                OnPropertyChanged();
            }
        }

        SQLiteAsyncConnection? _databaseAsync;
        public SQLiteAsyncConnection DatabaseAsync
        {
            get => _databaseAsync ?? throw new InvalidOperationException("The async presets database connection has not been initialized.");
            private set
            {
                if (_databaseAsync == value) return;
                _databaseAsync = value;
                OnPropertyChanged();
            }
        }

        List<Action> _delegates = [];
        public List<Action> Delegates
        {
            get => _delegates;
            private set
            {
                if (_delegates == value) return;
                _delegates = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Constructor
        public DatabasePresetsHandler() { }
        public DatabasePresetsHandler(string databasePath, bool updateInstance = true)
        {
            Connect(databasePath);
            InitTables();
            IsInitialized = true;
            if (updateInstance) Instance = this;
        }
        #endregion

        #region Methods

        #region Public

        #region Init
        private static readonly Type[] DefaultTables =
        [
            typeof(Manufacturer), typeof(Printer3d), typeof(Printer3dAttribute), typeof(Printer3dSlicerConfig),
            typeof(Maintenance3d), typeof(Sparepart), typeof(HourlyMachineRate), typeof(Material3dColor),
            typeof(Material3dType), typeof(Material3dAttribute), typeof(Material3dProcedureAttribute), typeof(Material3d)
        ];

        public void InitTables() => CoreDatabaseMigration.Initialize(Database, DefaultTables, Passphrase.Length > 0);

        public Task InitTablesAsync() => Task.Run(InitTables);

        readonly System.Threading.SemaphoreSlim _syncLock = new(1, 1);
        long? _syncedVersion;

        /// <summary>
        /// Updates the presets with the published catalog. Needs no login.
        /// Offline, the last download or the catalog shipped with the app is used.
        /// </summary>
        /// <param name="force">Checks online again, even if this was already done since the app was started</param>
        public async Task SyncPresetsAsync(bool force = false)
        {
            await _syncLock.WaitAsync();
            try
            {
                try
                {
                    await PresetCatalogService.Instance.RefreshAsync(force);
                }
                catch (Exception exc)
                {
                    // Not reachable, the local catalog is still usable
                    LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                    EventManager.Instance.LogError(exc);
                }
                PresetCatalog catalog = PresetCatalogService.Instance.Current;
                if (ReferenceEquals(catalog, PresetCatalog.Empty) || (!force && _syncedVersion == catalog.Version)) return;

                await DatabaseAsync.RunInTransactionAsync(database =>
                    PresetStore.Replace(database, catalog, GlobalStaticConfiguration.DefaultMaterialTypes));
                _syncedVersion = catalog.Version;
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            finally
            {
                _syncLock.Release();
            }
        }
        #endregion

        #region Delegates
        public async Task UpdateAllDelegatesAsync()
        {
            //var actions = Delegates.Select(task => new Task(task));
            List<Task> tasks = new(Delegates.Select(task => new Task(task)));
            await Task.WhenAll(tasks);
        }
        #endregion

        #region File paths
        static string GetIsPortableFilePath(DatabaseKind kind)
        {
            return Path.Combine(SettingsManager.GetApplicationLocation(), GetIsPortableFileName(kind));
        }

        public static string GetDatabaseFilePath(DatabaseKind kind)
        {
            return Path.Combine(GetDatabaseLocation(kind), GetDatabaseFileName(kind));
        }

        public static string GetCustomSettingsLocation()
        {
            return Properties.Settings.Default.Database_CustomDatabaseLocation;
        }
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

        public static bool GetIsPortable(DatabaseKind kind)
        {
            return File.Exists(GetIsPortableFilePath(kind));
        }

        public static string GetDatabaseLocation(DatabaseKind kind)
        {
            return GetIsPortable(kind) ? GetPortableSettingsLocation() : GetDatabaseLocationNotPortable();
        }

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
                File.Delete(file);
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
                File.Delete(GetIsPortableFilePath(kind));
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

        #region Database
        private void Connect(string databasePath, string? passphrase = null)
        {
            DatabasePath = databasePath;
            Passphrase = passphrase ?? string.Empty;
            var connection = new SQLiteConnectionString(databasePath, true, key: string.IsNullOrEmpty(passphrase) ? null : passphrase);
            Database = new SQLiteConnection(connection);
            DatabaseAsync = new SQLiteAsyncConnection(connection);
        }

        public string Passphrase { get; private set; } = string.Empty;

        public void InitDatabase(string databasePath, string? passphrase = null)
        {
            Connect(databasePath, passphrase);
            InitTables();
            IsInitialized = true;
            Instance = this;
        }

        public async Task InitDatabaseAsync(string databasePath, string? passphrase = null)
        {
            Connect(databasePath, passphrase);
            await InitTablesAsync();
            IsInitialized = true;
            Instance = this;
        }

        public void OpenDatabase(string? databasePath = null)
        {
            if (!string.IsNullOrEmpty(databasePath))
                DatabasePath = databasePath;
            Connect(databasePath ?? DatabasePath, Passphrase);
            InitTables();
        }

        public async Task CloseDatabaseAsync()
        {
            Database.Close();
            await DatabaseAsync.CloseAsync();
        }

        public List<TableMapping> GetTableMappings(string databasePath = "")
        {
            if (DatabaseAsync == null && !string.IsNullOrWhiteSpace(databasePath))
            {
                InitDatabase(databasePath);
            }
            return [.. DatabaseAsync.TableMappings];
        }

        public async Task RebuildAllTableAsync()
        {
            await InitTablesAsync();
        }

        public async Task DropAllTableAsync()
        {
            foreach (TableMapping mapping in DatabaseAsync.TableMappings)
            {
                await DatabaseAsync.DropTableAsync(mapping);
            }
        }

        public async Task TryDropAllTableAsync()
        {
            foreach (TableMapping mapping in DatabaseAsync.TableMappings)
            {
                try
                {
                    await DatabaseAsync.DropTableAsync(mapping);
                }
                catch (Exception)
                {
                    continue;
                }
            }
        }

        public async Task<bool> TryDropTableAsync(TableMapping mapping)
        {
            try
            {
                int result = await DatabaseAsync.DropTableAsync(mapping);
                return result > 0;
            }
            catch (Exception)
            {
                return false;
            }

        }

        public async Task ClearAllTableAsync()
        {
            foreach (TableMapping mapping in DatabaseAsync.TableMappings)
            {
                await DatabaseAsync.DeleteAllAsync(mapping);
            }
        }

        public async Task ClearTableAsync(TableMapping mapping)
        {
            await DatabaseAsync.DeleteAllAsync(mapping);
        }

        public async Task TryClearAllTableAsync()
        {
            foreach (TableMapping mapping in DatabaseAsync.TableMappings)
            {
                try
                {
                    await DatabaseAsync.DeleteAllAsync(mapping);
                }
                catch (Exception)
                {
                    continue;
                }
            }
        }

        public Task BackupDatabaseAsync(string targetFolder, string databaseName) => DatabaseAsync.BackupAsync(targetFolder, databaseName);

        public void BackupDatabase(string targetFolder, string databaseName) => Database?.Backup(targetFolder, databaseName);

        public void Dispose()
        {
            Database?.Close();
            DatabaseAsync?.CloseAsync();
        }
        #endregion

        #endregion

        #endregion
    }
}