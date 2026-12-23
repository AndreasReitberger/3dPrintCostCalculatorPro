using AndreasReitberger.Print3d.Core.Enums;
using AndreasReitberger.Print3d.SQLite;
using AndreasReitberger.Print3d.SQLite.MaterialAdditions;
using AndreasReitberger.Print3d.SQLite.PrinterAdditions;
using SQLiteNetExtensions.Extensions;
using PrintCostCalculator3d.Models.Database;
using PrintCostCalculator3d.Utilities;
using PrintCostCalculator3d.Models.Exporter;
using SQLite;

static void Check(bool success, string field)
{
    if (!success) throw new InvalidDataException(field);
}

var tables = new DatabaseHandler().DefaultTables;
using var folder = new FixtureDirectory(Directory.CreateTempSubdirectory("CoreMigration-"));
var path = Path.Combine(folder.Directory.FullName, "migration.db");
File.Copy(args.Single(), path);
using (var db = new SQLiteConnection(path))
{
    var id = db.ExecuteScalar<Guid>("SELECT Id FROM Calculations");
    var file = db.ExecuteScalar<Guid>("SELECT Id FROM Files");
    CoreDatabaseMigration.Initialize(db, tables);
    CoreDatabaseMigration.Initialize(db, tables);
    Check(Directory.GetFiles(folder.Directory.FullName, "*.bak").Length == 1, "Backup count");
    Check(db.ExecuteScalar<string>("SELECT JsonValue FROM settings WHERE Key='Test'") == "true", "Settings");
    Check(db.ExecuteScalar<int>("SELECT count(*) FROM Addresses") == 2, "Address and printer attribute");
    Check(db.ExecuteScalar<int>("SELECT Attribute FROM Material3dProcedureAttributes") == (int)ProcedureAttribute.GlovesCosts, "Procedure enum");
    Check(db.ExecuteScalar<string>("PRAGMA integrity_check") == "ok", "Database integrity");
    var calculation = CalculationStore.Load(db).Single();
    Check(calculation.Id == id && calculation.Name == "Legacy job", "Identity");
    Check(calculation.Customer?.Name == "Customer", "Customer");
    Check(db.Table<Address>().Single(a => a.City == "Berlin").CustomerId == calculation.Customer!.Id, "Customer address");
    Check(db.Table<Printer3dAttribute>().Single(a => a.Attribute == "Legacy").Value == 7, "Printer attribute");
    Check(calculation.Printers.Count == 2 && calculation.Material?.Name == "PLA", "Alternatives");
    Check(calculation.Files.Single().Id == file && calculation.Files.Single().Weight?.Weight == 100, "File weight");
    Check(calculation.TotalQuantity == 2 && calculation.PrintInfos.Single().FileUsage?.Quantity == 2, "Quantity");
    Check(calculation.WorkstepUsages.Single().TotalCosts == 30, "Hourly work step");
    Check(calculation.CustomAdditions.Single().Name == "Packaging", "Custom addition");
    Check(calculation.Rates.Single().Attribute == "TaxRate", "Rates");
    Console.WriteLine($"Migrated total {calculation.TotalCosts}");
    Check(Math.Abs(calculation.TotalCosts - 34) < 0.00001, "Total");
    var imported = CalculationFile.DecryptAndDeserialize(args[0]+".3dcx");
    Check(imported.Id == id && imported.TotalCosts == calculation.TotalCosts, "1.x file import");
    CalculationFile.EncryptAndSerialize(path+".3dcx", calculation);
    Check(CalculationFile.DecryptAndDeserialize(path+".3dcx").TotalCosts == calculation.TotalCosts, "2.x file round trip");
    double total = calculation.TotalCosts;
    db.RunInTransaction(() => CalculationStore.Save(db, calculation, true));
    var saved = CalculationStore.Load(db, id).Single();
    Check(saved.TotalCosts == total && saved.Printers.Count == 2 && saved.Files.Count == 1, "Round trip");
    Check(saved.WorkstepUsages.Single().TotalCosts == 30, "Saved work step");
    Check(db.Table<Address>().Count() == 2, "Shared address table after save");
    saved.Files[0].Quantity = 3;
    saved.Recalculate();
    db.RunInTransaction(() => CalculationStore.Save(db, saved, true));
    Check(CalculationStore.Load(db).Single().TotalQuantity == 3, "Changed quantity");
    saved.Files.Clear();
    saved.PrintInfos.Clear();
    db.RunInTransaction(() => CalculationStore.Save(db, saved, true));
    Check(CalculationStore.Load(db).Single().Files.Count == 0, "Removed file");
    db.RunInTransaction(() => CalculationStore.Delete(db, id));
    Check(CalculationStore.Load(db).Count == 0 && db.Table<Printer3d>().Count() == 2, "Delete");
}
using (var backup = new SQLiteConnection(Directory.GetFiles(folder.Directory.FullName, "*.bak").Single(), SQLiteOpenFlags.ReadOnly))
    Check(backup.ExecuteScalar<int>("SELECT COUNT(*) FROM Calculations") == 1, "Original backup");

var orphanPath = Path.Combine(folder.Directory.FullName, "orphan.db");
File.Copy(args.Single(), orphanPath);
using (var orphan = new SQLiteConnection(orphanPath))
{
    orphan.Execute("UPDATE WorkstepDurations SET WorkstepId=?", Guid.Empty);
    orphan.Execute("UPDATE Worksteps SET Duration=1");
    CoreDatabaseMigration.Initialize(orphan, tables);
    Check(CalculationStore.Load(orphan).Single().WorkstepUsages.Single().TotalCosts == 30, "Unlinked duration");
}

using (var presets = new SQLiteConnection(":memory:"))
{
    presets.Execute("CREATE TABLE Materials (Id TEXT PRIMARY KEY, Name TEXT)");
    presets.Execute("INSERT INTO Materials VALUES (?,?)", Guid.NewGuid(), "ABS");
    CoreDatabaseMigration.Initialize(presets, [typeof(Material3d), typeof(Printer3dAttribute)]);
    Check(presets.Table<Material3d>().Single().Name == "ABS", "Presets");
}

using (var conflict = new SQLiteConnection(":memory:"))
{
    conflict.Execute("CREATE TABLE Printers (Id TEXT PRIMARY KEY)");
    conflict.Execute("INSERT INTO Printers VALUES (?)", Guid.NewGuid());
    conflict.Execute("CREATE TABLE Materials (Id TEXT PRIMARY KEY)");
    conflict.CreateTable<Material3d>();
    conflict.Insert(new Material3d { Name = "Do not replace" });
    try
    {
        CoreDatabaseMigration.Initialize(conflict, tables);
        throw new Exception("Conflicting tables were accepted.");
    }
    catch (InvalidDataException)
    {
        Check(conflict.ExecuteScalar<int>("SELECT COUNT(*) FROM Printers") == 1, "Rollback");
        Check(conflict.Table<Material3d>().Single().Name == "Do not replace", "Conflict");
    }
}
using (var fresh = new SQLiteConnection(":memory:"))
{
    CoreDatabaseMigration.Initialize(fresh, tables);
    Check(CalculationStore.Load(fresh).Count == 0, "Fresh database");
}
Console.WriteLine("PASS");

sealed class FixtureDirectory(DirectoryInfo directory) : IDisposable
{
    public DirectoryInfo Directory => directory;
    public void Dispose() => directory.Delete(true);
}
