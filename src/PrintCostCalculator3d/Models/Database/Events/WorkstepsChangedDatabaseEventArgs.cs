using AndreasReitberger.Print3d.SQLite;
using Newtonsoft.Json;
using System.Collections.Generic;

namespace AndreasReitberger.Models.Database.Events
{
    public class WorkstepsChangedDatabaseEventArgs : DatabaseEventArgs
    {
        #region Properties
        public List<Workstep> Worksteps { get; set; } = new();
        #endregion

        #region Overrides
        public override string ToString()
        {
            return JsonConvertHelper.ToSettingsString(this);
        }
        #endregion
    }
}
