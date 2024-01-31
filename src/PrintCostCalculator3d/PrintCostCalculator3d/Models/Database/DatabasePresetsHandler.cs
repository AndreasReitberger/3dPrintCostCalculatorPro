using AndreasReitberger.Core.Utilities;
using AndreasReitberger.Print3d.SQLite.Interfaces;
using AndreasReitberger.Print3d.SQLite.MaintenanceAdditions;
using AndreasReitberger.Print3d.SQLite.MaterialAdditions;
using AndreasReitberger.Print3d.SQLite.PrinterAdditions;
using log4net;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Firebase;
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
        static readonly ILog logger = LogManager.GetLogger(MethodBase.GetCurrentMethod().DeclaringType);
        #endregion

        #region Instance
        static DatabasePresetsHandler _instance = null;
        static readonly object Lock = new();
        public static DatabasePresetsHandler Instance
        {
            get
            {
                lock (Lock)
                {
                    if (_instance == null)
                    {
                        _instance = new DatabasePresetsHandler();
                    }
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

        SQLiteConnection _database;
        public SQLiteConnection Database
        {
            get => _database;
            private set
            {
                if (_database == value) return;
                _database = value;
                OnPropertyChanged();
            }
        }

        SQLiteAsyncConnection _databaseAsync;
        public SQLiteAsyncConnection DatabaseAsync
        {
            get => _databaseAsync;
            private set
            {
                if (_databaseAsync == value) return;
                _databaseAsync = value;
                OnPropertyChanged();
            }
        }

        List<Action> _delegates = new();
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
            DatabaseAsync = new SQLiteAsyncConnection(databasePath);
            Database = new SQLiteConnection(databasePath);
            InitTables();
            IsInitialized = true;
            if (updateInstance) Instance = this;
        }
        #endregion

        #region Methods

        #region Public

        #region Init
        public void InitTables()
        {
            Database?.CreateTable<Manufacturer>();

            Database?.CreateTable<Printer3d>();
            Database?.CreateTable<Printer3dAttribute>();
            Database?.CreateTable<Printer3dSlicerConfig>();
            Database?.CreateTable<Maintenance3d>();
            Database?.CreateTable<Sparepart>();
            Database?.CreateTable<HourlyMachineRate>();

            Database?.CreateTable<Material3dColor>();
            Database?.CreateTable<Material3dType>();
            Database?.CreateTable<Material3dAttribute>();
            Database?.CreateTable<Material3dProcedureAttribute>();
            Database?.CreateTable<Material3d>();
        }

        public async Task InitTablesAsync()
        {
            await DatabaseAsync.CreateTableAsync<Manufacturer>();

            await DatabaseAsync.CreateTableAsync<Printer3d>();
            await DatabaseAsync.CreateTableAsync<Printer3dAttribute>();
            await DatabaseAsync.CreateTableAsync<Printer3dSlicerConfig>();
            await DatabaseAsync.CreateTableAsync<Maintenance3d>();
            await DatabaseAsync.CreateTableAsync<Sparepart>();
            await DatabaseAsync.CreateTableAsync<HourlyMachineRate>();

            await DatabaseAsync.CreateTableAsync<Material3dColor>();
            await DatabaseAsync.CreateTableAsync<Material3dType>();
            await DatabaseAsync.CreateTableAsync<Material3dAttribute>();
            await DatabaseAsync.CreateTableAsync<Material3dProcedureAttribute>();
            await DatabaseAsync.CreateTableAsync<Material3d>();
        }

        public async Task SyncWithFirebaseAsync()
        {
            try
            {
                FirebaseHandler.Instance ??= new();

                ObservableCollection<Manufacturer> manufacturers = await FirebaseHandler.Instance.GetDefaultManufacturersAsync();
                await SetManufacturersWithChildrenAsync(manufacturers.ToList());

                ObservableCollection<Material3dType> materialTypes = await FirebaseHandler.Instance.GetDefaultMaterialTypesAsync();
                await SetMaterialTypesWithChildrenAsync(materialTypes.ToList());

                ObservableCollection<Material3d> materials = await FirebaseHandler.Instance.GetDefaultMaterialsAsync();
                await SetMaterialsWithChildrenAsync(materials.ToList());

                ObservableCollection<Printer3d> printers = await FirebaseHandler.Instance.GetDefaultPrintersAsync();
                await SetPrintersWithChildrenAsync(printers.ToList());
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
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
            var settingsLocation = GetCustomSettingsLocation();

            if (!string.IsNullOrEmpty(settingsLocation) && Directory.Exists(settingsLocation))
                return settingsLocation;

            return GetDefaultDatabaseLocation();
        }

        public static Task MoveDatabaseAsync(string sourceLocation, string targedLocation, bool overwrite, string[] filesTargedLocation)
        {
            return Task.Run(() => MoveDatabase(sourceLocation, targedLocation, overwrite, filesTargedLocation));
        }

        static void MoveDatabase(string sourceLocation, string targedLocation, bool overwrite, string[] filesTargedLocation = null)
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
        public void InitDatabase(string databasePath)
        {
            DatabaseAsync = new SQLiteAsyncConnection(databasePath);
            Database = new SQLiteConnection(databasePath);
            InitTables();
            IsInitialized = true;
            Instance = this;
        }

        public async Task InitDatabaseAsync(string databasePath)
        {
            DatabaseAsync = new SQLiteAsyncConnection(databasePath);
            Database = new SQLiteConnection(databasePath);
            await InitTablesAsync();
            IsInitialized = true;
            Instance = this;
        }

        public void OpenDatabase(string databasePath = null)
        {
            if (!string.IsNullOrEmpty(databasePath))
                DatabasePath = databasePath;
            DatabaseAsync = new SQLiteAsyncConnection(databasePath ?? DatabasePath);
            Database = new SQLiteConnection(databasePath ?? DatabasePath);
        }

        public async Task CloseDatabaseAsync()
        {
            Database.Close();
            await DatabaseAsync?.CloseAsync();
        }

        public List<TableMapping> GetTableMappings(string databasePath = "")
        {
            if (DatabaseAsync == null && !string.IsNullOrWhiteSpace(databasePath))
            {
                InitDatabase(databasePath);
            }
            return DatabaseAsync?.TableMappings.ToList();
        }

        public async Task RebuildAllTableAsync()
        {
            await InitTablesAsync();
        }

        public async Task DropAllTableAsync()
        {
            //List<Task> tasks = new();
            foreach (TableMapping mapping in DatabaseAsync.TableMappings)
            {
                await DatabaseAsync?.DropTableAsync(mapping);
                //tasks.Add(Database?.DeleteAllAsync(mapping));
            }
            //await Task.WhenAll(tasks);
        }

        public async Task TryDropAllTableAsync()
        {
            foreach (TableMapping mapping in DatabaseAsync.TableMappings)
            {
                try
                {
                    await DatabaseAsync?.DropTableAsync(mapping);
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
                int result = await DatabaseAsync?.DropTableAsync(mapping);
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
                await DatabaseAsync?.DeleteAllAsync(mapping);
            }
        }

        public async Task ClearTableAsync(TableMapping mapping)
        {
            await DatabaseAsync?.DeleteAllAsync(mapping);
        }

        public async Task TryClearAllTableAsync()
        {
            foreach (TableMapping mapping in DatabaseAsync.TableMappings)
            {
                try
                {
                    await DatabaseAsync?.DeleteAllAsync(mapping);
                }
                catch (Exception)
                {
                    continue;
                }
            }
        }

        public async Task BackupDatabaseAsync(string targetFolder, string databaseName)
        {
            await DatabaseAsync?.BackupAsync(targetFolder, databaseName);
        }

        public void BackupDatabase(string targetFolder, string databaseName)
        {
            Database?.Backup(targetFolder, databaseName);
        }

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