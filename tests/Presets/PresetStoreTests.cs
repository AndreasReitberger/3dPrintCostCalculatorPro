using AndreasReitberger.Print3d.SQLite.MaterialAdditions;
using AndreasReitberger.Print3d.SQLite.PrinterAdditions;
using NUnit.Framework;
using PrintCostCalculator3d.Models.Presets;
using SQLite;
using SQLiteNetExtensions.Extensions;

namespace PrintCostCalculator3d.Tests
{
    public class PresetStoreTests
    {
        SQLiteConnection _database = null!;

        [SetUp]
        public void SetUp()
        {
            _database = new(":memory:");
            foreach (Type table in new[] { typeof(Manufacturer), typeof(Printer3d), typeof(Printer3dAttribute), typeof(Printer3dSlicerConfig),
                typeof(Maintenance3d), typeof(Sparepart), typeof(HourlyMachineRate), typeof(Material3dColor),
                typeof(Material3dType), typeof(Material3dAttribute), typeof(Material3dProcedureAttribute), typeof(Material3d) })
                _database.CreateTable(table);
        }

        [TearDown]
        public void TearDown() => _database.Dispose();

        static PresetCatalog Bundled() =>
            PresetCatalog.TryParse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "catalog_v1.json")))!;

        static PresetCatalog Powder() => PresetCatalog.TryParse("""
            {"meta": {"version": 1},
             "manufacturers": {"1140caf6-6e02-4dcc-81df-c7197d91347d": {"name": "Maker"}},
             "materials": {"09cc7e21-ab90-4337-8fa7-814577804e15": {"name": "PA12", "materialFamily": "powder",
               "manufacturerId": "1140caf6-6e02-4dcc-81df-c7197d91347d",
               "procedureAttributes": [{"family": "powder", "attribute": "materialRefreshingRatio", "value": 50}]}}}
            """)!;

        [Test]
        public void StoresTheWholeCatalogWithItsManufacturers()
        {
            PresetCatalog catalog = Bundled();
            PresetStore.Replace(_database, catalog, [new Material3dType(Guid.NewGuid(), Material3dFamily.Filament, "PLA")]);

            List<Material3d> materials = _database.GetAllWithChildren<Material3d>(recursive: true);
            List<Printer3d> printers = _database.GetAllWithChildren<Printer3d>(recursive: true);
            Assert.That(materials.Select(m => (m.Id, m.Name, m.Manufacturer?.Name)),
                Is.EquivalentTo(catalog.Materials.Select(m => (m.Id, m.Name, m.Manufacturer?.Name))));
            Assert.That(printers.Select(p => (p.Id, p.Model, p.Manufacturer?.Name)),
                Is.EquivalentTo(catalog.Printers.Select(p => (p.Id, p.Model, p.Manufacturer?.Name))));
            Assert.That(materials.Select(m => m.Manufacturer), Has.None.Null);
            Assert.That(_database.Table<Manufacturer>().Count(), Is.EqualTo(catalog.Manufacturers.Count));
            Assert.That(_database.Table<Material3dType>().Count(), Is.EqualTo(1));
        }

        [Test]
        public void ReplacesFormerPresetsAndCanRunAgain()
        {
            _database.Insert(new Printer3d() { Id = Guid.NewGuid(), Model = "Former catalog" });
            PresetCatalog catalog = Powder();
            PresetStore.Replace(_database, catalog, []);
            PresetStore.Replace(_database, catalog, []);

            Assert.That(_database.Table<Printer3d>().Count(), Is.Zero);
            Material3d material = _database.GetAllWithChildren<Material3d>(recursive: true).Single();
            Assert.That(material.ProcedureAttributes.Single().Value, Is.EqualTo(50));
        }

        [Test]
        public void KeepsThePresetsIfWritingFails()
        {
            PresetStore.Replace(_database, Powder(), []);
            Material3dType type = new(Guid.NewGuid(), Material3dFamily.Filament, "PLA");
            Assert.Throws<SQLiteException>(() => PresetStore.Replace(_database, Bundled(), [type, type]));
            Assert.That(_database.Table<Material3d>().Single().Name, Is.EqualTo("PA12"));
        }
    }
}
