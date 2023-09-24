using Newtonsoft.Json;
using System;

namespace AndreasReitberger.Models.Database.Events
{
    public class DatabaseEventArgs : EventArgs
    {
        #region Properties
        public string Message { get; set; } = string.Empty;
        public string Table { get; set; } = string.Empty;
        public TimeSpan? Duration { get; set; } = TimeSpan.FromSeconds(0);
        #endregion

        #region Overrides
        public override string ToString()
        {
            return JsonConvertHelper.ToSettingsString(this);
        }
        #endregion
    }
}
