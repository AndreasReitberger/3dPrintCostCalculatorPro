using Newtonsoft.Json;
using PrintCostCalculator3d.Models.Presets;
using PrintCostCalculator3d.Models.Settings;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;

namespace PrintCostCalculator3d.Models.Firebase
{
    public partial class FirebaseRemoteConfig
    {
        #region Variables
        const string CacheFileName = "remote_config.json";

        static readonly Lazy<RemoteConfigService<FirebaseRemoteConfig>> _service = new(() => new(
            new HttpClient() { BaseAddress = new Uri(PresetCatalogService.DatabaseUri), Timeout = TimeSpan.FromSeconds(20) },
            Path.Combine(SettingsManager.GetSettingsLocation(), CacheFileName),
            JsonConvert.DeserializeObject<FirebaseRemoteConfig>));
        #endregion

        #region Methods
        /// <summary>
        /// Loads the published configuration. Needs no login.
        /// </summary>
        /// <returns>The last known configuration if the download fails, the default values if there is none</returns>
        public static async Task<FirebaseRemoteConfig> LoadAsync()
        {
            try
            {
                return await _service.Value.RefreshAsync().ConfigureAwait(false) ?? new();
            }
            catch (Exception exc)
            {
                // Log error
                EventManager.Instance.LogError(exc);
                return await _service.Value.LoadLocalAsync().ConfigureAwait(false) ?? new();
            }
        }
        #endregion
    }
}
