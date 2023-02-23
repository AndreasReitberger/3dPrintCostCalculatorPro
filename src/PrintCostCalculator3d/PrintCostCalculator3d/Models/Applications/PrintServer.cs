using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using PrintCostCalculator3d.Resources.Localization;

namespace PrintCostCalculator3d.Models.Applications
{

    public enum PrintServer
    {
        [LocalizedDescription("RepetierServerPro", typeof(Strings))]
        RepetierServerPro,
        [LocalizedDescription("OctoPrint", typeof(Strings))]
        OctoPrint,
    }
}
