using System.Collections.Generic;
using System.Linq;

namespace PrintCostCalculator3d.Utilities
{
    [Obsolete("Use IsBusyCounter instead")]
    public static class OverallBusyIndicator
    {
        public static bool IsOverallBusy(List<bool> progressStates)
        {
            return progressStates?.Any(state => state) ?? false;
        }
    }
}
