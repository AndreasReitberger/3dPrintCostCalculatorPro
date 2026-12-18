using System.IO;
using System.Reflection;
using System.Security.Principal;

namespace PrintCostCalculator3d.Models.Settings
{
    [SupportedOSPlatform("windows")]
    public static class ConfigurationManager
    {
        static ConfigurationInfo? _current;

        public static ConfigurationInfo Current
        {
            get => _current ?? throw new InvalidOperationException("Configuration has not been detected.");
            private set => _current = value;
        }

        public static void Detect()
        {
            string applicationLocation = Assembly.GetExecutingAssembly().Location;

            Current = new ConfigurationInfo
            {
                IsAdmin = new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator),
                ExecutionPath = Path.GetDirectoryName(applicationLocation) ?? string.Empty,
                ApplicationFullName = applicationLocation,
                ApplicationName = Path.GetFileNameWithoutExtension(Path.GetFileName(applicationLocation)),
                OSVersion = System.Environment.OSVersion.Version
            };
        }
    }
}
