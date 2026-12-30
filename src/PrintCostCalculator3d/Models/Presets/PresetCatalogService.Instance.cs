using PrintCostCalculator3d.Models.Settings;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Threading.Tasks;

namespace PrintCostCalculator3d.Models.Presets
{
    public sealed partial class PresetCatalogService
    {
        #region Variables
        // Not a secret, the catalog is public
        internal const string DatabaseUri = "https://d-print-cost-calculator-app.firebaseio.com/";
        const string CacheFileName = "preset_catalog_v1.json";
        const string BundledCatalogName = "PrintCostCalculator3d.Resources.Presets.catalog_v1.json";
        #endregion

        #region Instance
        static readonly Lazy<PresetCatalogService> _instance = new(() => new(
            new HttpClient() { BaseAddress = new Uri(DatabaseUri), Timeout = TimeSpan.FromSeconds(20) },
            Path.Combine(SettingsManager.GetSettingsLocation(), CacheFileName),
            LoadBundledCatalogAsync));

        public static PresetCatalogService Instance => _instance.Value;
        #endregion

        #region Methods
        static async Task<string?> LoadBundledCatalogAsync()
        {
            using Stream? stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(BundledCatalogName);
            if (stream is null) return null;
            using StreamReader reader = new(stream);
            return await reader.ReadToEndAsync().ConfigureAwait(false);
        }
        #endregion
    }
}
