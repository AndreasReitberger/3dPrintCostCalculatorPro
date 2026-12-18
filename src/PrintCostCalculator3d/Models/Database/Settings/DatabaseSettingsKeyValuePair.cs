using Newtonsoft.Json;
using PrintCostCalculator3d.Enums;
using SQLite;

namespace PrintCostCalculator3d.Models.Database.Settings
{
    [Table("settings")]
    public class DatabaseSettingsKeyValuePair
    {
        #region Properties
        [PrimaryKey]
        public string Key { get; set; } = string.Empty;
        public string JsonValue { get; set; } = string.Empty;
        public string ValueType { get; set; } = string.Empty;
        #endregion

        #region Constructor
        public DatabaseSettingsKeyValuePair() { }
        public DatabaseSettingsKeyValuePair(ApplicationSettingsKey key, string value)
        {
            Key = key.ToString();
            JsonValue = value;
            ValueType = value?.GetType().Name ?? string.Empty;
        }
        public DatabaseSettingsKeyValuePair(ApplicationSettingsKey key, object value)
        {
            Key = key.ToString();
            JsonValue = JsonConvertHelper.ToSettingsString(value);
            ValueType = value?.GetType().Name ?? string.Empty;
        }
        #endregion

        #region Override
        public override string ToString()
        {
            return JsonConvertHelper.ToSettingsString(this);
            //return $"{Key} ({ValueType}): '{JsonValue}'";
        }
        #endregion
    }
}
