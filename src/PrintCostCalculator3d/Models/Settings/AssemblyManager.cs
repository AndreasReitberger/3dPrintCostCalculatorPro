using System.Reflection;
using System;


namespace PrintCostCalculator3d.Models.Settings
{
    public static class AssemblyManager
    {
        static AssemblyInfo? _current;

        public static AssemblyInfo Current => _current ?? throw new InvalidOperationException("Assembly information has not been loaded.");

        public static void Load()
        {
            Assembly assembly = Assembly.GetExecutingAssembly();

            AssemblyName name = assembly.GetName();
            string title = assembly.GetCustomAttribute<AssemblyTitleAttribute>()?.Title
                ?? name.Name
                ?? throw new InvalidOperationException("The application assembly has no title.");
            Version version = name.Version
                ?? throw new InvalidOperationException("The application assembly has no version.");

            _current = new AssemblyInfo
            {
                Title = title,
                Version = version
            };
        }
    }
}
