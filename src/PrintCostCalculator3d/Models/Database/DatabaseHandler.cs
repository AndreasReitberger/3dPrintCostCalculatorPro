using AndreasReitberger.Core.Utilities;
using AndreasReitberger.Models.Database.Events;
using AndreasReitberger.Print3d.SQLite.Interfaces;
using AndreasReitberger.Print3d.SQLite.MaterialAdditions;
using AndreasReitberger.Print3d.SQLite.PrinterAdditions;
using AndreasReitberger.Print3d.SQLite.StorageAdditions;
using log4net;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Database.Settings;
using SQLite;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

namespace PrintCostCalculator3d.Models.Database
{
    public partial class DatabaseHandler : BaseModel, IDatabaseHandler
    {
        #region Logger
        static readonly ILog logger = LogManager.GetLogger(typeof(DatabaseHandler));
        #endregion

        #region Instance
        static DatabaseHandler? _instance = null;
        static readonly object Lock = new();
        public static DatabaseHandler Instance
        {
            get
            {
                lock (Lock)
                {
                    _instance ??= new DatabaseHandler();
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
            get => _database ?? throw new InvalidOperationException("The database connection has not been initialized.");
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
            get => _databaseAsync ?? throw new InvalidOperationException("The async database connection has not been initialized.");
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

        List<Type> _tables = [];
        public List<Type> Tables
        {
            get => _tables;
            private set
            {
                if (_tables == value) return;
                _tables = value;
                OnPropertyChanged();
            }
        }

        List<Type> defaultTables =
        [
            .. new AndreasReitberger.Print3d.SQLite.DatabaseHandler().DefaultTables
                .Where(type => type != typeof(AndreasReitberger.Print3d.SQLite.Settings.DatabaseSettingsKeyValuePair)),
            typeof(DatabaseSettingsKeyValuePair),
        ];
        public List<Type> DefaultTables
        {
            get => defaultTables;
            private set
            {
                if (defaultTables == value) return;
                defaultTables = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Collections
        List<Calculation3dEnhanced> _calculations = [];
        public List<Calculation3dEnhanced> Calculations
        {
            get => _calculations;
            private set
            {
                if (_calculations == value) return;
                //if (_calculations?.SequenceEqual(value) ?? false) return;
                _calculations = value;
                OnPropertyChanged();
            }
        }

        List<Printer3d> _printers = [];
        public List<Printer3d> Printers
        {
            get => _printers;
            private set
            {
                //if (_printers == value) return;
                if (_printers?.SequenceEqual(value) ?? false) return;
                _printers = value;
                OnPropertyChanged();
                OnPrintersChanged(new PrintersChangedDatabaseEventArgs()
                {
                    Printers = value,
                });
            }
        }

        List<Material3d> _materials = [];
        public List<Material3d> Materials
        {
            get => _materials;
            private set
            {
                if (_materials?.SequenceEqual(value) ?? false) return;
                _materials = value;
                OnPropertyChanged();
                OnMaterialsChanged(new MaterialsChangedDatabaseEventArgs()
                {
                    Materials = value,
                });
            }
        }

        List<Customer3d> _customers = [];
        public List<Customer3d> Customers
        {
            get => _customers;
            private set
            {
                if (_customers?.SequenceEqual(value) ?? false) return;
                _customers = value;
                OnPropertyChanged();
                OnCustomersChanged(new CustomersChangedDatabaseEventArgs()
                {
                    Customers = value,
                });
            }
        }

        List<Workstep> _worksteps = [];
        public List<Workstep> Worksteps
        {
            get => _worksteps;
            private set
            {
                if (_worksteps?.SequenceEqual(value) ?? false) return;
                _worksteps = value;
                OnPropertyChanged();
                OnWorkstepsChanged(new WorkstepsChangedDatabaseEventArgs()
                {
                    Worksteps = value,
                });
            }
        }

        List<File3d> _files = [];
        public List<File3d> Files
        {
            get => _files;
            private set
            {
                if (_files?.SequenceEqual(value) ?? false) return;
                _files = value;
                OnPropertyChanged();
                OnFilesChanged(new FilesChangedDatabaseEventArgs()
                {
                    Files = value,
                });
            }
        }

        List<HourlyMachineRate> _hourlyMachineRates = [];
        public List<HourlyMachineRate> HourlyMachineRates
        {
            get => _hourlyMachineRates;
            private set
            {
                if (_hourlyMachineRates?.SequenceEqual(value) ?? false) return;
                _hourlyMachineRates = value;
                OnPropertyChanged();
                OnHourlyMachineRatesChanged(new HourlyMachineRatesChangedDatabaseEventArgs()
                {
                    HourlyMachineRates = value,
                });
            }
        }
        #endregion

        #region Constructor
        public DatabaseHandler() { }
        public DatabaseHandler(string databasePath, bool updateInstance = true)
        {
            Connect(databasePath);
            InitTables();
            //InitTablesAsync();
            IsInitialized = true;
            if (updateInstance) Instance = this;
        }
        #endregion

        #region Methods

        #region Private

        #endregion

        #region Public

        #region Init
        public void InitTables() => CoreDatabaseMigration.Initialize(Database, DefaultTables, Passphrase.Length > 0);

        public Task InitTablesAsync() => Task.Run(InitTables);

        public async Task InsertDefaultContentAsync()
        {
            // Fills the table with default datas
            List<Task> tasks =
            [
                SetManufacturersWithChildrenAsync(GlobalStaticConfiguration.DefaultManufacturers),
                SetMaterialTypesWithChildrenAsync([.. GlobalStaticConfiguration.DefaultMaterialTypes]),
                SetSettingsAsync(GetSettingsKeyValuePair(ApplicationSettingsKey.ExporterExcel_Templates, GlobalStaticConfiguration.DefaultTemplates)),
            ];
            await Task.WhenAll(tasks);
        }
        public void CreateTable(Type table)
        {
            Database?.CreateTable(table);
        }

        public void CreateTables(List<Type> tables)
        {
            Database?.CreateTables(CreateFlags.None, tables?.ToArray());
        }
        #endregion

        #region Update
        /*
        public void UpdateTable(Type targetType)
        {
            TableMapping tm = Database?.GetMapping(targetType);
            UpdateTable(tm, targetType);
        }
        public void UpdateTable(TableMapping mapping, Type targetType)
        {
            string table = mapping.ToString();
            PropertyInfo[] properties = targetType.GetProperties();
            foreach(PropertyInfo property in properties)
            {
                TableMapping.Column column = mapping.FindColumnWithPropertyName(property.Name);
                if(column == null)
                {
                }
            }
        }
        */
        #endregion

        #region Delegates
        public async Task UpdateAllDelegatesAsync()
        {
            //var actions = Delegates.Select(task => new Task(task));
            List<Task> tasks = new(Delegates.Select(task => new Task(task)));
            await Task.WhenAll(tasks);
        }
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
            Database?.Close();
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
            //List<Task> tasks = new();
            foreach (TableMapping mapping in DatabaseAsync.TableMappings)
            {
                await DatabaseAsync.DropTableAsync(mapping);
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

        public async Task BackupDatabaseAsync(string targetFolder, string databaseName)
        {
            await DatabaseAsync.BackupAsync(Path.Combine(targetFolder, databaseName));
        }

        public void BackupDatabase(string targetFolder, string databaseName)
        {
            Database?.Backup(Path.Combine(targetFolder, databaseName));
        }

        public void Close()
        {
            Database?.Close();
            DatabaseAsync?.CloseAsync();
        }

        public void Dispose() => Close();

        #endregion

        #endregion

        #region Static

        public static async Task<Tuple<T, TimeSpan?>> StopWatchFunctionAsync<T>(Func<Task<T>> action, bool inNewTask = false) where T : class
        {
            Stopwatch timer = new();
            timer.Start();
            T result;
            if (inNewTask)
            {
                result = await Task.Run(() =>
                {
                    return action();
                });
            }
            else
            {
                result = await action();
            }
            timer.Stop();
            //var t = new Tuple<T, TimeSpan?>(result, timer?.Elapsed);
            return new Tuple<T, TimeSpan?>(result, timer?.Elapsed);
        }

        public static TimeSpan? StopWatchAction(Action action)
        {
            Stopwatch timer = new();
            timer.Start();
            action?.Invoke();

            timer.Stop();
            return timer?.Elapsed;
        }

        #endregion

        #endregion
    }
}