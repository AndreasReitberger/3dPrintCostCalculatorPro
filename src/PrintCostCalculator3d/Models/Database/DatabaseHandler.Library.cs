using AndreasReitberger.Models.Database.Events;
using AndreasReitberger.Print3d.SQLite.MaterialAdditions;
using AndreasReitberger.Print3d.SQLite.PrinterAdditions;
using SQLiteNetExtensionsAsync.Extensions;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace PrintCostCalculator3d.Models.Database
{
    public partial class DatabaseHandler
    {
        #region Methods

        #region Public

        #region Manufacturers
        public async Task<List<Manufacturer>> GetManufacturersWithChildrenAsync()
        {
            /*
            Tuple<List<Manufacturer>, TimeSpan?> result = await StopWatchFunctionAsync(async () => await DatabaseAsync
                .GetAllWithChildrenAsync<Manufacturer>(recursive: true));
            OnQueryFinished(new()
            {
                Table = nameof(Manufacturer),
                Duration = result?.Item2
            });
            return result?.Item1 ?? new();
            /**/
            return await DatabaseAsync
                .GetAllWithChildrenAsync<Manufacturer>(recursive: true)
                ;

        }

        public async Task<Manufacturer> GetManufacturerWithChildrenAsync(Guid id)
        {
            return await DatabaseAsync
                .GetWithChildrenAsync<Manufacturer>(id, recursive: true)
                ;
        }

        public async Task SetManufacturerWithChildrenAsync(Manufacturer manufacturer)
        {
            await DatabaseAsync
                .InsertOrReplaceWithChildrenAsync(manufacturer, recursive: true)
                ;
        }

        public async Task SetManufacturersWithChildrenAsync(List<Manufacturer> manufacturers, bool replaceExisting = true)
        {
            if (replaceExisting)
                await DatabaseAsync.InsertOrReplaceAllWithChildrenAsync(manufacturers);
            else
                await DatabaseAsync.InsertAllWithChildrenAsync(manufacturers);
        }

        public async Task<int> DeleteManufacturerAsync(Manufacturer manufacturer)
        {
            return await DatabaseAsync.DeleteAsync<Manufacturer>(manufacturer?.Id);
        }

        #endregion

        #region Suppliers
        public async Task<List<Supplier>> GetSuppliersWithChildrenAsync()
        {
            /*
            Tuple<List<Supplier>, TimeSpan?> result = await StopWatchFunctionAsync(async () => await DatabaseAsync
                .GetAllWithChildrenAsync<Supplier>(recursive: true));
            OnQueryFinished(new()
            {
                Table = nameof(Supplier),
                Duration = result?.Item2
            });
            return result?.Item1 ?? new();
            /**/
            return await DatabaseAsync
                .GetAllWithChildrenAsync<Supplier>(recursive: true)
                ;

        }

        public async Task<Supplier> GetSupplierWithChildrenAsync(Guid id)
        {
            return await DatabaseAsync
                .GetWithChildrenAsync<Supplier>(id, recursive: true)
                ;
        }

        public async Task SetSupplierWithChildrenAsync(Supplier supplier)
        {
            await DatabaseAsync
                .InsertOrReplaceWithChildrenAsync(supplier, recursive: true)
                ;
        }

        public async Task SetSuppliersWithChildrenAsync(List<Supplier> suppliers, bool replaceExisting = true)
        {
            if (replaceExisting)
                await DatabaseAsync.InsertOrReplaceAllWithChildrenAsync(suppliers);
            else
                await DatabaseAsync.InsertAllWithChildrenAsync(suppliers);
        }

        public async Task<int> DeleteSupplierAsync(Supplier supplier)
        {
            return await DatabaseAsync.DeleteAsync<Supplier>(supplier?.Id);
        }

        #endregion

        #region MaterialTypes
        public async Task<List<Material3dType>> GetMaterialTypesWithChildrenAsync()
        {
            /*
            Tuple<List<Material3dType>, TimeSpan?> result = await StopWatchFunctionAsync(async () => await DatabaseAsync
                .GetAllWithChildrenAsync<Material3dType>(recursive: true));
            OnQueryFinished(new()
            {
                Table = nameof(Material3dType),
                Duration = result?.Item2
            });
            return result?.Item1 ?? new();
            /**/
            return await DatabaseAsync
                .GetAllWithChildrenAsync<Material3dType>(recursive: true);

        }

        public List<Material3dType> GetMaterialTypes()
        {
            return Database?.Table<Material3dType>().ToList();
        }

        public async Task<Material3dType> GetMaterialTypeWithChildrenAsync(Guid id)
        {
            return await DatabaseAsync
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
            await DatabaseAsync
                .InsertOrReplaceWithChildrenAsync(materialType, recursive: true)
                ;
        }

        public int? SetMaterialType(Material3dType materialType)
        {
            Material3dType item = GetMaterialType(materialType.Id);
            return item is not null ?
                Database?.Update(materialType) :
                Database?.Insert(materialType);
        }

        public async Task SetMaterialTypesWithChildrenAsync(List<Material3dType> materialTypes, bool replaceExisting = true)
        {
            if (replaceExisting)
                await DatabaseAsync.InsertOrReplaceAllWithChildrenAsync(materialTypes);
            else
                await DatabaseAsync.InsertAllWithChildrenAsync(materialTypes);
        }

        public async Task<int> DeleteMaterialTypeAsync(Material3dType materialType)
        {
            return await DatabaseAsync.DeleteAsync<Material3dType>(materialType?.Id);
        }

        public int? DeleteMaterialType(Material3dType materialType)
        {
            return Database?.Delete<Material3dType>(materialType?.Id);
        }

        #endregion

        #region Materials
        public async Task<List<Material3d>> GetMaterialsWithChildrenAsync()
        {
            /*
            Tuple<List<Material3d>, TimeSpan?> result = await StopWatchFunctionAsync(async () => await DatabaseAsync
                .GetAllWithChildrenAsync<Material3d>(recursive: true));

            Materials = result?.Item1 ?? new();
            OnQueryFinished(new()
            {
                Table = nameof(Material3d),
                Duration = result?.Item2
            });
            /**/
            // To trigger event
            return await DatabaseAsync
                .GetAllWithChildrenAsync<Material3d>(recursive: true)
                ;
            //return Materials;
        }
        public async Task RerfreshMaterialsAsync()
        {
            Materials = await GetMaterialsWithChildrenAsync();
            OnMaterialsChanged(new()
            {
                Materials = Materials,
            });
        }

        public async Task<Material3d> GetMaterialWithChildrenAsync(Guid id)
        {
            return await DatabaseAsync
                .GetWithChildrenAsync<Material3d>(id, recursive: true)
                ;
        }

        public async Task SetMaterialWithChildrenAsync(Material3d material)
        {
            await DatabaseAsync
                .InsertOrReplaceWithChildrenAsync(material, recursive: true)
                ;
        }

        public async Task SetMaterialsWithChildrenAsync(List<Material3d> materials, bool replaceExisting = true)
        {
            if (replaceExisting)
                await DatabaseAsync.InsertOrReplaceAllWithChildrenAsync(materials);
            else
                await DatabaseAsync.InsertAllWithChildrenAsync(materials);
        }

        public async Task<int> DeleteMaterialAsync(Material3d material)
        {
            return await DatabaseAsync.DeleteAsync<Material3d>(material?.Id);
        }

        #endregion

        #region Printers
        public async Task<List<Printer3d>> GetPrintersWithChildrenAsync()
        {
            /*
            Tuple<List<Printer3d>, TimeSpan?> result = await StopWatchFunctionAsync(async () => await DatabaseAsync
                .GetAllWithChildrenAsync<Printer3d>(recursive: true));

            Printers = result?.Item1 ?? new();
            OnQueryFinished(new()
            {
                Table = nameof(Printer3d),
                Duration = result?.Item2
            });
            /**/
            return await DatabaseAsync
                .GetAllWithChildrenAsync<Printer3d>(recursive: true)
                ;
            //return Printers;
        }

        public async Task RerfreshPrintersAsync()
        {
            Printers = await GetPrintersWithChildrenAsync();
            OnPrintersChanged(new()
            {
                Printers = Printers,
            });
        }

        public async Task<Printer3d> GetPrinterWithChildrenAsync(Guid id)
        {
            return await DatabaseAsync
                .GetWithChildrenAsync<Printer3d>(id, recursive: true)
                ;
        }

        public async Task SetPrintersWithChildrenAsync(List<Printer3d> printers, bool replaceExisting = true)
        {
            if (replaceExisting)
                await DatabaseAsync.InsertOrReplaceAllWithChildrenAsync(printers);
            else
                await DatabaseAsync.InsertAllWithChildrenAsync(printers);
        }

        public async Task SetPrinterWithChildrenAsync(Printer3d printer)
        {
            if (printer?.SlicerConfig is not null)
            {
                await SetSlicerConfigWithChildrenAsync(printer.SlicerConfig).ConfigureAwait(false);
            }
            await DatabaseAsync
                .InsertOrReplaceWithChildrenAsync(printer, recursive: true)
                ;
        }

        public async Task<int> DeletePrinterAsync(Printer3d printer)
        {
            return await DatabaseAsync.DeleteAsync<Printer3d>(printer?.Id);
        }

        #endregion

        #region Maintenance
        public async Task<List<Maintenance3d>> GetMaintenancesWithChildrenAsync()
        {
            /*
            Tuple<List<Maintenance3d>, TimeSpan?> result = await StopWatchFunctionAsync(async () => await DatabaseAsync
                .GetAllWithChildrenAsync<Maintenance3d>(recursive: true));

            OnQueryFinished(new()
            {
                Table = nameof(Maintenance3d),
                Duration = result?.Item2
            });
            return result?.Item1 ?? new();
            /**/
            return await DatabaseAsync
                .GetAllWithChildrenAsync<Maintenance3d>(recursive: true)
                ;
        }

        public async Task<Maintenance3d> GetMaintenanceWithChildrenAsync(Guid id)
        {
            return await DatabaseAsync
                .GetWithChildrenAsync<Maintenance3d>(id, recursive: true)
                ;
        }

        public async Task SetMaintenanceWithChildrenAsync(Maintenance3d maintenance)
        {
            await DatabaseAsync
                .InsertOrReplaceWithChildrenAsync(maintenance, recursive: true)
                ;
        }

        public async Task SetMaintenancesWithChildrenAsync(List<Maintenance3d> maintenances, bool replaceExisting = true)
        {
            if (replaceExisting)
                await DatabaseAsync.InsertOrReplaceAllWithChildrenAsync(maintenances);
            else
                await DatabaseAsync.InsertAllWithChildrenAsync(maintenances);
        }

        public async Task<int> DeleteMaintenanceAsync(Maintenance3d maintenance)
        {
            return await DatabaseAsync.DeleteAsync<Maintenance3d>(maintenance.Id);
        }

        public async Task<int[]> DeleteMaintenancesAsync(List<Maintenance3d> maintenances)
        {
            Stack<int> results = new();
            for (int i = 0; i < maintenances?.Count; i++)
            {
                results.Push(await DatabaseAsync.DeleteAsync<Maintenance3d>(maintenances[i]?.Id));
            }
            return [.. results];
        }

        #endregion

        #region Customers
        public async Task<List<Customer3d>> GetCustomersWithChildrenAsync()
        {
            return await DatabaseAsync
                .GetAllWithChildrenAsync<Customer3d>(recursive: true)
                ;

            //return Customers;
        }
        public async Task RerfreshCustomersAsync()
        {
            Customers = await GetCustomersWithChildrenAsync();
            OnCustomersChanged(new()
            {
                Customers = Customers,
            });
        }

        public async Task<Customer3d> GetCustomerWithChildrenAsync(Guid id)
        {
            return await DatabaseAsync
                .GetWithChildrenAsync<Customer3d>(id, recursive: true)
                ;
        }

        // https://stackoverflow.com/questions/35975235/one-to-many-relationship-in-sqlite-xamarin
        public async Task SetCustomerWithChildrenAsync(Customer3d customer)
        {
            await DatabaseAsync
                .InsertOrReplaceWithChildrenAsync(customer, recursive: true)
                ;
        }

        public async Task SetCustomersWithChildrenAsync(List<Customer3d> customers, bool replaceExisting = true)
        {
            if (replaceExisting)
                await DatabaseAsync.InsertOrReplaceAllWithChildrenAsync(customers);
            else
                await DatabaseAsync.InsertAllWithChildrenAsync(customers);
        }

        public async Task<int> DeleteCustomerAsync(Customer3d customer)
        {
            return await DatabaseAsync
                .DeleteAsync<Customer3d>(customer.Id);
        }

        public async Task<int[]> DeleteCustomersAsync(List<Customer3d> customers)
        {
            Stack<int> results = new();
            for (int i = 0; i < customers?.Count; i++)
            {
                results.Push(await DatabaseAsync.DeleteAsync<Customer3d>(customers[i]?.Id));
            }
            return [.. results];
        }

        #endregion

        #region Addresses
        public async Task<List<Address>> GetAddressesWithChildrenAsync()
        {
            return await DatabaseAsync
                .QueryAsync<Address>("SELECT * FROM Addresses WHERE PrinterId IS NULL")
                ;

        }

        public async Task<Address> GetAddressWithChildrenAsync(Guid id)
        {
            return await DatabaseAsync
                .GetWithChildrenAsync<Address>(id, recursive: true)
                ;
        }

        public async Task SetAddressWithChildrenAsync(Address address)
        {
            await DatabaseAsync
                .InsertOrReplaceWithChildrenAsync(address, recursive: true)
                ;
        }

        public async Task SetAddressesWithChildrenAsync(List<Address> addresses, bool replaceExisting = true)
        {
            if (replaceExisting)
                await DatabaseAsync.InsertOrReplaceAllWithChildrenAsync(addresses);
            else
                await DatabaseAsync.InsertAllWithChildrenAsync(addresses);
        }

        public async Task<int> DeleteAddressAsync(Address address)
        {
            return await DatabaseAsync.DeleteAsync<Address>(address?.Id);
        }

        public async Task<int[]> DeleteAddressesAsync(List<Address> addresses)
        {
            Stack<int> results = new();
            for (int i = 0; i < addresses?.Count; i++)
            {
                int rowId = await DatabaseAsync.DeleteAsync<Address>(addresses[i]?.Id);
                results.Push(rowId);
            }
            return [.. results];
        }

        public async Task<int> DeleteAllAddressesAsync()
        {
            return await DatabaseAsync.ExecuteAsync("DELETE FROM Addresses WHERE PrinterId IS NULL");
        }

        #endregion

        #region Calculations
        public async Task<List<Calculation3dEnhanced>> GetCalculationsWithChildrenAsync()
        {
            List<Calculation3dEnhanced> result = [];
            await DatabaseAsync.RunInTransactionAsync(db => result = CalculationStore.Load(db));
            return result;
        }

        public async Task<Calculation3dEnhanced> GetCalculationWithChildrenAsync(Guid id)
        {
            Calculation3dEnhanced? result = null;
            await DatabaseAsync.RunInTransactionAsync(db => result = CalculationStore.Load(db, id).Single());
            return result!;
        }

        public async Task RerfreshCalculationsAsync()
        {
            Calculations = await GetCalculationsWithChildrenAsync();
            OnCalculationsChanged(new CalculationChangedDatabaseEventArgs { Calculations = Calculations });
        }

        public Task SetCalculationWithChildrenAsync(Calculation3dEnhanced calculation, bool updateList = true)
            => SetCalculationsWithChildrenAsync([calculation], updateList: updateList);

        public async Task SetCalculationsWithChildrenAsync(List<Calculation3dEnhanced> calculations, bool replaceExisting = true, bool updateList = true)
        {
            await DatabaseAsync.RunInTransactionAsync(db =>
            {
                foreach (var calculation in calculations)
                    CalculationStore.Save(db, calculation, replaceExisting);
            });
            if (updateList) await RerfreshCalculationsAsync();
        }

        public async Task<int> DeleteCalculationAsync(Calculation3dEnhanced calculation, bool updateList = true)
            => (await DeleteCalculationsAsync([calculation], updateList))[0];

        public async Task<int[]> DeleteCalculationsAsync(List<Calculation3dEnhanced> calculations, bool updateList = true)
        {
            int[] results = new int[calculations.Count];
            await DatabaseAsync.RunInTransactionAsync(db =>
            {
                for (int i = 0; i < calculations.Count; i++)
                    results[i] = CalculationStore.Delete(db, calculations[i].Id);
            });
            if (updateList) await RerfreshCalculationsAsync();
            return results;
        }

        public async Task<int> DeleteAllCalculationsAsync(bool updateList = true)
        {
            int count = 0;
            await DatabaseAsync.RunInTransactionAsync(db =>
            {
                foreach (var calc in db.Table<Calculation3dEnhanced>().ToList())
                    count += CalculationStore.Delete(db, calc.Id);
            });
            if (updateList) await RerfreshCalculationsAsync();
            return count;
        }

        #endregion

        #region CalculationProfiles
        public async Task<List<Calculation3dProfile>> GetCalculationProfilesWithChildrenAsync()
        {
            return await DatabaseAsync
                .GetAllWithChildrenAsync<Calculation3dProfile>(recursive: true)
                ;
        }

        public async Task<Calculation3dProfile> GetCalculationProfileWithChildrenAsync(Guid id)
        {
            return await DatabaseAsync
                .GetWithChildrenAsync<Calculation3dProfile>(id, recursive: true)
                ;
        }

        public async Task SetCalculationProfileWithChildrenAsync(Calculation3dProfile profile)
        {
            await DatabaseAsync
                .InsertOrReplaceWithChildrenAsync(profile, recursive: true)
                ;
        }

        public async Task SetCalculationProfilesWithChildrenAsync(List<Calculation3dProfile> profiles, bool replaceExisting = true)
        {
            if (replaceExisting)
                await DatabaseAsync.InsertOrReplaceAllWithChildrenAsync(profiles);
            else
                await DatabaseAsync.InsertAllWithChildrenAsync(profiles);
        }

        public async Task<int> DeleteCalculationProfileAsync(Calculation3dProfile profile)
        {
            return await DatabaseAsync
                .DeleteAsync<Calculation3dProfile>(profile?.Id)
                ;
        }

        public async Task<int[]> DeleteCalculationProfilesAsync(List<Calculation3dProfile> profiles)
        {
            Stack<int> results = new();
            for (int i = 0; i < profiles?.Count; i++)
            {
                int rowId = await DatabaseAsync.DeleteAsync<Calculation3dProfile>(profiles[i]?.Id);
                results.Push(rowId);
            }
            return [.. results];
        }

        public async Task<int> DeleteAllCalculationProfilesAsync()
        {
            return await DatabaseAsync
                .DeleteAllAsync<Calculation3dProfile>()
                ;
        }

        #endregion

        #region Worksteps
        public async Task<List<Workstep>> GetWorkstepsWithChildrenAsync()
        {
            Worksteps = await DatabaseAsync
                .GetAllWithChildrenAsync<Workstep>(recursive: true)
                ;
            return Worksteps;
        }

        public async Task<Workstep> GetWorkstepWithChildrenAsync(Guid id)
        {
            return await DatabaseAsync
                .GetWithChildrenAsync<Workstep>(id, recursive: true)
                ;
        }

        public async Task SetWorkstepWithChildrenAsync(Workstep workstep)
        {
            await DatabaseAsync
                .InsertOrReplaceWithChildrenAsync(workstep, recursive: true)
                ;
        }

        public async Task SetMWorkstepsWithChildrenAsync(List<Workstep> worksteps, bool replaceExisting = true)
        {
            if (replaceExisting)
                await DatabaseAsync.InsertOrReplaceAllWithChildrenAsync(worksteps);
            else
                await DatabaseAsync.InsertAllWithChildrenAsync(worksteps);
        }

        public async Task<int> DeleteWorkstepAsync(Workstep workstep)
        {
            return await DatabaseAsync.DeleteAsync<Workstep>(workstep?.Id);
        }

        #endregion

        #region Workstep Categories
        public async Task<List<WorkstepCategory>> GetWorkstepCategoriesWithChildrenAsync()
        {
            return await DatabaseAsync
                .GetAllWithChildrenAsync<WorkstepCategory>(recursive: true);
        }

        public async Task<WorkstepCategory> GetWorkstepCategoryWithChildrenAsync(Guid id)
        {
            return await DatabaseAsync
                .GetWithChildrenAsync<WorkstepCategory>(id, recursive: true)
                ;
        }
        public async Task SetWorkstepCategoryWithChildrenAsync(WorkstepCategory workstepCategory)
        {
            await DatabaseAsync
                .InsertOrReplaceWithChildrenAsync(workstepCategory, recursive: true)
                ;
        }

        public async Task SetWorkstepCategoriesWithChildrenAsync(List<WorkstepCategory> categories, bool replaceExisting = true)
        {
            if (replaceExisting)
                await DatabaseAsync.InsertOrReplaceAllWithChildrenAsync(categories);
            else
                await DatabaseAsync.InsertAllWithChildrenAsync(categories);
        }

        public async Task<int> DeleteWorkstepCategoryAsync(WorkstepCategory workstepCategory)
        {
            return await DatabaseAsync.DeleteAsync<WorkstepCategory>(workstepCategory?.Id);
        }

        #endregion

        #region Hourly Machine Rates

        public async Task<List<HourlyMachineRate>> GetHourlyMachineRatesWithChildrenAsync()
        {
            HourlyMachineRates = await DatabaseAsync
                .GetAllWithChildrenAsync<HourlyMachineRate>(recursive: true);
            return HourlyMachineRates;
        }

        public async Task<HourlyMachineRate> GetHourlyMachineRateWithChildrenAsync(Guid id)
        {
            return await DatabaseAsync
                .GetWithChildrenAsync<HourlyMachineRate>(id, recursive: true);
        }

        public async Task SetHourlyMachineRateWithChildrenAsync(HourlyMachineRate hourlyMachineRate, bool replaceExisting = true)
        {
            if (replaceExisting)
                await DatabaseAsync.InsertOrReplaceWithChildrenAsync(hourlyMachineRate, recursive: true);
            else
                await DatabaseAsync.InsertWithChildrenAsync(hourlyMachineRate);
        }

        public async Task SetHourlyMachineRatesWithChildrenAsync(List<HourlyMachineRate> hourlyMachineRates, bool replaceExisting = true)
        {
            if (replaceExisting)
                await DatabaseAsync.InsertOrReplaceAllWithChildrenAsync(hourlyMachineRates);
            else
                await DatabaseAsync.InsertAllWithChildrenAsync(hourlyMachineRates);
        }

        public async Task<int> DeleteHourlyMachineRateAsync(HourlyMachineRate hourlyMachineRate)
        {
            return await DatabaseAsync.DeleteAsync<HourlyMachineRate>(hourlyMachineRate?.Id);
        }

        #endregion

        #region Custom Addition

        public async Task<List<CustomAddition>> GetCustomAdditionsWithChildrenAsync()
        {
            return await DatabaseAsync
                .GetAllWithChildrenAsync<CustomAddition>(recursive: true)
                ;
        }

        public async Task<CustomAddition> GetCustomAdditionWithChildrenAsync(Guid id)
        {
            return await DatabaseAsync
                .GetWithChildrenAsync<CustomAddition>(id, recursive: true)
                ;
        }

        public async Task SetCustomAdditionWithChildrenAsync(CustomAddition customAddition)
        {
            await DatabaseAsync.InsertOrReplaceWithChildrenAsync(customAddition, recursive: true);
        }

        public async Task SetCustomAdditionsWithChildrenAsync(List<CustomAddition> additions, bool replaceExisting = true)
        {
            if (replaceExisting)
                await DatabaseAsync.InsertOrReplaceAllWithChildrenAsync(additions);
            else
                await DatabaseAsync.InsertAllWithChildrenAsync(additions);
        }

        public async Task<int> DeleteCustomAdditionAsync(CustomAddition customAddition)
        {
            return await DatabaseAsync.DeleteAsync<CustomAddition>(customAddition?.Id);
        }

        #endregion

        #region SlicerConfigs

        public async Task<List<Printer3dSlicerConfig>> GetSlicerConfigsWithChildrenAsync()
        {
            return await DatabaseAsync
                .GetAllWithChildrenAsync<Printer3dSlicerConfig>(recursive: true)
                ;
        }

        public async Task<Printer3dSlicerConfig> GetSlicerConfigWithChildrenAsync(Guid id)
        {
            return await DatabaseAsync
                .GetWithChildrenAsync<Printer3dSlicerConfig>(id, recursive: true)
                ;
        }

        public async Task SetSlicerConfigWithChildrenAsync(Printer3dSlicerConfig config)
        {
            await DatabaseAsync.InsertOrReplaceWithChildrenAsync(config, recursive: true);
        }

        public async Task SetSlicerConfigsWithChildrenAsync(List<Printer3dSlicerConfig> configs, bool replaceExisting = true)
        {
            if (replaceExisting)
                await DatabaseAsync.InsertOrReplaceAllWithChildrenAsync(configs);
            else
                await DatabaseAsync.InsertAllWithChildrenAsync(configs);
        }

        public async Task<int> DeleteSlicerConfigAsync(Printer3dSlicerConfig configs)
        {
            return await DatabaseAsync.DeleteAsync<Printer3dSlicerConfig>(configs?.Id);
        }

        #endregion

        #region Files
        public async Task<Dictionary<Guid, string>> GetFileLinksAsync()
        {
            var links = await DatabaseAsync.QueryAsync<FileLink>("""
                SELECT f.FileId, p.CalculationEnhancedId AS CalculationId
                FROM File3dUsages f JOIN Print3dInfos p ON p.FileId=f.Id
                JOIN Calculation3dEnhanceds c ON c.Id=p.CalculationEnhancedId
                """);
            return links.GroupBy(link => link.FileId)
                .ToDictionary(g => g.Key, g => string.Join(", ", g.Select(x => x.CalculationId).Distinct()));
        }

        private sealed class FileLink
        {
            public Guid FileId { get; set; }
            public Guid CalculationId { get; set; }
        }

        public async Task<List<File3d>> GetFilesWithChildrenAsync()
        {
            Files = await DatabaseAsync
                .GetAllWithChildrenAsync<File3d>(recursive: true)
                ;
            return Files;
        }

        public async Task<File3d> GetFileWithChildrenAsync(Guid id)
        {
            return await DatabaseAsync
                .GetWithChildrenAsync<File3d>(id, recursive: true)
                ;
        }

        public async Task SetFileWithChildrenAsync(File3d file)
        {
            await DatabaseAsync
                .InsertOrReplaceWithChildrenAsync(file, recursive: true)
                ;
        }

        public async Task SetFilesWithChildrenAsync(List<File3d> files, bool replaceExisting = true)
        {
            if (replaceExisting)
                await DatabaseAsync.InsertOrReplaceAllWithChildrenAsync(files);
            else
                await DatabaseAsync.InsertAllWithChildrenAsync(files);
        }

        public async Task<int> DeleteFileAsync(File3d file)
        {
            return await DatabaseAsync.DeleteAsync<File3d>(file?.Id);
        }

        #endregion

        #region ModelWeights
        public async Task<List<File3dWeight>> GetModalWeightAsync()
        {
            List<File3dWeight> weights = await DatabaseAsync
                .GetAllWithChildrenAsync<File3dWeight>(recursive: true)
                ;
            return weights;
        }

        public async Task<File3dWeight> GetModelWeightAsync(Guid id)
        {
            return await DatabaseAsync
                .GetWithChildrenAsync<File3dWeight>(id, recursive: true)
                ;
        }

        public async Task SetModalWeightAsync(File3dWeight weight)
        {
            await DatabaseAsync
                .InsertOrReplaceWithChildrenAsync(weight, recursive: true)
                ;
        }

        public async Task SetModelWeightsAsync(List<File3dWeight> weight, bool replaceExisting = true)
        {
            if (replaceExisting)
                await DatabaseAsync.InsertOrReplaceAllWithChildrenAsync(weight);
            else
                await DatabaseAsync.InsertAllWithChildrenAsync(weight);
        }

        public async Task<int> DeleteModelWeightAsync(File3dWeight weight)
        {
            return await DatabaseAsync.DeleteAsync<File3dWeight>(weight?.Id);
        }

        #endregion

        #region ProcedureAdditions

        public async Task<List<ProcedureAddition>> GetProcedureAdditionsWithChildrenAsync()
        {
            return await DatabaseAsync
                .GetAllWithChildrenAsync<ProcedureAddition>(recursive: true)
                ;
        }

        public async Task<ProcedureAddition> GetProcedureAdditionWithChildrenAsync(Guid id)
        {
            return await DatabaseAsync
                .GetWithChildrenAsync<ProcedureAddition>(id, recursive: true)
                ;
        }

        public async Task SetProcedureAdditionWithChildrenAsync(ProcedureAddition addition)
        {
            await DatabaseAsync.InsertOrReplaceWithChildrenAsync(addition, recursive: true);
        }

        public async Task SetProcedureAdditionsWithChildrenAsync(List<ProcedureAddition> additions, bool replaceExisting = true)
        {
            if (replaceExisting)
                await DatabaseAsync.InsertOrReplaceAllWithChildrenAsync(additions);
            else
                await DatabaseAsync.InsertAllWithChildrenAsync(additions);
        }

        public async Task<int> DeleteProcedureAdditionAsync(ProcedureAddition addition)
        {
            return await DatabaseAsync.DeleteAsync<ProcedureAddition>(addition?.Id);
        }

        #endregion

        #endregion

        #endregion
    }
}