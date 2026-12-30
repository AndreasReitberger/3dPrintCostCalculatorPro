using AndreasReitberger.Print3d.Core.Enums;
using AndreasReitberger.Print3d.SQLite;
using AndreasReitberger.Print3d.SQLite.MaterialAdditions;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace PrintCostCalculator3d.Models.Presets
{
    /// <summary>
    /// The catalog of manufacturers, materials and printers which is shared with the Flutter and the MAUI app.
    /// See docs/preset-catalog.md for the layout.
    /// </summary>
    public sealed class PresetCatalog
    {
        #region Properties
        public static PresetCatalog Empty { get; } = new();

        /// <summary>
        /// Raised with every change of the published catalog.
        /// </summary>
        public long Version { get; private init; }

        public List<Manufacturer> Manufacturers { get; private init; } = [];
        public List<Material3d> Materials { get; private init; } = [];
        public List<Printer3d> Printers { get; private init; } = [];
        #endregion

        #region Parsing
        /// <summary>
        /// Reads the JSON of the catalog. Entries that cannot be read are skipped, so one broken entry
        /// does not hide the whole catalog.
        /// </summary>
        /// <returns>The catalog, or <c>null</c> if the text is not a catalog</returns>
        public static PresetCatalog? TryParse(string? json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try
            {
                using JsonDocument document = JsonDocument.Parse(json);
                JsonElement root = document.RootElement;
                if (root.ValueKind != JsonValueKind.Object) return null;

                Dictionary<Guid, Manufacturer> manufacturers = ReadEntries(root, "manufacturers", ReadManufacturer)
                    .ToDictionary(manufacturer => manufacturer.Id);
                return new()
                {
                    Version = root.TryGetProperty("meta", out JsonElement meta) ? ReadVersion(meta) : 0,
                    Manufacturers = [.. manufacturers.Values.OrderBy(m => m.Name, StringComparer.OrdinalIgnoreCase)],
                    Materials = [.. ReadEntries(root, "materials", (id, entry) => ReadMaterial(id, entry, manufacturers))
                        .OrderBy(m => $"{m.Manufacturer?.Name} {m.Name}", StringComparer.OrdinalIgnoreCase)],
                    Printers = [.. ReadEntries(root, "printers", (id, entry) => ReadPrinter(id, entry, manufacturers))
                        .OrderBy(p => $"{p.Manufacturer?.Name} {p.Model}", StringComparer.OrdinalIgnoreCase)],
                };
            }
            catch (JsonException)
            {
                return null;
            }
        }

        /// <summary>
        /// Reads the version of the `meta` node.
        /// </summary>
        public static long ParseVersion(string json)
        {
            using JsonDocument document = JsonDocument.Parse(json);
            return ReadVersion(document.RootElement);
        }

        static long ReadVersion(JsonElement meta) =>
            meta.ValueKind == JsonValueKind.Object
            && meta.TryGetProperty("version", out JsonElement version)
            && version.ValueKind == JsonValueKind.Number
            && version.TryGetInt64(out long value) ? value : 0;

        static List<T> ReadEntries<T>(JsonElement root, string node, Func<Guid, JsonElement, T> read) where T : class
        {
            Dictionary<Guid, T> result = [];
            if (!root.TryGetProperty(node, out JsonElement entries) || entries.ValueKind != JsonValueKind.Object)
                return [];
            foreach (JsonProperty entry in entries.EnumerateObject())
            {
                if (entry.Value.ValueKind != JsonValueKind.Object || !Guid.TryParse(entry.Name, out Guid id))
                    continue;
                try
                {
                    result[id] = read(id, entry.Value);
                }
                catch (Exception exc) when (exc is FormatException or InvalidOperationException)
                {
                    // Skip the broken entry only
                }
            }
            return [.. result.Values];
        }

        static Manufacturer ReadManufacturer(Guid id, JsonElement entry) => new()
        {
            Id = id,
            Name = ReadString(entry, "name"),
            Website = ReadString(entry, "website"),
            CountryCode = ReadString(entry, "countryCode"),
            Note = ReadString(entry, "note"),
            IsActive = ReadBool(entry, "isActive", true),
        };

        static Material3d ReadMaterial(Guid id, JsonElement entry, Dictionary<Guid, Manufacturer> manufacturers)
        {
            Manufacturer? manufacturer = FindManufacturer(entry, manufacturers);
            return new()
            {
                Id = id,
                Name = ReadString(entry, "name"),
                SKU = ReadString(entry, "sku"),
                Unit = ReadEnum(entry, "unit", Unit.Kilogram),
                PackageSize = ReadDouble(entry, "packageSize", 1),
                Density = ReadDouble(entry, "density", 1),
                FactorLToKg = ReadDouble(entry, "factorLToKg", 1),
                MaterialFamily = ReadEnum(entry, "materialFamily", Material3dFamily.Filament),
                ProcedureAttributes = ReadProcedureAttributes(entry),
                Manufacturer = manufacturer,
                ManufacturerId = manufacturer?.Id ?? Guid.Empty,
                UnitPrice = ReadDouble(entry, "unitPrice"),
                Tax = ReadDouble(entry, "tax"),
                PriceIncludesTax = ReadBool(entry, "priceIncludesTax", true),
                Uri = ReadString(entry, "uri"),
                ColorCode = ReadString(entry, "colorCode"),
                Note = ReadString(entry, "note"),
                SafetyDatasheet = ReadString(entry, "safetyDatasheet"),
                TechnicalDatasheet = ReadString(entry, "technicalDatasheet"),
                SpoolWeight = ReadDouble(entry, "spoolWeight", 200),
                SpoolWeightUnit = ReadEnum(entry, "spoolWeightUnit", Unit.Gram),
            };
        }

        static Printer3d ReadPrinter(Guid id, JsonElement entry, Dictionary<Guid, Manufacturer> manufacturers)
        {
            Manufacturer? manufacturer = FindManufacturer(entry, manufacturers);
            return new()
            {
                Id = id,
                Model = ReadString(entry, "model"),
                Type = ReadEnum(entry, "type", Printer3dType.FDM),
                MaterialType = ReadEnum(entry, "materialType", Material3dFamily.Filament),
                Manufacturer = manufacturer,
                ManufacturerId = manufacturer?.Id ?? Guid.Empty,
                Price = ReadDouble(entry, "price"),
                Tax = ReadDouble(entry, "tax"),
                PriceIncludesTax = ReadBool(entry, "priceIncludesTax", true),
                Uri = ReadString(entry, "uri"),
                PowerConsumption = ReadDouble(entry, "powerConsumption"),
                Width = ReadDouble(entry, "width", 1),
                Depth = ReadDouble(entry, "depth", 1),
                Height = ReadDouble(entry, "height", 1),
                Note = ReadString(entry, "note"),
            };
        }

        static List<Material3dProcedureAttribute> ReadProcedureAttributes(JsonElement entry)
        {
            if (!TryGetValue(entry, "procedureAttributes", out JsonElement attributes)) return [];
            return [.. attributes.EnumerateArray().Select(attribute => new Material3dProcedureAttribute()
            {
                Family = ReadEnum(attribute, "family", Material3dFamily.Filament),
                Attribute = ReadEnum(attribute, "attribute", ProcedureAttribute.NozzleTemperature),
                Value = ReadDouble(attribute, "value"),
            })];
        }

        static Manufacturer? FindManufacturer(JsonElement entry, Dictionary<Guid, Manufacturer> manufacturers) =>
            Guid.TryParse(ReadString(entry, "manufacturerId"), out Guid id) ? manufacturers.GetValueOrDefault(id) : null;

        static bool TryGetValue(JsonElement entry, string key, out JsonElement value) =>
            entry.TryGetProperty(key, out value) && value.ValueKind != JsonValueKind.Null;

        static string ReadString(JsonElement entry, string key) =>
            TryGetValue(entry, key, out JsonElement value) ? value.GetString() ?? string.Empty : string.Empty;

        static double ReadDouble(JsonElement entry, string key, double fallback = 0) =>
            TryGetValue(entry, key, out JsonElement value) ? value.GetDouble() : fallback;

        static bool ReadBool(JsonElement entry, string key, bool fallback) =>
            TryGetValue(entry, key, out JsonElement value) ? value.GetBoolean() : fallback;

        static T ReadEnum<T>(JsonElement entry, string key, T fallback) where T : struct, Enum
        {
            if (!TryGetValue(entry, key, out JsonElement value)) return fallback;
            string name = value.GetString() ?? string.Empty;
            // The C# enum misses an 'l' in this name
            if (typeof(T) == typeof(Unit) && name == "milliliters") name = nameof(Unit.Mililiters);
            foreach (T item in Enum.GetValues<T>())
            {
                if (string.Equals(item.ToString(), name, StringComparison.OrdinalIgnoreCase)) return item;
            }
            throw new FormatException($"Unknown {typeof(T).Name} '{name}'");
        }
        #endregion

        #region Use of entries
        /// <summary>
        /// Copies a preset with an id of its own, so that the same preset can be used more than once.
        /// </summary>
        public static Material3d CreateCopy(Material3d preset) => new()
        {
            Name = preset.Name,
            SKU = preset.SKU,
            Unit = preset.Unit,
            PackageSize = preset.PackageSize,
            Density = preset.Density,
            FactorLToKg = preset.FactorLToKg,
            MaterialFamily = preset.MaterialFamily,
            ProcedureAttributes = [.. preset.ProcedureAttributes.Select(attribute => new Material3dProcedureAttribute()
            {
                Family = attribute.Family,
                Attribute = attribute.Attribute,
                Value = attribute.Value,
            })],
            Manufacturer = preset.Manufacturer,
            ManufacturerId = preset.ManufacturerId,
            UnitPrice = preset.UnitPrice,
            Tax = preset.Tax,
            PriceIncludesTax = preset.PriceIncludesTax,
            Uri = preset.Uri,
            ColorCode = preset.ColorCode,
            Note = preset.Note,
            SafetyDatasheet = preset.SafetyDatasheet,
            TechnicalDatasheet = preset.TechnicalDatasheet,
            SpoolWeight = preset.SpoolWeight,
            SpoolWeightUnit = preset.SpoolWeightUnit,
        };

        /// <inheritdoc cref="CreateCopy(Material3d)"/>
        public static Printer3d CreateCopy(Printer3d preset) => new()
        {
            Model = preset.Model,
            Type = preset.Type,
            MaterialType = preset.MaterialType,
            Manufacturer = preset.Manufacturer,
            ManufacturerId = preset.ManufacturerId,
            Price = preset.Price,
            Tax = preset.Tax,
            PriceIncludesTax = preset.PriceIncludesTax,
            Uri = preset.Uri,
            PowerConsumption = preset.PowerConsumption,
            Width = preset.Width,
            Depth = preset.Depth,
            Height = preset.Height,
            Note = preset.Note,
        };

        /// <summary>
        /// Finds a manufacturer by its id, or by its name if it was created by the user.
        /// </summary>
        public static Manufacturer? FindManufacturer(IEnumerable<Manufacturer> manufacturers, Manufacturer manufacturer) =>
            manufacturers.FirstOrDefault(m => m.Id == manufacturer.Id)
            ?? manufacturers.FirstOrDefault(m => string.Equals(m.Name, manufacturer.Name, StringComparison.OrdinalIgnoreCase));

        /// <summary>
        /// The manufacturers of the catalog which are not part of <paramref name="existing"/>.
        /// </summary>
        public List<Manufacturer> GetMissingManufacturers(IReadOnlyCollection<Manufacturer> existing) =>
            [.. Manufacturers.Where(manufacturer => FindManufacturer(existing, manufacturer) is null)];
        #endregion
    }
}
