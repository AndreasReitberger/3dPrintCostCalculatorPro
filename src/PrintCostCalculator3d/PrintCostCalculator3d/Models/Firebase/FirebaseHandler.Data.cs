using AndreasReitberger.Print3d.SQLite.MaterialAdditions;
using AndreasReitberger.Print3d.SQLite.Settings;
using CommunityToolkit.Mvvm.ComponentModel;
using Firebase.Database;
using Firebase.Database.Query;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;

namespace PrintCostCalculator3d.Models.Firebase
{
    public partial class FirebaseHandler : ObservableObject
    {
        #region Settings Sync
        public async Task<T> GetDataAsync<T>(string child)
        {
            T result = default;
            try
            {
                // Don't sync user data if logged out or for anonymous logins
                if (CurrentUser is null) return result;
                client ??= ConnectWithToken(Token);
                ChildQuery t = client
                    .Child(child)
                    ;
                string listJson = await t.OnceAsJsonAsync();
                result = JsonConvertHelper.ToObject<T>(listJson);
            }
            catch (Exception exc)
            {
                // Log error
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            return result;
        }

        /*
        public void SyncSettings<T>(DatabaseSettingsKeyValuePair value)
        {
            Task.Run(async () =>
            {
                // Don't sync user data if logged out or for anonymous logins
                if (CurrentUser is null) return;
                await AddOrUpdateAppSettingsAsync(data);
            });
        }*/
        #endregion

        #region DataOperations
        public async Task AddOrUpdateAppSettingsDictionaryAsync(Dictionary<string, Tuple<object, Type>> settings, string child = "settings")
        {
            try
            {
                // Don't sync user data if logged out or for anonymous logins
                if (CurrentUser is null || CurrentUser?.User?.IsAnonymous == true) return;
                client ??= ConnectWithToken(Token);
                await client
                    .Child("users")
                    .Child(CurrentUser.User.Uid)
                    .Child(child)
                    .PutAsync(settings);
            }
            catch (Exception exc)
            {
                // Log error
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        //public Task AddOrUpdateAppSettingsAsync(DatabaseSettingsKeyValuePair settings, string child = "settings") => AddOrUpdateAppSettingsAsync(key: settings.Key, settings: new(settings.JsonValue, settings.ValueType), child: child);
        public Task AddOrUpdateAppSettingsAsync(Tuple<string, Tuple<object, Type>> settings, string child = "settings") => AddOrUpdateAppSettingsAsync(key: settings.Item1, settings: settings.Item2, child: child);
        public async Task AddOrUpdateAppSettingsAsync(string key, Tuple<object, Type> settings, string child = "settings")
        {
            try
            {
                // Don't sync user data if logged out or for anonymous logins
                if (CurrentUser is null || CurrentUser?.User?.IsAnonymous == true) return;
                bool update = false;
                CloudSettings = await GetAppSettingsConcurrentDictionaryAsync(child: child);
                if (CloudSettings.TryGetValue(key, out Tuple<object, Type> value))
                {
                    if (!value.Equals(settings.Item2))
                    {
                        CloudSettings?.TryUpdate(key, settings, value);
                        update = true;
                    }
                }
                else
                {
                    CloudSettings?.TryAdd(key, settings);
                    update = true;
                }
                if (update)
                    // Must send always the whole dictionary, otherwise the other keys are deleted
                    await AddOrUpdateAppSettingsConcurrentDictionaryAsync(settings: CloudSettings, child: child);
            }
            catch (Exception exc)
            {
                // Log error
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        public async Task AddOrUpdateAppSettingsConcurrentDictionaryAsync(ConcurrentDictionary<string, Tuple<object, Type>> settings, string child = "settings")
        {
            try
            {
                // Don't sync user data if logged out or for anonymous logins
                if (CurrentUser is null || CurrentUser?.User?.IsAnonymous == true) return;
                client ??= ConnectWithToken(Token);
                await client
                    .Child("users")
                    .Child(CurrentUser?.User?.Uid)
                    .Child(child)
                    .PutAsync(settings);
            }
            catch (Exception exc)
            {
                // Log error
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        public async Task AddOrUpdateUserDataAsync<T>(T data, string? child = null, bool appendData = true)
        {
            try
            {
                // Don't sync user data if logged out or for anonymous logins
                if (CurrentUser is null || CurrentUser?.User?.IsAnonymous == true) return;
                client ??= ConnectWithToken(Token);
                if (appendData && data is IList enumerable)
                {
                    T? currentData = await GetUserDataAsync<T>(child);
                    if (currentData is not null && currentData is IList list)
                    {
                        foreach (object? element in list)
                        {
                            if (!enumerable.Contains(element))
                                enumerable.Add(element);
                        };
                    }
                }
                if (child is not null)
                    await client
                        .Child("users")
                        .Child(CurrentUser?.User?.Uid)
                        .Child(child)
                        .PutAsync(data);
                else
                    await client
                        .Child("users")
                        .Child(CurrentUser?.User?.Uid)
                        .PutAsync(data);
            }
            catch (Exception exc)
            {
                // Log error
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        public async Task AddOrUpdateDefaultDataAsync<T>(T data, string child, bool appendData = true)
        {
            try
            {
                // Don't sync user data if logged out or for anonymous logins
                if (CurrentUser is null) return;
                client ??= ConnectWithToken(Token);
                if (appendData && data is IList enumerable)
                {
                    T? currentData = await GetUserDataAsync<T>(child);
                    if (currentData is not null && currentData is IList list)
                    {
                        foreach (object? element in list)
                        {
                            if (!enumerable.Contains(element))
                                enumerable.Add(element);
                        };
                    }
                }
                await client
                    .Child(child)
                    .PutAsync(data);
            }
            catch (Exception exc)
            {
                // Log error
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        public async Task<Dictionary<string, Tuple<object, Type>>> GetAppSettingsDictionaryAsync(string child = "settings")
        {
            Dictionary<string, Tuple<object, Type>> result = [];
            try
            {
                // Don't sync user data if logged out or for anonymous logins
                if (CurrentUser is null || CurrentUser?.User?.IsAnonymous == true) return result;
                client ??= ConnectWithToken(Token);
                ChildQuery t = client
                    .Child("users")
                    .Child(CurrentUser?.User?.Uid)
                    .Child(child)
                    ;
                string listJson = await t.OnceAsJsonAsync();
                result = JsonConvertHelper.ToObject<Dictionary<string, Tuple<object, Type>>>(listJson);
            }
            catch (Exception exc)
            {
                // Log error
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            return result;
        }
        public async Task<ConcurrentDictionary<string, Tuple<object, Type>>> GetAppSettingsConcurrentDictionaryAsync(string child = "settings")
        {
            ConcurrentDictionary<string, Tuple<object, Type>> result = new();
            try
            {
                // Don't sync user data if logged out or for anonymous logins
                if (CurrentUser is null || CurrentUser?.User?.IsAnonymous == true) return result;
                client ??= ConnectWithToken(Token);
                ChildQuery t = client
                    .Child("users")
                    .Child(CurrentUser.User.Uid)
                    .Child(child)
                    ;
                string listJson = await t.OnceAsJsonAsync();
                result = JsonConvertHelper.ToObject<ConcurrentDictionary<string, Tuple<object, Type>>>(listJson);
            }
            catch (Exception exc)
            {
                // Log error
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            return result;
        }
        public async Task<T?> GetUserDataAsync<T>(string? child = null, string userPath = "users")
        {
            T? result = default;
            try
            {
                // Don't sync user data if logged out or for anonymous logins
                if (CurrentUser is null || CurrentUser?.User?.IsAnonymous == true) return result;
                client ??= ConnectWithToken(Token);
                ChildQuery t = child is not null ? client
                    .Child(userPath)
                    .Child(CurrentUser?.User?.Uid)
                    .Child(child)
                    : client
                    .Child(userPath)
                    .Child(CurrentUser?.User?.Uid)
                    ;
                string listJson = await t.OnceAsJsonAsync();
                result = JsonConvertHelper.ToObject<T>(listJson);
            }
            catch (Exception exc)
            {
                // Log error
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            return result;
        }
        public async Task<T?> GetDefaultDataAsync<T>(string child)
        {
            T? result = default;
            try
            {
                // Don't sync user data if logged out
                if (CurrentUser is null) return result;
                client ??= ConnectWithToken(Token);
                ChildQuery t = client
                    .Child(child)
                    ;
                string listJson = await t.OnceAsJsonAsync();
                result = JsonConvertHelper.ToObject<T>(listJson);
            }
            catch (Exception exc)
            {
                // Log error
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            return result;
        }
        #endregion

        #region User Data
        public Task AddOrUpdatePrintersAsync(List<Printer3d> printers, string child = "printers") => AddOrUpdateUserDataAsync(printers, child);
        public Task AddOrUpdateMaterialsAsync(List<Material3d> materials, string child = "materials") => AddOrUpdateUserDataAsync(materials, child);
        public Task AddOrUpdateMaterialTypesAsync(List<Material3dType> materialTypes, string child = "materials_types") => AddOrUpdateUserDataAsync(materialTypes, child);
        public Task AddOrUpdateManufacturersAsync(List<Manufacturer> manufacturers, string child = "manufacturers") => AddOrUpdateUserDataAsync(manufacturers, child);
        public Task AddOrUpdateCustomersAsync(List<Customer3d> customers, string child = "customers") => AddOrUpdateUserDataAsync(customers, child);
        public Task AddOrUpdateCalculationsAsync(List<Calculation3d> calculations, string child = "calculations") => AddOrUpdateUserDataAsync(calculations, child);
        public Task AddOrUpdateFilesAsync(List<File3d> files, string child = "files") => AddOrUpdateUserDataAsync(files, child);
        public Task AddOrUpdateWorkstepsAsync(List<Workstep> worksteps, string child = "worksteps") => AddOrUpdateUserDataAsync(worksteps, child);
        public Task AddOrUpdateWorkstepCategoriesAsync(List<WorkstepCategory> categories, string child = "workstep_categories") => AddOrUpdateUserDataAsync(categories, child);
        public Task AddOrUpdateHourlyMachineRatesAsync(List<HourlyMachineRate> hourlyMachineRates, string child = "hourlymachinerates") => AddOrUpdateUserDataAsync(hourlyMachineRates, child);
        public Task AddOrUpdateCalculationProfilesAsync(List<Calculation3dProfile> profiles, string child = "calculation_profiles") => AddOrUpdateUserDataAsync(profiles, child);
        public Task AddOrUpdateItemsAsync(List<Item3d> items, string child = "items") => AddOrUpdateUserDataAsync(items, child);

        public Task<List<Printer3d>> GetPrintersAsync(string child = "printers") => GetUserDataAsync<List<Printer3d>>(child);
        public Task<List<Material3d>> GetMaterialsAsync(string child = "materials") => GetUserDataAsync<List<Material3d>>(child);
        public Task<List<Material3dType>> GetMaterialTypesAsync(string child = "materials_types") => GetUserDataAsync<List<Material3dType>>(child);
        public Task<List<Manufacturer>> GetManufacturersAsync(string child = "manufacturers") => GetUserDataAsync<List<Manufacturer>>(child);
        public Task<List<Customer3d>> GetCustomersAsync(string child = "customers") => GetUserDataAsync<List<Customer3d>>(child);
        public Task<List<Calculation3d>> GetCalculationsAsync(string child = "calculations") => GetUserDataAsync<List<Calculation3d>>(child);
        public Task<List<File3d>> GetFilesAsync(string child = "files") => GetUserDataAsync<List<File3d>>(child);
        public Task<List<Workstep>> GetWorkstepsAsync(string child = "worksteps") => GetUserDataAsync<List<Workstep>>(child);
        public Task<List<WorkstepCategory>> GetWorkstepCategoriesAsync(string child = "workstep_categories") => GetUserDataAsync<List<WorkstepCategory>>(child);
        public Task<List<HourlyMachineRate>> GetHourlyMachineRatesAsync(string child = "hourlymachinerates") => GetUserDataAsync<List<HourlyMachineRate>>(child);
        public Task<List<Calculation3dProfile>> GetCalculationProfilesAsync(string child = "calculation_profiles") => GetUserDataAsync<List<Calculation3dProfile>>(child);
        public Task<List<Item3d>> GetItemsAsync(string child = "items") => GetUserDataAsync<List<Item3d>>(child);
        #endregion

        #region Default Data
        public async Task<FirebaseRemoteConfig> GetRemoteConfigAsync(string child = "Configuration")
        {
            FirebaseRemoteConfig result = new();
            try
            {
                // Don't sync user data if logged out or for anonymous logins
                if (CurrentUser is null) return result;
                client ??= ConnectWithToken(Token);
                ChildQuery t = client.Child(child);
                result = await t.OnceSingleAsync<FirebaseRemoteConfig>();
            }
            catch (Exception exc)
            {
                // Log error
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
                return result;
            }
            return result;
        }
        public async Task AddRemoteConfigAsync(FirebaseRemoteConfig config, string child = "Configuration")
        {
            try
            {
                // Don't sync user data if logged out or for anonymous logins
                if (CurrentUser is null) return;
                client ??= ConnectWithToken(Token);
                await client.Child(child).PutAsync(config);
            }
            catch (Exception exc)
            {
                // Log error
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        public async Task<ObservableCollection<Material3dType>> GetDefaultMaterialTypesAsync(string child = "MaterialTypes")
        {
            ObservableCollection<Material3dType> result = new();
            try
            {
                // Don't sync user data if logged out or for anonymous logins
                if (CurrentUser is null) return result;
                client ??= ConnectWithToken(Token);
                ChildQuery t = client.Child(child);
                IReadOnlyCollection<FirebaseObject<Material3dType>> list = await t.OnceAsListAsync<Material3dType>();
                if (list is not null)
                {
                    result = new ObservableCollection<Material3dType>(
                        list.Select(item => item.Object)
                        );
                }
            }
            catch (Exception exc)
            {
                // Log error
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
                return new ObservableCollection<Material3dType>();
            }
            return result;
        }
        public async Task AddDefaultMaterialTypesAsync(Material3dType materialTypes, string child = "MaterialTypes")
        {
            try
            {
                // Don't sync user data if logged out or for anonymous logins
                if (CurrentUser is null) return;
                client ??= ConnectWithToken(Token);
                await client.Child(child).Child(materialTypes.Material.Replace(".", " ")).PutAsync(materialTypes);
            }
            catch (Exception exc)
            {
                // Log error
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        public async Task<ObservableCollection<Manufacturer>> GetDefaultManufacturersAsync(string child = "Manufacturers")
        {
            ObservableCollection<Manufacturer> result = new();
            try
            {
                // Don't sync user data if logged out or for anonymous logins
                if (CurrentUser is null) return result;
                client ??= ConnectWithToken(Token);
                ChildQuery t = client.Child(child);
                IReadOnlyCollection<FirebaseObject<Manufacturer>> manufacturers = await t.OnceAsListAsync<Manufacturer>();
                if (manufacturers is not null)
                {
                    result = new ObservableCollection<Manufacturer>(
                       manufacturers.Select(manufacturer => manufacturer.Object)
                       );
                }
            }
            catch (Exception exc)
            {
                // Log error
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            return result;
        }
        public async Task<ObservableCollection<Material3d>> GetDefaultMaterialsAsync(string child = "Materials")
        {
            ObservableCollection<Material3d> result = new();
            try
            {
                // Don't sync user data if logged out or for anonymous logins
                if (CurrentUser is null) return result;
                client ??= ConnectWithToken(Token);
                ChildQuery t = client.Child(child);
                IReadOnlyCollection<FirebaseObject<Material3d>> list = await t.OnceAsListAsync<Material3d>();
                if (list is not null)
                {
                    result = new ObservableCollection<Material3d>(
                       list.Select(item => item.Object)
                       );
                }
            }
            catch (Exception exc)
            {
                // Log error
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            return result;
        }
        public async Task<ObservableCollection<Printer3d>> GetDefaultPrintersAsync(string child = "Printers")
        {
            ObservableCollection<Printer3d> result = new();
            try
            {
                // Don't sync user data if logged out or for anonymous logins
                if (CurrentUser is null) return result;
                client ??= ConnectWithToken(Token);
                ChildQuery t = client.Child(child);
                IReadOnlyCollection<FirebaseObject<Printer3d>> list = await t.OnceAsListAsync<Printer3d>();
                if (list is not null)
                {
                    result = new ObservableCollection<Printer3d>(
                       list.Select(item => item.Object)
                       );
                }
            }
            catch (Exception exc)
            {
                // Log error
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            return result;
        }

        public async Task AddDefaultMaterialTypesAsync(ObservableCollection<Material3dType> materialTypes, string child = "MaterialTypes") => await AddOrUpdateDefaultDataAsync(materialTypes, child);
        public async Task AddDefaultManufacturersAsync(ObservableCollection<Manufacturer> manufacturers, string child = "Manufacturers") => await AddOrUpdateDefaultDataAsync(manufacturers, child);
        public async Task AddDefaultMaterialsAsync(ObservableCollection<Material3d> materials, string child = "Materials") => await AddOrUpdateDefaultDataAsync(materials, child);
        public async Task AddDefaultPrintersAsync(ObservableCollection<Printer3d> printers, string child = "Printers") => await AddOrUpdateDefaultDataAsync(printers, child);

        #endregion
    }
}