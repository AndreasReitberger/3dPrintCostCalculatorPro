using CsvHelper.Configuration;

namespace PrintCostCalculator3d.Models.Files
{
    public sealed class File3dCsvMapper : ClassMap<File3d>
    {
        #region Ctor
        public File3dCsvMapper()
        {
            Map(m => m.FileName);
            Map(m => m.Volume);
            Map(m => m.PrintTime);
            Map(m => m.Quantity);
        }
        #endregion
    }
}
