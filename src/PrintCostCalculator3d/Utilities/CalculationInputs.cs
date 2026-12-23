using AndreasReitberger.Print3d.SQLite;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PrintCostCalculator3d.Utilities;

// The desktop UI compares alternative printers/materials. Core 2 describes the active
// combination with one Print3dInfo per file. Alternatives must not multiply quantities.
internal static class CalculationInputs
{
    public static void RestoreInputs(this Calculation3dEnhanced calculation)
    {
        if (calculation.PrintInfos.Count == 0) return;

        calculation.Files = [];
        foreach (var info in calculation.PrintInfos)
        {
            if (info.Printer is { } printer && !calculation.Printers.Any(p => p.Id == printer.Id))
                calculation.Printers.Add(printer);
            foreach (var usage in info.Materials)
                if (usage.Material is { } material && !calculation.Materials.Any(m => m.Id == material.Id))
                    calculation.Materials.Add(material);

            if (info.FileUsage is not { File: { } file } use) continue;
            file.Quantity = use.Quantity;
            file.MultiplyPrintTimeWithQuantity = use.MultiplyPrintTimeWithQuantity;
            file.PrintTimeQuantityFactor = use.PrintTimeQuantityFactor;
            calculation.Files.Add(file);
        }
        calculation.Printer = calculation.Printers.FirstOrDefault(p => p.Id == calculation.PrinterId)
            ?? calculation.PrintInfos.FirstOrDefault()?.Printer ?? calculation.Printers.FirstOrDefault();
        calculation.Material = calculation.Materials.FirstOrDefault(m => m.Id == calculation.MaterialId)
            ?? calculation.PrintInfos.FirstOrDefault()?.Materials.FirstOrDefault()?.Material ?? calculation.Materials.FirstOrDefault();
    }

    public static void UpdateInputs(this Calculation3dEnhanced calculation)
    {
        if (calculation.Files.Count == 0 && calculation.PrintInfos.Count > 0)
            calculation.RestoreInputs();

        var printer = calculation.Printers.FirstOrDefault(p => p.Id == calculation.Printer?.Id)
            ?? calculation.Printers.FirstOrDefault();
        var material = calculation.Materials.FirstOrDefault(m => m.Id == calculation.Material?.Id)
            ?? calculation.Materials.FirstOrDefault();
        calculation.Printer = printer;
        calculation.Material = material;
        bool changePrinter = calculation.PrinterId != Guid.Empty && calculation.PrinterId != printer?.Id;
        bool changeMaterial = calculation.MaterialId != Guid.Empty && calculation.MaterialId != material?.Id;
        calculation.PrinterId = printer?.Id ?? Guid.Empty;
        calculation.MaterialId = material?.Id ?? Guid.Empty;

        // Preserve independent per-file assignments from a native Core file unless
        // the user explicitly changes the active alternative in the comparison UI.
        var existing = calculation.PrintInfos.GroupBy(i => i.FileUsage?.File?.Id ?? Guid.Empty)
            .ToDictionary(g => g.Key, g => new Queue<Print3dInfo>(g));
        List<Print3dInfo> inputs = [];
        foreach (var file in calculation.Files)
        {
            var info = existing.TryGetValue(file.Id, out var queue) && queue.Count > 0
                ? queue.Dequeue() : new Print3dInfo();
            info.Name = file.FileName;
            info.CalculationEnhancedId = calculation.Id;
            if (changePrinter || info.Printer == null || !calculation.Printers.Any(p => p.Id == info.Printer.Id))
            {
                info.Printer = printer;
                info.PrinterId = calculation.PrinterId;
            }
            var usage = info.FileUsage ??= new File3dUsage();
            info.FileId = usage.Id;
            usage.PrintInfoId = info.Id;
            usage.File = file;
            usage.FileId = file.Id;
            usage.Quantity = file.Quantity;
            usage.MultiplyPrintTimeWithQuantity = file.MultiplyPrintTimeWithQuantity;
            usage.PrintTimeQuantityFactor = file.PrintTimeQuantityFactor;
            if (material == null)
                info.Materials.Clear();
            else if (changeMaterial || info.Materials.Count == 0 ||
                info.Materials.Any(u => !calculation.Materials.Any(m => m.Id == u.MaterialId)))
            {
                var selection = info.Materials.FirstOrDefault() ?? new Material3dUsage();
                selection.Material = material;
                selection.MaterialId = material.Id;
                selection.PrintInfoId = info.Id;
                selection.PercentageValue = 1;
                info.Materials = [selection];
            }
            inputs.Add(info);
        }
        calculation.PrintInfos = inputs;
    }

    public static void Recalculate(this Calculation3dEnhanced calculation)
    {
        calculation.UpdateInputs();
        // Keep incomplete historical jobs accessible even if a linked material was deleted.
        if (calculation.PrintInfos.Any(i => i.Materials.Count == 0)) return;
        calculation.CalculateCosts();
    }
}
