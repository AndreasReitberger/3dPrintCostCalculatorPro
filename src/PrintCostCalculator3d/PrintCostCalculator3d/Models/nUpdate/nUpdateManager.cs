using nUpdate.Updating;
using PrintCostCalculator3d.Models.Update;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace PrintCostCalculator3d.Models.nUpdate
{
    [Obsolete]
    public class NUpdateManager : INotifyPropertyChanged
    {
        #region SingleInstance
        static NUpdateManager _instance;
        public static NUpdateManager Instance
        {
            get
            {
                if (_instance == null)
                    _instance = new NUpdateManager();
                return _instance;
            }
        }
        #endregion

        #region NotifyPropertyChanged
        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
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

        bool _includeAlphaVersions = false;
        public bool IncludeAlphaVersions
        {
            get => _includeAlphaVersions;
            set
            {
                if (_includeAlphaVersions != value)
                {
                    _includeAlphaVersions = value;
                    if (Manager != null)
                        Manager.IncludeAlpha = value;
                    OnPropertyChanged();
                }
            }
        }

        bool _includeBetaVersions = false;
        public bool IncludeBetaVersions
        {
            get => _includeBetaVersions;
            set
            {
                if (_includeBetaVersions != value)
                {
                    _includeBetaVersions = value;
                    if (Manager != null)
                        Manager.IncludeBeta = value;
                    OnPropertyChanged();
                }
            }
        }
        /**/
        UpdateManager _manager;
        public UpdateManager Manager
        {
            get => _manager;
            set
            {
                if (_manager == value) return;
                _manager = value;
                OnPropertyChanged();
            }
        }
        /*
        UpdaterUI _ui;
        public UpdaterUI UI
        { 
            get => _ui; 
            set
            {
                if (_ui == value) return;
                _ui = value;
                OnPropertyChanged();
            }
        }
        */
        #endregion

        #region EvemtHandlers
        public event EventHandler<UpdateAvailableArgs> UpdateAvailable;

        protected virtual void OnUpdateAvailable(UpdateAvailableArgs e)
        {
            UpdateAvailable?.Invoke(this, e);
        }

        public event EventHandler NoUpdateAvailable;

        protected virtual void OnNoUpdateAvailable()
        {
            NoUpdateAvailable?.Invoke(this, EventArgs.Empty);
        }

        public event EventHandler ClientIncompatibleWithNewVersion;

        protected virtual void OnClientIncompatibleWithNewVersion()
        {
            ClientIncompatibleWithNewVersion?.Invoke(this, EventArgs.Empty);
        }

        public event EventHandler Error;

        protected virtual void OnError()
        {
            Error?.Invoke(this, EventArgs.Empty);
        }
        #endregion

        public NUpdateManager()
        {
            Manager = new UpdateManager(new Uri("https://shatter-box.com/updater/3dprintcostcalculator2/updates.json"),
                "<RSAKeyValue><Modulus>nL3NMpdjYy7jYOFogFDHktZ5lqwBTQwLd3AkLZImZEBr8upNqrzb3kwx5Iz3GbSW5onQyJOvqnb/3yu96dcIhCyR6KkGA0NsfK9IR/ZGOFLRmuye4d5R1d8rpTzr7bPta1SZ2PI6ppG05oOjqk+26leyTj/YwXFwnciFIJnSpTwALDHKulBTRqSvOA1nN5rfzDZPczmVJoh7AO+QofAtsXutEhE2yl8/nGmi6pmAxmho8qhTIymGXhz3lMr0EE7rPA+GhQZaSxtwT2Wr0fZfiIIgLKxYD1/NqpB0ebF0ZGpMjVKz3FpzyvrTZOJZ0SXIU9oyEwwVe4eF43LJT5njPXIOvD4rOhqrR6opch9UGgRE4leB+05ZaK2khR0A0RgBZ+swebtw711Ym2UumXRsETQsWpXSyRUrZEm3cVtOlT0UYRon8M8zq0n+tsfPPeLdQ5LpvtkHgdl/n/vNPxEWSXxxjA0uYXK57ILl5szkamXCSzXrfMOwBr+pgDkqQkpossRqfUErSi8CUW34ljdUuZtz54UgOKsq6Xo4hxza8UO1fLw+TAV/l9A+l7eJ8TLx1JHFkpECWyVXLqaNRMV5f78+g21zKXNKNzxeWCa9ffliphhncj1Bk74h5/nqpjiZR/wmSoCXJxgjqIhpgkC+/GHLG6Z2ReqIBmHsPLHFlw6XESNTPCQrr2ceBaz+MPT084w82ebsVt7PVa9wnNaWLuflv0ziPsMARFHHTwuFLddqF3/miObsB+mUwPPXbKDJOlbtyVLxqPYmVVqE8NDr96z3EGPCyCMnbtc/CaFAM7/93jlfYH6MTEo09QJhbyzh8hXZY0SzG6XW5t1yAgffpJY4D/cKGlYvpLBB4Ne03Uy3lA0wfJ4/ICSXle3IntnK9m6oC8x0oRVzxIslcmFNEW9lCDIv+hwP3GfDplgSwwH9ehC1IkpGcjezaxfvJ/P8U1/9RyoC5shI1bYZ6lOamWZ/y5ic/6g18k1Y/JQ59XRE4v7PuNPkT/ejfMk6gtCSudrgdyi0X99K26ETTq1EIrsSCWfniQPD4NCdkF3e1ZKrP3gKNUiZfyLa//Q8bBnPtpcDxwVFoCC4ciB2a6oMiA6eO+tQ88KmPGsiheVYdhBacXR289GkSMpqzR8H0MkMKOnQfQA+79crzXy4S/oCLO2xcVjIzU2FxjCAKrNSqup34fFMkH/Z7ofOug4xoKNsLBYObf7SKmEqRCRNPnT4CpjwKko79c4G3pTrFNUBB5KjwvyuuLC5MJL3vJ4kBIoQbgTykwh2l2qO9jiQkA02zv2vWS+0Pin89JCZ9b+0bVOPjAxtc/tY+qM/ICkPziTPZZnNeR9oi4DBRVlVYjh6dQ==</Modulus><Exponent>AQAB</Exponent></RSAKeyValue>",
                new CultureInfo("en"))
            {
                IncludeBeta = IncludeBetaVersions,
                IncludeAlpha = IncludeAlphaVersions
            };
            //UI = new UpdaterUI(Manager, SynchronizationContext.Current);         
        }

        #region Methods

        #region Public

        public void SearchForUpdates()
        {
            try
            {
                if (ChecksForUpdates) return;
                ChecksForUpdates = true;
                var updateAvailable = Manager.SearchForUpdates();
                if (updateAvailable)
                {
                    Version newVersion = GetHighestVersion();
                    OnUpdateAvailable(new UpdateAvailableArgs(newVersion));
                }
                else
                    OnNoUpdateAvailable();
                ChecksForUpdates = false;
            }
            catch (Exception)
            {
                OnError();
            }
        }
        public async Task SearchForUpdatesAsync()
        {
            try
            {
                if (ChecksForUpdates) return;
                ChecksForUpdates = true;
                var updateAvailable = await Manager.SearchForUpdatesAsync();
                if (updateAvailable)
                {
                    Version newVersion = GetHighestVersion();
                    OnUpdateAvailable(new UpdateAvailableArgs(newVersion));
                }
                else
                    OnNoUpdateAvailable();
                ChecksForUpdates = false;
            }
            catch (Exception)
            {
                OnError();
            }
        }
        [Obsolete("Not supported on net7")]
        public void ShowUpdateUi()
        {
            /*
            if(UI != null)
                UI.ShowUserInterface();
            */
        }
        #endregion

        #region Private

        Version GetHighestVersion()
        {
            Version v = new(0, 0, 0, 0);
            try
            {
                if (Manager.PackageConfigurations.Count() > 0)
                {
                    string highestVersion = Manager.PackageConfigurations
                                .OrderBy(package => package.VersionId)
                                .Last()
                                .LiteralVersion;
                    if (!string.IsNullOrEmpty(highestVersion))
                    {
                        // remove any non numeric
                        string cleaned = Regex.Replace(highestVersion, "[^0-9.]", string.Empty);
                        v = new Version(cleaned);
                    }
                }
            }
            catch (Exception)
            {

            }
            return v;
        }

        #endregion

        #endregion
    }
}
