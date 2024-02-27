using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;

[assembly: SupportedOSPlatform("windows")]
[assembly: log4net.Config.XmlConfigurator(ConfigFile = "log4net.config", Watch = true)]
[assembly: AssemblyTitle("3D Print Cost Calculator 2.0")]
[assembly: AssemblyDescription("A powerful tool to calculate your 3d print costs!")]
[assembly: AssemblyProduct("PrintCostCalculator2")]
[assembly: ComVisible(false)]
[assembly: ThemeInfo(
    ResourceDictionaryLocation.None,
    ResourceDictionaryLocation.SourceAssembly
)]
