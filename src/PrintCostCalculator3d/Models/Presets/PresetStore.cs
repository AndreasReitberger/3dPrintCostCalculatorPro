using AndreasReitberger.Print3d.SQLite.MaterialAdditions;
using SQLite;
using System.Collections.Generic;

namespace PrintCostCalculator3d.Models.Presets
{
    /// <summary>
    /// Writes the preset catalog to the presets database.
    /// </summary>
    public static class PresetStore
    {
        /// <summary>
        /// Replaces all presets, so entries which were removed from the catalog (or belong to the former one) disappear.
        /// Runs in one transaction: if it fails, the previous presets stay.
        /// </summary>
        public static void Replace(SQLiteConnection database, PresetCatalog catalog, IEnumerable<Material3dType> materialTypes) =>
            database.RunInTransaction(() =>
            {
                database.DeleteAll<Material3dProcedureAttribute>();
                database.DeleteAll<Material3d>();
                database.DeleteAll<Material3dType>();
                database.DeleteAll<Printer3d>();
                database.DeleteAll<Manufacturer>();

                database.InsertAll(catalog.Manufacturers, runInTransaction: false);
                database.InsertAll(materialTypes, runInTransaction: false);
                database.InsertAll(catalog.Materials, runInTransaction: false);
                database.InsertAll(catalog.Printers, runInTransaction: false);
                foreach (Material3d material in catalog.Materials)
                {
                    foreach (Material3dProcedureAttribute attribute in material.ProcedureAttributes) attribute.MaterialId = material.Id;
                    database.InsertAll(material.ProcedureAttributes, runInTransaction: false);
                }
            });
    }
}
