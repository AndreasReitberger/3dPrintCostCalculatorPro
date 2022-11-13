using AndreasReitberger.Print3d.Models;
using Newtonsoft.Json;
using System.Collections.Generic;

namespace AndreasReitberger.Models.Database.Events
{
    public class HourlyMachineRatesChangedDatabaseEventArgs : DatabaseEventArgs
    {
        #region Properties
        public List<HourlyMachineRate> HourlyMachineRates { get; set; } = new();
        #endregion

        #region Overrides
        public override string ToString()
        {
            return JsonConvert.SerializeObject(this);
        }
        #endregion
    }
}
