using AndreasReitberger.Print3d.Models;
using AndreasReitberger.Print3d.Models.MaterialAdditions;
using SQLiteNetExtensionsAsync.Extensions;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace PrintCostCalculator3d.Models.Database
{
    public partial class DatabasePresetsHandler
    {
        #region Methods

        #region Public

        #region Manufacturers
        public async Task<List<Manufacturer>> GetManufacturersWithChildrenAsync()
        {
            return await DatabaseAsync?
                .GetAllWithChildrenAsync<Manufacturer>(recursive: true)
                ;
        }

        public async Task<Manufacturer> GetManufacturerWithChildrenAsync(Guid id)
        {
            return await DatabaseAsync?
                .GetWithChildrenAsync<Manufacturer>(id, recursive: true)
                ;
        }

        public async Task SetManufacturerWithChildrenAsync(Manufacturer manufacturer)
        {
            await DatabaseAsync?
                .InsertOrReplaceWithChildrenAsync(manufacturer, recursive: true)
                ;
        }
        
        public async Task SetManufacturersWithChildrenAsync(List<Manufacturer> manufacturers, bool replaceExisting = true)
        {
            if (replaceExisting)
                await DatabaseAsync?.InsertOrReplaceAllWithChildrenAsync(manufacturers);
            else
                await DatabaseAsync?.InsertAllWithChildrenAsync(manufacturers);
        }
        
        public async Task<int> DeleteManufacturerAsync(Manufacturer manufacturer)
        {
            return await DatabaseAsync?.DeleteAsync(manufacturer?.Id);
        }

        #endregion

        #region MaterialTypes
        public async Task<List<Material3dType>> GetMaterialTypesWithChildrenAsync()
        {
            return await DatabaseAsync?
                .GetAllWithChildrenAsync<Material3dType>(recursive: true);
        }
        
        public List<Material3dType> GetMaterialTypes()
        {
            return Database?.Table<Material3dType>().ToList();
        }

        public async Task<Material3dType> GetMaterialTypeWithChildrenAsync(Guid id)
        {
            return await DatabaseAsync?
                .GetWithChildrenAsync<Material3dType>(id, recursive: true)
                ;
        }

        public Material3dType GetMaterialType(Guid id)
        {
            return Database?.Table<Material3dType>()
                            .Where(i => i.Id == id)
                            .FirstOrDefault();
        }

        public async Task SetMaterialTypeWithChildrenAsync(Material3dType materialType)
        {
            await DatabaseAsync?
                .InsertOrReplaceWithChildrenAsync(materialType, recursive: true)
                ;
        }
        
        public int? SetMaterialType(Material3dType materialType)
        {
            Material3dType item = GetMaterialType(materialType.Id);
            return item != null ?
                Database?.Update(materialType) :
                Database?.Insert(materialType);
        }

        public async Task SetMaterialTypesWithChildrenAsync(List<Material3dType> materialTypes, bool replaceExisting = true)
        {
            if (replaceExisting)
                await DatabaseAsync?.InsertOrReplaceAllWithChildrenAsync(materialTypes);
            else
                await DatabaseAsync?.InsertAllWithChildrenAsync(materialTypes);
        }

        public async Task<int> DeleteMaterialTypeAsync(Material3dType materialType)
        {
            return await DatabaseAsync?.DeleteAsync(materialType?.Id);
        }

        public int? DeleteMaterialType(Material3dType materialType)
        {
            return Database?.Delete(materialType?.Id);
        }

        #endregion

        #region Materials
        public async Task<List<Material3d>> GetMaterialsWithChildrenAsync()
        {
            // To trigger event
            return await DatabaseAsync?
                .GetAllWithChildrenAsync<Material3d>(recursive: true)
                ;
        }
        
        public async Task<Material3d> GetMaterialWithChildrenAsync(Guid id)
        {
            return await DatabaseAsync?
                .GetWithChildrenAsync<Material3d>(id, recursive: true)
                ;
        }
        
        public async Task SetMaterialWithChildrenAsync(Material3d material)
        {
            await DatabaseAsync?
                .InsertOrReplaceWithChildrenAsync(material, recursive: true)
                ;
        }
        
        public async Task SetMaterialsWithChildrenAsync(List<Material3d> materials, bool replaceExisting = true)
        {
            if (replaceExisting)
                await DatabaseAsync?.InsertOrReplaceAllWithChildrenAsync(materials);
            else
                await DatabaseAsync?.InsertAllWithChildrenAsync(materials);
        }
        
        public async Task<int> DeleteMaterialAsync(Material3d material)
        {
            return await DatabaseAsync?.DeleteAsync(material?.Id);
        }

        #endregion

        #region Printers
        public async Task<List<Printer3d>> GetPrintersWithChildrenAsync()
        {
            return await DatabaseAsync?
                .GetAllWithChildrenAsync<Printer3d>(recursive: true)
                ;
        }

        public async Task<Printer3d> GetPrinterWithChildrenAsync(Guid id)
        {
            return await DatabaseAsync?
                .GetWithChildrenAsync<Printer3d>(id, recursive: true)
                ;
        }

        public async Task SetPrintersWithChildrenAsync(List<Printer3d> printers, bool replaceExisting = true)
        {
            if (replaceExisting)
                await DatabaseAsync?.InsertOrReplaceAllWithChildrenAsync(printers);
            else
                await DatabaseAsync?.InsertAllWithChildrenAsync(printers);
        }
        
        public async Task SetPrinterWithChildrenAsync(Printer3d printer)
        {
            await DatabaseAsync?
                .InsertOrReplaceWithChildrenAsync(printer, recursive: true)
                ;
        }
        
        public async Task<int> DeletePrinterAsync(Printer3d printer)
        {
            return await DatabaseAsync?.DeleteAsync(printer?.Id);
        }

        #endregion

        #endregion

        #endregion
    }
}