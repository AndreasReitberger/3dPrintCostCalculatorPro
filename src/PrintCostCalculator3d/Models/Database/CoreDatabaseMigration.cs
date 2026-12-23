using AndreasReitberger.Print3d.Core.Enums;
using AndreasReitberger.Print3d.SQLite;
using AndreasReitberger.Print3d.SQLite.MaterialAdditions;
using SQLite;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace PrintCostCalculator3d.Models.Database;

internal static class CoreDatabaseMigration
{
    // Both the user database and the independent preset database used the 1.x names.
    private static readonly (string Old, string New)[] Tables =
    [
        ("Printers", "Printer3ds"), ("SlicerConfigurations", "Printer3dSlicerConfigs"),
        ("Maintenances", "Maintenance3ds"), ("Materials", "Material3ds"),
        ("MaterialAttributes", "Material3dAttributes"), ("MaterialColors", "Material3dColors"),
        ("MaterialTypes", "Material3dTypes"), ("MaterialUsages", "Material3dUsages"),
        ("MaterialProcedureAttributes", "Material3dProcedureAttributes"),
        ("Customers", "Customer3ds"), ("WorkstepCategories", "WorkstepCategorys"),
        ("CalculationProfiles", "Calculation3dProfiles"), ("Calculations", "Calculation3dEnhanceds"),
        ("Files", "File3ds"), ("ModelWeights", "File3dWeights"),
        ("CalculationProcedureAttribute", "CalculationProcedureAttributes"),
        ("CalculationProcedureParameter", "CalculationProcedureParameters"),
        ("CalculationProcedureParameterAddition", "CalculationProcedureParameterAdditions"),
        ("CustomAdditionCalculation", "CustomAdditionCalculation3ds"),
        ("Printer3dCalculation", "Printer3dCalculation3ds"),
        ("Material3dCalculation", "Material3dCalculation3ds"),
        ("WorkstepUsageCalculation", "WorkstepUsageCalculation3ds"),
        ("Item3dUsage", "Item3dUsages"), ("Storages", "Storage3ds"),
        ("StorageItems", "Storage3dItems"), ("StorageLocations", "Storage3dLocations"),
        ("StorageTransactions", "Storage3dTransactions"),
        ("Storage3dItemStorage3dLocation", "Storage3dItemStorage3dLocations"),
        ("Storage3dItemStorage3dTransaction", "Storage3dItemStorage3dTransactions"),
        ("Storage3dLocationStorage3d", "Storage3dLocationStorage3ds")
    ];

    private const string Marker = "PrintCostCore2Migration";

    public static void Initialize(SQLiteConnection db, IEnumerable<Type> tables, bool encrypted = false)
    {
        bool Exists(string name) => db.ExecuteScalar<int>(
            "SELECT count(*) FROM sqlite_master WHERE type='table' AND name=? COLLATE NOCASE", name) != 0;
        bool legacy = !Exists(Marker) && (Tables.Any(pair => Exists(pair.Old)) ||
            Exists("PrinterAttributes") || Exists("WorkstepCalculation"));

        // SQLite's online backup includes committed WAL pages. Never write a plaintext copy of a keyed database.
        if (legacy && !encrypted && File.Exists(db.DatabasePath))
            db.Backup($"{db.DatabasePath}.pre-core2-{Guid.NewGuid():N}.bak");

        db.RunInTransaction(() =>
        {
            bool migrate = legacy && !Exists(Marker);
            var renamed = new HashSet<string>();
            if (migrate)
            {
                foreach (var (oldName, newName) in Tables)
                {
                    if (!Exists(oldName)) continue;
                    if (Exists(newName))
                    {
                        if (db.ExecuteScalar<int>($"SELECT EXISTS(SELECT 1 FROM [{newName}])") != 0)
                            throw new InvalidDataException($"Cannot merge populated tables {oldName} and {newName}.");
                        db.Execute($"DROP TABLE [{newName}]");
                    }
                    db.Execute($"ALTER TABLE [{oldName}] RENAME TO [{newName}]");
                    renamed.Add(newName);
                }
            }

            foreach (Type type in tables)
                db.CreateTable(type);

            if (!migrate) return;
            // In SQLite 2.0.0 Printer3dAttribute and Address map to the same physical table.
            // Their relationships use separate PrinterId and CustomerId columns.
            if (Exists("PrinterAttributes"))
                db.Execute("INSERT INTO Addresses (Id,PrinterId,Attribute,Value) SELECT Id,PrinterId,Attribute,Value FROM PrinterAttributes");

            // Drying was inserted before GlovesCosts in ProcedureAttribute.
            foreach (string name in new[] { "Material3dProcedureAttributes", "CalculationProcedureAttributes" })
                if (renamed.Contains(name))
                    db.Execute($"UPDATE [{name}] SET Attribute=Attribute+1 WHERE Attribute BETWEEN 5 AND 17");

            if (renamed.Contains("File3ds") && db.GetTableInfo("File3ds").Any(c => c.Name == "ModelWeightId"))
                db.Execute("UPDATE File3ds SET WeightId=ModelWeightId");
            if (renamed.Contains("Item3dUsages"))
                db.Execute("UPDATE Item3dUsages SET CalculationEnhancedId=CalculationId WHERE CalculationId IS NOT NULL AND CalculationId<>?", Guid.Empty);
            if (renamed.Contains("Calculation3dEnhanceds"))
            {
                if (Exists("WorkstepCalculation"))
                    MigrateWorksteps(db, Exists("WorkstepDurations"));
                if (renamed.Contains("File3ds"))
                    MigrateFiles(db);
            }
            db.Execute($"CREATE TABLE [{Marker}] (Version INTEGER PRIMARY KEY)");
            db.Execute($"INSERT INTO [{Marker}] VALUES (2)");
        });
    }

    private static void MigrateWorksteps(SQLiteConnection db, bool durations)
    {
        string duration = durations
            // Some 1.x saves cleared WorkstepId. Only infer a missing link when both sides are unique.
            ? $"""
              (SELECT d.Duration FROM WorkstepDurations d
               WHERE d.CalculationId=c.CalculationId AND d.WorkstepId=c.WorkstepId LIMIT 1),
              CASE WHEN w.CalculationType={(int)CalculationType.PerHour}
                AND (SELECT COUNT(DISTINCT s.Id) FROM WorkstepCalculation l JOIN Worksteps s ON s.Id=l.WorkstepId
                     WHERE l.CalculationId=c.CalculationId AND s.CalculationType={(int)CalculationType.PerHour})=1
                THEN (SELECT MAX(d.Duration) FROM WorkstepDurations d WHERE d.CalculationId=c.CalculationId
                      AND (d.WorkstepId IS NULL OR d.WorkstepId='{Guid.Empty}') HAVING COUNT(*)=1)
              END
              """
            : "NULL";
        var steps = db.Query<LegacyStep>($"""
            SELECT DISTINCT c.CalculationId, c.WorkstepId, w.CalculationType, w.Price,
                   COALESCE({duration}, w.Duration, 0) AS Duration, w.Quantity
            FROM WorkstepCalculation c JOIN Worksteps w ON w.Id=c.WorkstepId
            WHERE NOT EXISTS (SELECT 1 FROM WorkstepUsageCalculation3ds link
                JOIN WorkstepUsages u ON u.Id=link.WorkstepUsageId
                WHERE link.CalculationId=c.CalculationId AND u.WorkstepId=c.WorkstepId)
            """);
        foreach (var step in steps)
        {
            bool hourly = step.CalculationType == CalculationType.PerHour;
            var parameter = new WorkstepUsageParameter
            {
                ParameterType = hourly ? WorkstepUsageParameterType.Duration : WorkstepUsageParameterType.Quantity,
                Value = (hourly && step.Duration > 0 ? step.Duration : 1) * Math.Max(1, step.Quantity)
            };
            var usage = new WorkstepUsage
            {
                CalculationId = step.CalculationId, WorkstepId = step.WorkstepId,
                UsageParameterId = parameter.Id, TotalCosts = parameter.Value * step.Price
            };
            db.Insert(parameter);
            db.Insert(usage);
            db.Execute("INSERT INTO WorkstepUsageCalculation3ds (WorkstepUsageId,CalculationId) VALUES (?,?)",
                usage.Id, step.CalculationId);
        }
    }

    private static void MigrateFiles(SQLiteConnection db)
    {
        // Keep the entire selection in the link tables. A print info describes the active printer and material.
        var files = db.Query<LegacyFile>("""
            SELECT f.Id, f.CalculationId, f.FileName, f.Quantity, f.PrintTimeQuantityFactor,
                   f.MultiplyPrintTimeWithQuantity,
                   COALESCE(NULLIF(c.PrinterId, ?), (SELECT PrinterId FROM Printer3dCalculation3ds
                       WHERE CalculationId=c.Id LIMIT 1)) AS PrinterId,
                   COALESCE(NULLIF(c.MaterialId, ?), (SELECT MaterialId FROM Material3dCalculation3ds
                       WHERE CalculationId=c.Id LIMIT 1)) AS MaterialId
            FROM File3ds f JOIN Calculation3dEnhanceds c ON f.CalculationId=c.Id
            """, Guid.Empty, Guid.Empty);
        foreach (var file in files)
        {
            var usage = new File3dUsage
            {
                FileId = file.Id, Quantity = file.Quantity,
                MultiplyPrintTimeWithQuantity = file.MultiplyPrintTimeWithQuantity,
                PrintTimeQuantityFactor = file.PrintTimeQuantityFactor
            };
            var info = new Print3dInfo
            {
                Name = file.FileName, CalculationEnhancedId = file.CalculationId,
                PrinterId = file.PrinterId, FileId = usage.Id
            };
            usage.PrintInfoId = info.Id;
            db.Insert(usage);
            db.Insert(info);
            if (file.MaterialId != Guid.Empty)
                db.Insert(new Material3dUsage { PrintInfoId = info.Id, MaterialId = file.MaterialId, PercentageValue = 1 });
        }
    }

    private sealed class LegacyStep
    {
        public Guid CalculationId { get; set; }
        public Guid WorkstepId { get; set; }
        public CalculationType CalculationType { get; set; }
        public double Price { get; set; }
        public double Duration { get; set; }
        public int Quantity { get; set; }
    }

    private sealed class LegacyFile
    {
        public Guid Id { get; set; }
        public Guid CalculationId { get; set; }
        public Guid PrinterId { get; set; }
        public Guid MaterialId { get; set; }
        public string FileName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public bool MultiplyPrintTimeWithQuantity { get; set; }
        public double PrintTimeQuantityFactor { get; set; }
    }
}
