using nUpdate.Core;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;

[assembly: AssemblyTitle("3D Print Cost Calculator 2.0")]
[assembly: AssemblyDescription("A software tool to calculate the best price for your next 3D print job!")]
[assembly: AssemblyConfiguration("")]
[assembly: AssemblyCompany("Andreas Reitberger Kleinunternehmen")]
[assembly: AssemblyProduct("3D Print Cost Calculator 2.0")]
[assembly: AssemblyCopyright("Copyright © Andreas Reitberger 2019-2022")]
[assembly: AssemblyTrademark("Andreas Reitberger")]
[assembly: AssemblyCulture("")]
[assembly: ComVisible(false)]
[assembly: ThemeInfo(
    ResourceDictionaryLocation.None, //Speicherort der designspezifischen Ressourcenwörterbücher
                                     //(wird verwendet, wenn eine Ressource auf der Seite nicht gefunden wird,
                                     // oder in den Anwendungsressourcen-Wörterbüchern nicht gefunden werden kann.)
    ResourceDictionaryLocation.SourceAssembly //Speicherort des generischen Ressourcenwörterbuchs
                                              //(wird verwendet, wenn eine Ressource auf der Seite nicht gefunden wird,
                                              // designspezifischen Ressourcenwörterbuch nicht gefunden werden kann.)
)]

[assembly: nUpdateVersion("1.2.15.0")]
[assembly: AssemblyVersion("1.2.15.0")]
[assembly: AssemblyFileVersion("1.2.15.0")]

[assembly: log4net.Config.XmlConfigurator(ConfigFile = "log4net.config", Watch = true)] 