using AndreasReitberger.API.OctoPrint.Models;
using System.Linq;

namespace PrintCostCalculator3d.Models;

// A server analysis has no local toolpath file to upload to another printer.
internal sealed class OctoPrintAnalysis : Gcode
{
    public OctoPrintAnalysis(OctoPrintFile file) : base(file.Path)
    {
        FileName = file.Display ?? file.Name;
        if (file.GcodeAnalysis is not { } analysis) return;

        ExtrudedFilamentVolume = Math.Round(analysis.Filament?.Values.Sum(tool => tool.Volume) ?? 0, 2);
        FilamentUsed = Math.Round(analysis.Filament?.Values.Sum(tool => tool.Length) ?? 0, 2);
        if (analysis.Dimensions is { } size)
        {
            Width = (float)Math.Round(size.Width, 2);
            Height = (float)Math.Round(size.Height, 2);
            Depth = (float)Math.Round(size.Depth, 2);
        }
        var seconds = file.Statistics?.AveragePrintTime?.Default;
        PrintTime = Math.Round((seconds is > 0 ? seconds.Value : analysis.EstimatedPrintTime) / 3600d, 2);
        IsValid = true;
    }
}
