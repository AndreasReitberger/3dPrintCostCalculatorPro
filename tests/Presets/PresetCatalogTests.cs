using NUnit.Framework;
using PrintCostCalculator3d.Models.Presets;

namespace PrintCostCalculator3d.Tests
{
    public class PresetCatalogTests
    {
        const string ManufacturerId = "1140caf6-6e02-4dcc-81df-c7197d91347d";

        static string Catalog(string materials = "", string printers = "") => $$"""
            {"meta": {"version": 3},
             "manufacturers": {"{{ManufacturerId}}": {"name": "Bambu Lab", "website": "https://bambulab.com"} },
             "materials": { {{materials}} },
             "printers": { {{printers}} } }
            """;

        [Test]
        public void ReadsMaterialWithManufacturer()
        {
            PresetCatalog? catalog = PresetCatalog.TryParse(Catalog(materials: $$"""
                "09cc7e21-ab90-4337-8fa7-814577804e15": {"name": "PA12", "manufacturerId": "{{ManufacturerId}}",
                 "materialFamily": "powder", "unit": "milliliters", "density": 1.24, "unitPrice": 29.9, "tax": 19,
                 "priceIncludesTax": false, "spoolWeight": 250, "spoolWeightUnit": "gram",
                 "procedureAttributes": [{"family": "powder", "attribute": "materialRefreshingRatio", "value": 50}]}
                """));

            Material3d material = catalog!.Materials.Single();
            Assert.That(catalog.Version, Is.EqualTo(3));
            Assert.That(material.Id, Is.EqualTo(Guid.Parse("09cc7e21-ab90-4337-8fa7-814577804e15")));
            Assert.That(material.Manufacturer?.Name, Is.EqualTo("Bambu Lab"));
            Assert.That(material.MaterialFamily, Is.EqualTo(Material3dFamily.Powder));
            Assert.That(material.Unit, Is.EqualTo(Unit.Mililiters));
            Assert.That(material.UnitPrice, Is.EqualTo(29.9));
            Assert.That(material.PriceIncludesTax, Is.False);
            Assert.That(material.PackageSize, Is.EqualTo(1), "default");
            Assert.That(material.ProcedureAttributes.Single().Attribute, Is.EqualTo(ProcedureAttribute.MaterialRefreshingRatio));
        }

        [Test]
        public void SkipsBrokenEntriesOnly()
        {
            PresetCatalog? catalog = PresetCatalog.TryParse(Catalog(printers: """
                "02e1d29d-3a86-480b-91e6-6b50a66774b1": {"model": "Good", "type": "cdlp", "materialType": "resin"},
                "02e1d29d-3a86-480b-91e6-6b50a66774b2": {"model": "Unknown type", "type": "warp"},
                "02e1d29d-3a86-480b-91e6-6b50a66774b3": {"model": "Wrong price", "price": "cheap"},
                "no-guid": {"model": "Wrong id"},
                "02e1d29d-3a86-480b-91e6-6b50a66774b4": "no object"
                """));

            Printer3d printer = catalog!.Printers.Single();
            Assert.That(printer.Model, Is.EqualTo("Good"));
            Assert.That(printer.Type, Is.EqualTo(Printer3dType.CDLP));
            Assert.That(printer.Manufacturer, Is.Null);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("null")]
        [TestCase("[]")]
        [TestCase("{\"meta\":")]
        public void ReturnsNullIfTextIsNoCatalog(string? json) => Assert.That(PresetCatalog.TryParse(json), Is.Null);

        [Test]
        public void ReadsEveryEntryOfTheBundledCatalog()
        {
            string json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "catalog_v1.json"));
            using System.Text.Json.JsonDocument document = System.Text.Json.JsonDocument.Parse(json);
            int Count(string node) => document.RootElement.GetProperty(node).EnumerateObject().Count();

            PresetCatalog catalog = PresetCatalog.TryParse(json)!;
            Assert.That(catalog.Version, Is.GreaterThan(0));
            Assert.That(catalog.Manufacturers, Has.Count.EqualTo(Count("manufacturers")));
            Assert.That(catalog.Materials, Has.Count.EqualTo(Count("materials")));
            Assert.That(catalog.Printers, Has.Count.EqualTo(Count("printers")));
            Assert.That(catalog.Materials.Select(m => m.Manufacturer), Has.None.Null);
            Assert.That(catalog.Printers.Select(p => p.Manufacturer), Has.None.Null);
        }

        [Test]
        public void CopiesGetTheirOwnId()
        {
            string json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "catalog_v1.json"));
            PresetCatalog catalog = PresetCatalog.TryParse(json)!;

            Material3d material = catalog.Materials[0];
            Material3d materialCopy = PresetCatalog.CreateCopy(material);
            Assert.That(materialCopy.Id, Is.Not.EqualTo(material.Id));
            materialCopy.Id = material.Id;
            Assert.That(materialCopy.ToString(), Is.EqualTo(material.ToString()));

            Printer3d printer = catalog.Printers[0];
            Printer3d printerCopy = PresetCatalog.CreateCopy(printer);
            Assert.That(printerCopy.Id, Is.Not.EqualTo(printer.Id));
            Assert.That(printerCopy.Name, Is.EqualTo(printer.Name));
            Assert.That(printerCopy.Volume, Is.EqualTo(printer.Volume));
        }

        [Test]
        public void MissingManufacturersAreMatchedByIdOrName()
        {
            PresetCatalog catalog = PresetCatalog.TryParse(Catalog())!;

            Assert.That(catalog.GetMissingManufacturers([]), Has.Count.EqualTo(1));
            Assert.That(catalog.GetMissingManufacturers([new() { Name = "bambu lab" }]), Is.Empty);
            Assert.That(catalog.GetMissingManufacturers([new() { Id = Guid.Parse(ManufacturerId), Name = "Renamed" }]), Is.Empty);
        }
    }
}
