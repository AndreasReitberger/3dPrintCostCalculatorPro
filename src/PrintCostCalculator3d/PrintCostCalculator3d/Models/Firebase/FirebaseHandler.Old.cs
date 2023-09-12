using AndreasReitberger.Print3d.SQLite.MaterialAdditions;
using Firebase.Database;
using Firebase.Database.Query;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;

namespace PrintCostCalculator3d.Models
{
    public partial class FirebaseHandlerOld
    {
        #region Variablse
        protected string authKey = FirebaseSetup.AuthKey();
        readonly string baseUri = FirebaseSetup.BaseUri();
        #endregion

        #region Instance
        static FirebaseHandlerOld _instance;
        public static FirebaseHandlerOld Instance
        {
            get => _instance;
            set
            {
                if (_instance == value) return;
                _instance = value;
            }
        }
        #endregion

        #region Constructor
        public FirebaseHandlerOld()
        {
            authKey = FirebaseSetup.AuthKey();
            baseUri = FirebaseSetup.BaseUri();
            Instance = this;
        }
        public FirebaseHandlerOld(string authenticationKey)
        {
            authKey = authenticationKey;
            Instance = this;
        }
        public FirebaseHandlerOld(string authenticationKey, string uri)
        {
            authKey = authenticationKey;
            baseUri = uri;
            Instance = this;
        }
        #endregion

        #region Public
        public async Task CheckForNewConfig()
        {
            ObservableCollection<Manufacturer> result = new();
            try
            {
                using FirebaseClient client = new(baseUri, new FirebaseOptions
                {
                    AuthTokenAsyncFactory = () => Task.FromResult(authKey)
                });
                ObservableCollection<Material3dType> materialTypes = await GetDefaultMaterialTypesAsync();
            }
            catch (Exception)
            {

            }
        }

        public async Task<ObservableCollection<Material3dType>> GetDefaultMaterialTypesAsync()
        {
            ObservableCollection<Material3dType> result = new();
            try
            {
                using FirebaseClient client = new(baseUri, new FirebaseOptions
                {
                    AuthTokenAsyncFactory = () => Task.FromResult(authKey)
                });
                ChildQuery t = client.Child("MaterialTypes");
                IReadOnlyCollection<FirebaseObject<Material3dType>> list = await t.OnceAsListAsync<Material3dType>();
                if (list != null)
                {
                    result = new ObservableCollection<Material3dType>(
                        list.Select(item => item.Object)
                        );
                }
            }
            catch (Exception)
            {
                return new ObservableCollection<Material3dType>();
            }
            return result;
        }
        public async Task AddMaterialTypesAsync(ObservableCollection<Material3dType> materialTypes)
        {
            try
            {
                using FirebaseClient client = new(baseUri, new FirebaseOptions
                {
                    AuthTokenAsyncFactory = () => Task.FromResult(authKey)
                });
                foreach (Material3dType type in materialTypes)
                {
                    try
                    {
                        await client.Child("Configuration").Child("MaterialTypes").Child(type.Material.Replace(".", " ")).PutAsync(type);
                    }
                    catch (Exception)
                    {
                        continue;
                    }

                }
            }
            catch (Exception)
            {

            }
        }

        public async Task AddDefaultManufacturerAsync(Manufacturer manufacturer)
        {
            try
            {
                using FirebaseClient client = new(baseUri, new FirebaseOptions
                {
                    AuthTokenAsyncFactory = () => Task.FromResult(authKey)
                });
                await client.Child("Manufacturers").Child(manufacturer.Name).PutAsync(manufacturer);
            }
            catch (Exception)
            {

            }
        }
        public async Task<ObservableCollection<Manufacturer>> GetDefaultManufacturersAsync()
        {
            ObservableCollection<Manufacturer> result = new();
            try
            {
                using FirebaseClient client = new(baseUri, new FirebaseOptions
                {
                    AuthTokenAsyncFactory = () => Task.FromResult(authKey)
                });
                ChildQuery t = client.Child("Manufacturers");
                IReadOnlyCollection<FirebaseObject<Manufacturer>> manufacturers = await t.OnceAsListAsync<Manufacturer>();
                if (manufacturers != null)
                {
                    result = new ObservableCollection<Manufacturer>(
                       manufacturers.Select(manufacturer => manufacturer.Object)
                       );
                }

            }
            catch (Exception)
            {

            }
            return result;
        }

        public async Task AddDefaultMaterialAsync(Material3d material)
        {
            try
            {
                using FirebaseClient client = new(baseUri, new FirebaseOptions
                {
                    AuthTokenAsyncFactory = () => Task.FromResult(authKey)
                });
                await client.Child("Materials").Child(material.Name).PutAsync(material);
            }
            catch (Exception)
            {

            }
        }
        public async Task<ObservableCollection<Material3d>> GetDefaultMaterialsAsync()
        {
            ObservableCollection<Material3d> result = new();
            try
            {
                using FirebaseClient client = new(baseUri, new FirebaseOptions
                {
                    AuthTokenAsyncFactory = () => Task.FromResult(authKey)
                });

                ChildQuery t = client.Child("Materials");
                IReadOnlyCollection<FirebaseObject<Material3d>> list = await t.OnceAsListAsync<Material3d>();
                if (list != null)
                {
                    result = new ObservableCollection<Material3d>(
                       list.Select(item => item.Object)
                       );
                }
            }
            catch (Exception)
            {

            }
            return result;
        }

        public async Task AddDefaultPrinterAsync(Printer3d printer)
        {
            try
            {
                using FirebaseClient client = new(baseUri, new FirebaseOptions
                {
                    AuthTokenAsyncFactory = () => Task.FromResult(authKey)
                });
                await client.Child("Printers").Child(printer.Name).PutAsync(printer);
            }
            catch (Exception)
            {

            }
        }
        public async Task<ObservableCollection<Printer3d>> GetDefaultPrintersAsync()
        {
            ObservableCollection<Printer3d> result = new();
            try
            {
                using FirebaseClient client = new(baseUri, new FirebaseOptions
                {
                    AuthTokenAsyncFactory = () => Task.FromResult(authKey)
                });
                ChildQuery t = client.Child("Printers");
                IReadOnlyCollection<FirebaseObject<Printer3d>> list = await t.OnceAsListAsync<Printer3d>();
                if (list != null)
                {
                    result = new ObservableCollection<Printer3d>(
                       list.Select(item => item.Object)
                       );
                }
            }
            catch (Exception)
            {

            }
            return result;
        }
        #endregion
    }
}
