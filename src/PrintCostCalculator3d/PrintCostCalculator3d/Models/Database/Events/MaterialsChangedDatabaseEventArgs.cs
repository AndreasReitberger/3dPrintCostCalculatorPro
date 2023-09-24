using AndreasReitberger.Print3d.SQLite;
using Newtonsoft.Json;
using System.Collections.Generic;

namespace AndreasReitberger.Models.Database.Events
{
    public class MaterialsChangedDatabaseEventArgs : DatabaseEventArgs
    {
        #region Properties
        public List<Material3d> Materials { get; set; } = new();
        #endregion

        #region Overrides
        public override string ToString()
        {
            return JsonConvertHelper.ToSettingsString(this);
        }
        #endregion
    }
}
