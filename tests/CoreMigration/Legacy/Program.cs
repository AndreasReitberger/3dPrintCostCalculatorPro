using AndreasReitberger.Print3d.Enums;
using AndreasReitberger.Print3d.SQLite;
using AndreasReitberger.Print3d.SQLite.FileAdditions;
using AndreasReitberger.Print3d.SQLite.WorkstepAdditions;
using SQLite;
using SQLiteNetExtensions.Extensions;

if (args.Length != 1 || File.Exists(args[0])) throw new ArgumentException("Supply an unused fixture path.");
using var db = new SQLiteConnection(args[0]);
foreach (var type in new DatabaseHandler().DefaultTables)
    db.CreateTable(type);

var printer = new Printer3d { Model = "Legacy printer" };
var material = new Material3d { Name = "PLA", UnitPrice = 20, PackageSize = 1, Unit = Unit.Kilogram };
var step = new Workstep { Id = Guid.NewGuid(), Name = "Sanding", Price = 12, CalculationType = CalculationType.PerHour, Duration = 1 };
var file = new File3d { FileName = "part.gcode", PrintTime = 1.5, Quantity = 2, Weight = new ModelWeight(100, Unit.Gram) };
#pragma warning disable CS0618 // This fixture must exercise the actual 1.2.3.1 model.
var calculation = new Calculation3d
{
    Name = "Legacy job", Printer = printer, Printers = [printer, new() { Model = "Alternative" }],
    Material = material, Materials = [material], Files = [file],
    WorkSteps = [step], WorkStepDurations = [new WorkstepDuration { Workstep = step, WorkstepId = step.Id, Duration = 2.5 }],
    Customer = new Customer3d { Name = "Customer" },
    CustomAdditions = [new() { Name = "Packaging" }],
    Rates = [new() { Attribute = "TaxRate", Type = CalculationAttributeType.Tax, Value = 0 }]
};
db.InsertOrReplaceWithChildren(calculation, recursive: true);
db.Execute("INSERT INTO PrinterAttributes(Id,PrinterId,Attribute,Value) VALUES (?,?,?,?)", Guid.NewGuid(), printer.Id, "Legacy", 7);
db.Execute("INSERT INTO Addresses(Id,CustomerId,City) VALUES (?,?,?)", Guid.NewGuid(), calculation.Customer.Id, "Berlin");
db.Execute("INSERT INTO MaterialProcedureAttributes(Id,MaterialId,Attribute,Value) VALUES (?,?,?,?)", Guid.NewGuid(), material.Id, (int)ProcedureAttribute.GlovesCosts, 3);
db.Execute("INSERT INTO settings(Key,JsonValue,ValueType) VALUES ('Test','true','Boolean')");
calculation.CalculateCosts();
Console.WriteLine($"Legacy total {calculation.TotalCosts}");
Calculator3dExporter.EncryptAndSerialize(args[0]+".3dcx", calculation);
Console.WriteLine($"Legacy fixture created at {args[0]}");
