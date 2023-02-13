using Newtonsoft.Json;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Database.Settings;
using PrintCostCalculator3d.Models.Settings;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace PrintCostCalculator3d.Models.Database
{
    public partial class DatabaseHandler
    {
        #region Methods

        #region Public

        #region Static
        public static DatabaseSettingsKeyValuePair GetSettingsKeyValuePair(ApplicationSettingsKey key, object value)
        {
            return new()
            {
                Key = key.ToString(),
                JsonValue = JsonConvert.SerializeObject(value),
                ValueType = value.GetType().Name,
            };
        }
        #endregion

        #region Migrate
        /*
        public async Task<List<DatabaseSettingsKeyValuePair>> MigrateSettingsAsync(SettingsInfo settingsInfo)
        {
            List<DatabaseSettingsKeyValuePair> pairs = settingsInfo.GetType()
                .GetProperties()
                .Where(pi =>
                     !typeof(IEnumerable).IsAssignableFrom(pi.PropertyType) &&
                    pi.GetGetMethod() != null)
                .Select(pi => new DatabaseSettingsKeyValuePair()
                {
                    Key = pi.Name,
                    JsonValue = JsonConvert.SerializeObject(pi.GetGetMethod().Invoke(settingsInfo, null)),
                    ValueType = pi.GetGetMethod().ReturnType.Name,
                }).ToList() ?? new();
            return pairs;
        }
        */

        public List<DatabaseSettingsKeyValuePair> MigrateSettings(SettingsInfo settingsInfo)
        {
            List<DatabaseSettingsKeyValuePair> pairs = settingsInfo.GetType()
                .GetProperties()
                .Where(pi =>
                     !typeof(IEnumerable).IsAssignableFrom(pi.PropertyType) &&
                    pi.GetGetMethod() != null)
                .Select(pi => new DatabaseSettingsKeyValuePair()
                {
                    Key = pi.Name,
                    JsonValue = JsonConvert.SerializeObject(pi.GetGetMethod().Invoke(settingsInfo, null)),
                    ValueType = pi.GetGetMethod().ReturnType.Name,
                }).ToList() ?? new();
            return pairs;
        }
        #endregion

        #region Settings
        public async Task<List<DatabaseSettingsKeyValuePair>> GetSettingsAsync()
        {
            return await DatabaseAsync?.Table<DatabaseSettingsKeyValuePair>().ToListAsync();
        }
        public List<DatabaseSettingsKeyValuePair> GetSettings()
        {
            return Database?.Table<DatabaseSettingsKeyValuePair>().ToList();
        }

        public async Task<DatabaseSettingsKeyValuePair> GetSettingAsync(string key)
        {
            return await DatabaseAsync?.Table<DatabaseSettingsKeyValuePair>()
                            .Where(i => i.Key == key)
                            .FirstOrDefaultAsync();
        }
        public DatabaseSettingsKeyValuePair GetSetting(string key)
        {
            return Database?.Table<DatabaseSettingsKeyValuePair>()
                            .Where(i => i.Key == key)
                            .FirstOrDefault();
        }

        public async Task<DatabaseSettingsKeyValuePair> GetSettingAsync(ApplicationSettingsKey key)
        {
            string keyName = key.ToString();
            return await GetSettingAsync(keyName);
            /*
            return await DatabaseAsync?.Table<DatabaseSettingsKeyValuePair>()
                            .Where(i => i.Key == keyName)
                            .FirstOrDefaultAsync();
            */
        }
        public DatabaseSettingsKeyValuePair GetSetting(ApplicationSettingsKey key)
        {
            string keyName = key.ToString();
            return GetSetting(keyName);
            /*
            return Database?.Table<DatabaseSettingsKeyValuePair>()
                            .Where(i => i.Key == keyName).FirstOrDefault();
            */
        }

        public async Task<List<DatabaseSettingsKeyValuePair>> GetSettingsAsync(List<string> keyNames)
        {
            return await DatabaseAsync?
                .Table<DatabaseSettingsKeyValuePair>()
                .Where(i => keyNames.Contains(i.Key))
                .ToListAsync()
                ;
        }
        public async Task<List<DatabaseSettingsKeyValuePair>> GetSettingsAsync(List<ApplicationSettingsKey> keys)
        {
            List<string> keyNames = keys.Select(key => key.ToString()).ToList();
            return await GetSettingsAsync(keyNames);//.ConfigureAwait(false);
        }

        public List<DatabaseSettingsKeyValuePair> GetSettings(List<string> keyNames)
        {
            return Database?
                .Table<DatabaseSettingsKeyValuePair>()
                .Where(i => keyNames.Contains(i.Key))
                .ToList()
                ;
        }
        public List<DatabaseSettingsKeyValuePair> GetSettings(List<ApplicationSettingsKey> keys)
        {
            List<string> keyNames = keys.Select(key => key.ToString()).ToList();
            return GetSettings(keyNames);
        }

        public async Task<List<DatabaseSettingsKeyValuePair>> GetSettingsAsync(string wildcard)
        {
            return await DatabaseAsync?
                .Table<DatabaseSettingsKeyValuePair>()
                .Where(i => i.Key.StartsWith(wildcard, StringComparison.OrdinalIgnoreCase))
                .ToListAsync()
                ;
        }
        public List<DatabaseSettingsKeyValuePair> GetSettings(string wildcard)
        {
            return Database?
                .Table<DatabaseSettingsKeyValuePair>()
                .Where(i => i.Key.StartsWith(wildcard, StringComparison.OrdinalIgnoreCase))
                .ToList()
                ;
        }
        
        public async Task<Dictionary<ApplicationSettingsKey, object>> GetSettingsDictionaryAsync(List<ApplicationSettingsKey> keys)
        {
            List<string> keyNames = keys.Select(key => key.ToString()).ToList();
            Dictionary<ApplicationSettingsKey, object> result = new();
            List<DatabaseSettingsKeyValuePair> settings = await GetSettingsAsync(keyNames);//.ConfigureAwait(false);
            for (int i = 0; i < settings.Count; i++)
            {
                if (!Enum.TryParse(settings[i].Key, out ApplicationSettingsKey enumValue))
                    continue;
                object settingsObject = null;
                settingsObject = settings[i].ValueType.ToLower() switch
                {
                    "boolean" => GetSettingsObject<bool>(settings[i].JsonValue),
                    "double" => GetSettingsObject<double>(settings[i].JsonValue),
                    "float" => GetSettingsObject<float>(settings[i].JsonValue),
                    "int32" => GetSettingsObject<int>(settings[i].JsonValue),
                    "int64" => GetSettingsObject<long>(settings[i].JsonValue),
                    "string" => GetSettingsObject<string>(settings[i].JsonValue),
                    _ => settings[i].JsonValue,
                };
                result.Add(enumValue, settingsObject);
            }
            return result;
        }
        public Dictionary<ApplicationSettingsKey, object> GetSettingsDictionary(List<ApplicationSettingsKey> keys)
        {
            List<string> keyNames = keys.Select(key => key.ToString()).ToList();
            Dictionary<ApplicationSettingsKey, object> result = new();
            List<DatabaseSettingsKeyValuePair> settings = GetSettings(keyNames);
            for (int i = 0; i < settings.Count; i++)
            {
                if (!Enum.TryParse(settings[i].Key, out ApplicationSettingsKey enumValue))
                    continue;
                object settingsObject = null;
                settingsObject = settings[i].ValueType.ToLower() switch
                {
                    "boolean" => GetSettingsObject<bool>(settings[i].JsonValue),
                    "double" => GetSettingsObject<double>(settings[i].JsonValue),
                    "float" => GetSettingsObject<float>(settings[i].JsonValue),
                    "int32" => GetSettingsObject<int>(settings[i].JsonValue),
                    "int64" => GetSettingsObject<long>(settings[i].JsonValue),
                    "string" => GetSettingsObject<string>(settings[i].JsonValue),
                    _ => settings[i].JsonValue,
                };
                result.Add(enumValue, settingsObject);
            }
            return result;
        }
        /*
        T GetObjectFromJson(string targetTypeName, string jsonString)
        {
            object settingsObject = null;
            switch (targetTypeName.ToLower())
            {
                case "boolean":
                    settingsObject = GetSettingsObject<bool>(jsonString);
                    break;
                case "double":
                    settingsObject = GetSettingsObject<double>(jsonString);
                    break;
                case "int32":
                    settingsObject = GetSettingsObject<int>(jsonString);
                    break;
                case "int64":
                    settingsObject = GetSettingsObject<long>(jsonString);
                    break;
                case "string":
                    settingsObject = GetSettingsObject<string>(jsonString);
                    break;
                default:
                    settingsObject = jsonString;
                    break;
            }
        }
        */
        public async Task<int> SetSettingsAsync(DatabaseSettingsKeyValuePair setting)
        {
            DatabaseSettingsKeyValuePair item = await GetSettingAsync(setting.Key);
            return item != null ?
                await DatabaseAsync?.UpdateAsync(setting) :
                await DatabaseAsync?.InsertAsync(setting);
        }
        public int? SetSettings(DatabaseSettingsKeyValuePair setting)
        {
            DatabaseSettingsKeyValuePair item = GetSetting(setting.Key);
            return item != null ?
                Database?.Update(setting):
                Database?.Insert(setting);
        }

        public async Task<int> SetSettingsAsync(ApplicationSettingsKey key, object value)
        {
            return await SetSettingsAsync(GetSettingsKeyValuePair(key, value));
        }

        public void SetSettings(ApplicationSettingsKey key, object value, bool inNewTask = false)
        {
            if (inNewTask)
            {
                Task.Run(async () =>
                    await SetSettingsAsync(GetSettingsKeyValuePair(key, value))
                    ); 
            }
            else
            {
                _ = SetSettings(GetSettingsKeyValuePair(key, value));
            }
        }

        public T GetSettingsObject<T>(string jsonString)
        {
            return JsonConvert.DeserializeObject<T>(jsonString);
        }

        public T GetSettingsObject<T>(Dictionary<ApplicationSettingsKey, object> source, ApplicationSettingsKey key, T defaultValue = default)
        {
            try
            {
                object value = new();
                source?.TryGetValue(key, out value);
                return ParseDatabaseValue(value, defaultValue);
            }
            catch (Exception)
            {
                return defaultValue;
            }
        }

        public async Task<T> GetSettingsObjectAsync<T>(ApplicationSettingsKey key, T defaultValue = default)
        {
            try
            {
                DatabaseSettingsKeyValuePair keyValuePair = await GetSettingAsync(key);
                return ParseDatabaseValue(keyValuePair?.JsonValue, defaultValue);
            }
            catch (Exception)
            {
                return defaultValue;
            }
        }

        public T GetSettingsObject<T>(ApplicationSettingsKey key, T defaultValue = default)
        {
            try
            {
                DatabaseSettingsKeyValuePair keyValuePair = GetSetting(key);
                return ParseDatabaseValue(keyValuePair?.JsonValue, defaultValue);
            }
            catch (Exception)
            {
                return defaultValue;
            }
        }

        public T GetSettingsObject<T>(object obj)
        {
            return (T)(obj ?? new());
        }

        public async Task<int> DeleteSettingAsync(DatabaseSettingsKeyValuePair setting)
        {
            return await DatabaseAsync?.DeleteAsync(setting);
        }
        public int? DeleteSetting(DatabaseSettingsKeyValuePair setting)
        {
            return Database?.Delete(setting);
        }

        T ParseDatabaseValue<T>(object value, T defaultValue = default)
        {
            if (value == null)
            {
                return defaultValue;
            }
            // If it's a custom class / type object
            else if (defaultValue is Enum enumTarget)
            {
                // If the database value is an integert
                if (value is int enumValue)
                {
                    return (T)Enum.ToObject(defaultValue.GetType(), enumValue);
                }
                // If the database value is a number string
                else if (value is string enumNumValueString)
                {
                    bool parsed = int.TryParse(enumNumValueString, out int result);
                    if (parsed)
                    {
                        return (T)Enum.ToObject(defaultValue.GetType(), result);
                    }
                }
                // If the database value is the name of the enum value
                return (T)Enum.Parse(defaultValue.GetType(), enumTarget.ToString());
            }
            else if (value is string str)
            {
                //Regex jsonValidator = new(@"/[^,:{}\[\]0-9.\-+Eaeflnr-u \n\r\t]/");
                try
                {
                    return JsonConvert.DeserializeObject<T>(str);
                }
                catch (Exception)
                {
                    return (T)(value);
                }
            }
            else if (value is T target)
            {
                return target;
            }
            else
            {
                //var type = value.GetType();
                return (T)(value);
            }
        }
        #endregion

        #endregion

        #endregion
    }
}