using log4net;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Resources.Localization;
using System;
using System.ComponentModel;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading.Tasks;

namespace PrintCostCalculator3d.Models.Update
{
    public class Updater : INotifyPropertyChanged
    {
        #region Events
        public event PropertyChangedEventHandler? PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
        #endregion

        #region Variables
        static readonly ILog logger = LogManager.GetLogger(typeof(Updater));
        const string LatestReleaseApiUrl = "https://api.github.com/repos/AndreasReitberger/3dPrintCostCalculatorPro/releases/latest";
        static readonly HttpClient githubHttpClient = new()
        {
            Timeout = TimeSpan.FromSeconds(15)
        };
        #endregion

        #region Properties
        bool _checksForUpdates = false;
        public bool ChecksForUpdates
        {
            get => _checksForUpdates;
            set
            {
                if (_checksForUpdates != value)
                {
                    _checksForUpdates = value;
                    OnPropertyChanged();
                }
            }
        }
        #endregion

        #region Events
        public event EventHandler<UpdateAvailableArgs>? UpdateAvailable;

        protected virtual void OnUpdateAvailable(UpdateAvailableArgs e)
        {
            UpdateAvailable?.Invoke(this, e);
        }

        public event EventHandler? NoUpdateAvailable;

        protected virtual void OnNoUpdateAvailable()
        {
            NoUpdateAvailable?.Invoke(this, EventArgs.Empty);
        }

        public event EventHandler? ClientIncompatibleWithNewVersion;

        protected virtual void OnClientIncompatibleWithNewVersion()
        {
            ClientIncompatibleWithNewVersion?.Invoke(this, EventArgs.Empty);
        }

        public event EventHandler? Error;

        protected virtual void OnError()
        {
            Error?.Invoke(this, EventArgs.Empty);
        }
        #endregion

        #region Methods
        public void Check()
        {
            _ = CheckAsync();
        }

        async Task CheckAsync()
        {
            try
            {
                Version latestVersion = await GetLatestReleaseVersionAsync();
                if (ConfigurationManager.Current.OSVersion < new Version(10, 0) && latestVersion >= new Version(2, 0))
                {
                    OnClientIncompatibleWithNewVersion();
                    LogHelper.LogWarningThreadSave(logger, string.Format(Strings.EventOSIncompatibleWithNewVersionFormatedEvent, ConfigurationManager.Current.OSVersion));
                    return;
                }

                await DispatchManager.UpdateUIThreadSaveAsync(() =>
                {
                    if (latestVersion > NormalizeVersion(AssemblyManager.Current.Version))
                    {
                        OnUpdateAvailable(new UpdateAvailableArgs(latestVersion));
                    }
                    else
                    {
                        OnNoUpdateAvailable();
                    }
                });
            }
            catch (Exception exc)
            {
                OnError();
                EventManager.Instance.LogError(exc);
            }
        }

        static async Task<Version> GetLatestReleaseVersionAsync()
        {
            using HttpRequestMessage request = new(HttpMethod.Get, LatestReleaseApiUrl);
            request.Headers.UserAgent.ParseAdd("3DPrintCostCalculatorPro");
            request.Headers.Accept.ParseAdd("application/vnd.github+json");

            using HttpResponseMessage response = await githubHttpClient.SendAsync(request);
            response.EnsureSuccessStatusCode();

            using JsonDocument release = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            if (!release.RootElement.TryGetProperty("tag_name", out JsonElement tagElement))
            {
                throw new FormatException("The latest GitHub release does not contain a valid tag_name.");
            }

            string? tagName = tagElement.GetString();
            if (string.IsNullOrWhiteSpace(tagName))
            {
                throw new FormatException("The latest GitHub release does not contain a valid tag_name.");
            }

            string versionText = tagName.StartsWith("v", StringComparison.OrdinalIgnoreCase)
                ? tagName[1..]
                : tagName;

            if (!Version.TryParse(versionText, out Version? version) || version is null)
            {
                throw new FormatException($"The GitHub release tag '{tagName}' is not a valid version.");
            }

            return NormalizeVersion(version);
        }

        static Version NormalizeVersion(Version version)
        {
            return new Version(
                version.Major,
                Math.Max(version.Minor, 0),
                Math.Max(version.Build, 0),
                Math.Max(version.Revision, 0));
        }
        #endregion
    }
}
