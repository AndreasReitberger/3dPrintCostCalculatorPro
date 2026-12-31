using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace PrintCostCalculator3d.Models.RemoteConfig
{
    /// <summary>
    /// Loads the public configuration of the app: the last download, then the published version. Needs no login.
    /// </summary>
    /// <param name="client">The client, its base address is the Realtime Database</param>
    /// <param name="cacheFilePath">Where the last download is kept for offline use</param>
    /// <param name="parse">Reads the json, returns <c>null</c> or throws if it is not valid</param>
    public sealed class RemoteConfigService<T>(HttpClient client, string cacheFilePath, Func<string, T?> parse) where T : class
    {
        // Publicly readable, see `docs/remote-config.md`
        const string ConfigPath = "Configuration.json";

        readonly SemaphoreSlim _lock = new(1, 1);
        T? _current;
        string? _json;

        /// <returns>The last download, <c>null</c> if there is none. Works offline.</returns>
        public async Task<T?> LoadLocalAsync()
        {
            await _lock.WaitAsync().ConfigureAwait(false);
            try
            {
                return await EnsureLoadedAsync().ConfigureAwait(false);
            }
            finally { _lock.Release(); }
        }

        /// <summary>Downloads the configuration. Throws if this fails, the last one stays usable then.</summary>
        /// <returns>The same instance as before if nothing has changed</returns>
        public async Task<T?> RefreshAsync()
        {
            await _lock.WaitAsync().ConfigureAwait(false);
            try
            {
                await EnsureLoadedAsync().ConfigureAwait(false);
                string json = await client.GetStringAsync(ConfigPath).ConfigureAwait(false);
                if (json == _json || parse(json) is not T config) return _current;
                (_current, _json) = (config, json);
                await WriteCacheAsync(json).ConfigureAwait(false);
                return _current;
            }
            finally { _lock.Release(); }
        }

        async Task<T?> EnsureLoadedAsync()
        {
            if (_current is not null) return _current;
            try
            {
                if (File.Exists(cacheFilePath))
                {
                    string json = await File.ReadAllTextAsync(cacheFilePath).ConfigureAwait(false);
                    _current = parse(json);
                    if (_current is not null) _json = json;
                }
            }
            catch (Exception)
            {
                // Not readable, it is downloaded again
            }
            return _current;
        }

        async Task WriteCacheAsync(string json)
        {
            try
            {
                if (Path.GetDirectoryName(cacheFilePath) is { Length: > 0 } directory)
                    Directory.CreateDirectory(directory);
                // Written next to it and renamed, so a crash never leaves half a file
                string temp = $"{cacheFilePath}.tmp";
                await File.WriteAllTextAsync(temp, json).ConfigureAwait(false);
                File.Move(temp, cacheFilePath, overwrite: true);
            }
            catch (Exception exc) when (exc is IOException or UnauthorizedAccessException)
            {
                // Without the cache it is downloaded again after the next start
            }
        }
    }
}
