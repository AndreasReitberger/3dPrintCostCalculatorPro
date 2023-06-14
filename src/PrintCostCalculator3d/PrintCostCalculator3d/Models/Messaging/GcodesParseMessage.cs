using AndreasReitberger.Parser.Gcode.Slicer;
using System.Collections.Generic;

namespace PrintCostCalculator3d.Models.Messaging
{
    public class GcodesParseMessage
    {
        #region Properties
        public List<List<string>> GcodeFiles { get; set; } = new List<List<string>>();
        public SlicerPrinterConfiguration SlicerConfig { get; set; }
        #endregion
    }
}
