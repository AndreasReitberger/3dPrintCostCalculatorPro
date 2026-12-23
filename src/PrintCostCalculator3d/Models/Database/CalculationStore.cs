using AndreasReitberger.Print3d.SQLite;
using AndreasReitberger.Print3d.SQLite.MaterialAdditions;
using AndreasReitberger.Print3d.SQLite.PrinterAdditions;
using PrintCostCalculator3d.Utilities;
using SQLite;
using SQLiteNetExtensions.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PrintCostCalculator3d.Models.Database;

internal static class CalculationStore
{
    public static List<Calculation3dEnhanced> Load(SQLiteConnection db, Guid? id = null)
    {
        var calculations = id.HasValue
            ? new List<Calculation3dEnhanced> { db.GetWithChildren<Calculation3dEnhanced>(id.Value, true) }
            : db.GetAllWithChildren<Calculation3dEnhanced>(recursive: true);
        var printerLinks = db.Table<Printer3dCalculation3d>().ToList().ToLookup(x => x.CalculationId);
        var materialLinks = db.Table<Material3dCalculation3d>().ToList().ToLookup(x => x.CalculationId);
        foreach (var calc in calculations)
        {
            calc.RestoreInputs();
            foreach (var link in printerLinks[calc.Id])
                if (!calc.Printers.Any(p => p.Id == link.PrinterId) &&
                    db.FindWithChildren<Printer3d>(link.PrinterId, true) is { } printer)
                    calc.Printers.Add(printer);
            foreach (var link in materialLinks[calc.Id])
                if (!calc.Materials.Any(m => m.Id == link.MaterialId) &&
                    db.FindWithChildren<Material3d>(link.MaterialId, true) is { } material)
                    calc.Materials.Add(material);
            calc.Recalculate();
        }
        return calculations;
    }

    // Called inside the same transaction as the relationship updates.
    public static void Save(SQLiteConnection db, Calculation3dEnhanced calculation, bool replace)
    {
        calculation.UpdateInputs();
        if (replace)
            db.InsertOrReplaceWithChildren(calculation, recursive: true);
        else
            db.InsertWithChildren(calculation, recursive: true);

        db.Execute("DELETE FROM Printer3dCalculation3ds WHERE CalculationId=?", calculation.Id);
        db.Execute("DELETE FROM Material3dCalculation3ds WHERE CalculationId=?", calculation.Id);
        foreach (var printer in calculation.Printers.DistinctBy(p => p.Id))
        {
            if (db.Find<Printer3d>(printer.Id) == null)
                db.InsertOrReplaceWithChildren(printer, recursive: true);
            db.Insert(new Printer3dCalculation3d { CalculationId = calculation.Id, PrinterId = printer.Id });
        }
        foreach (var material in calculation.Materials.DistinctBy(m => m.Id))
        {
            if (db.Find<Material3d>(material.Id) == null)
                db.InsertOrReplaceWithChildren(material, recursive: true);
            db.Insert(new Material3dCalculation3d { CalculationId = calculation.Id, MaterialId = material.Id });
        }
    }

    public static int Delete(SQLiteConnection db, Guid id)
    {
        db.Execute("DELETE FROM Printer3dCalculation3ds WHERE CalculationId=?", id);
        db.Execute("DELETE FROM Material3dCalculation3ds WHERE CalculationId=?", id);
        db.Execute("DELETE FROM WorkstepUsageCalculation3ds WHERE CalculationId=?", id);
        db.Execute("DELETE FROM CustomAdditionCalculation3ds WHERE CalculationId=?", id);
        db.Execute("DELETE FROM Material3dUsages WHERE PrintInfoId IN (SELECT Id FROM Print3dInfos WHERE CalculationEnhancedId=?)", id);
        db.Execute("DELETE FROM File3dUsages WHERE PrintInfoId IN (SELECT Id FROM Print3dInfos WHERE CalculationEnhancedId=?)", id);
        db.Execute("DELETE FROM Print3dInfos WHERE CalculationEnhancedId=?", id);
        return db.Delete<Calculation3dEnhanced>(id);
    }
}
