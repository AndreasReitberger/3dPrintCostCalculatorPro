using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace PrintCostCalculator3d.Models.Presets
{
    /// <summary>
    /// Loads the preset catalog: bundled snapshot, cached download and the published version.
    /// The catalog is public, so neither a login nor the Firebase SDK is needed.
    /// </summary>
    /// <param name="client">The client, its base address is the Realtime Database</param>
    /// <param name="cacheFilePath">Where the last download is kept for offline use</param>
    /// <param name="loadBundledCatalog">Loads the snapshot which is shipped with the app</param>
    public sealed partial class PresetCatalogService(HttpClient client, string cacheFilePath, Func<Task<string?>> loadBundledCatalog)
    {
        #region Variables
        /// <summary>
        /// Path of the catalog in the database (and its format version).
        /// </summary>
        const string CatalogPath = "presets/v1";

        readonly SemaphoreSlim _lock = new(1, 1);
        bool _isLoaded;
        bool _isChecked;
        #endregion

        #region Properties
        public PresetCatalog Current { get; private set; } = PresetCatalog.Empty;
        #endregion

        #region Methods
        /// <summary>
        /// Loads the newer one of the cached and the bundled catalog. Works offline.
        /// </summary>
        public async Task<PresetCatalog> LoadLocalAsync()
        {
            await _lock.WaitAsync().ConfigureAwait(false);
            try
            {
                await EnsureLoadedAsync().ConfigureAwait(false);
                return Current;
            }
            finally
            {
                _lock.Release();
            }
        }

        /// <summary>
        /// Downloads the published catalog if it is newer than the local one.
        /// Throws if the database cannot be reached; <see cref="Current"/> stays usable then.
        /// </summary>
        /// <param name="force">Also checks if this was already done since the app was started</param>
        public async Task<PresetCatalog> RefreshAsync(bool force = false)
        {
            await _lock.WaitAsync().ConfigureAwait(false);
            try
            {
                await EnsureLoadedAsync().ConfigureAwait(false);
                if (_isChecked && !force) return Current;

                long version = PresetCatalog.ParseVersion(await client.GetStringAsync($"{CatalogPath}/meta.json").ConfigureAwait(false));
                if (version > Current.Version)
                {
                    string json = await client.GetStringAsync($"{CatalogPath}.json").ConfigureAwait(false);
                    if (PresetCatalog.TryParse(json) is PresetCatalog catalog)
                    {
                        Current = catalog;
                        await WriteCacheAsync(json).ConfigureAwait(false);
                    }
                }
                _isChecked = true;
                return Current;
            }
            finally
            {
                _lock.Release();
            }
        }

        async Task EnsureLoadedAsync()
        {
            if (_isLoaded) return;
            PresetCatalog? cached = PresetCatalog.TryParse(await ReadCacheAsync().ConfigureAwait(false));
            PresetCatalog? bundled = PresetCatalog.TryParse(await loadBundledCatalog().ConfigureAwait(false));
            // An app update can bring a newer snapshot than the last download
            Current = (cached?.Version ?? -1) >= (bundled?.Version ?? -1)
                ? cached ?? PresetCatalog.Empty
                : bundled ?? PresetCatalog.Empty;
            _isLoaded = true;
        }

        async Task<string?> ReadCacheAsync()
        {
            try
            {
                return File.Exists(cacheFilePath) ? await File.ReadAllTextAsync(cacheFilePath).ConfigureAwait(false) : null;
            }
            catch (Exception exc) when (exc is IOException or UnauthorizedAccessException)
            {
                // The bundled catalog is used instead
                return null;
            }
        }

        async Task WriteCacheAsync(string json)
        {
            try
            {
                if (Path.GetDirectoryName(cacheFilePath) is { Length: > 0 } directory)
                    Directory.CreateDirectory(directory);
                // Written next to it and renamed, so a crash never leaves half a file
                string tempFilePath = $"{cacheFilePath}.tmp";
                await File.WriteAllTextAsync(tempFilePath, json).ConfigureAwait(false);
                File.Move(tempFilePath, cacheFilePath, overwrite: true);
            }
            catch (Exception exc) when (exc is IOException or UnauthorizedAccessException)
            {
                // Without cache, the catalog is downloaded again after the next start
            }
        }
        #endregion
    }
}
