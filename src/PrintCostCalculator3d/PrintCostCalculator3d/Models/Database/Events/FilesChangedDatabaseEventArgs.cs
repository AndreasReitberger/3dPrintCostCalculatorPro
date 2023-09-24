using Newtonsoft.Json;
using System.Collections.Generic;

namespace AndreasReitberger.Models.Database.Events
{
    public class FilesChangedDatabaseEventArgs : DatabaseEventArgs
    {
        #region Properties
        public List<File3d> Files { get; set; } = new();
        #endregion

        #region Overrides
        public override string ToString()
        {
            return JsonConvertHelper.ToSettingsString(this);
        }
        #endregion
    }
}
