using MahApps.Metro.IconPacks;
using System.Collections.Generic;
using System.Windows.Controls;

namespace PrintCostCalculator3d
{
    public static class ApplicationViewManager
    {
        // List of all applications
        public static List<ApplicationViewInfo> GetList()
        {
            List<ApplicationViewInfo> list = [];
            foreach (ApplicationName name in Enum.GetValues(typeof(ApplicationName)))
            {
                if (name != ApplicationName.None)
                {
                    list.Add(new ApplicationViewInfo(name));
                }
            }
            return list;
        }

        public static string GetTranslatedNameByName(ApplicationName? name)
        {
            return name switch
            {
                ApplicationName.Dashboard => Resources.Localization.Strings.AppNameDashboard,
                ApplicationName.Materials => Resources.Localization.Strings.AppName3dPrinterMaterialOverview,
                ApplicationName.Printers => Resources.Localization.Strings.AppName3dPrinterOverview,
                ApplicationName.Customers => Resources.Localization.Strings.AppNameCustomers,
                ApplicationName.Calcualtions => Resources.Localization.Strings.AppNameCalculations,
                ApplicationName.Worksteps => Resources.Localization.Strings.AppName3dPrinterWorkstep,
                ApplicationName.Files => Resources.Localization.Strings.AppNameFiles,
                ApplicationName.MachineHourRateCalc => Resources.Localization.Strings.AppNameMachineHourRateCalculator,
                ApplicationName.RepetierServerProDashboard => Resources.Localization.Strings.AppNameRepetierServerProDashboard,
                ApplicationName.OctoPrintDashboard => Resources.Localization.Strings.AppNameOctoPrintDashboard,
                ApplicationName.EventLog => Resources.Localization.Strings.AppNameEventLog,
                _ => Resources.Localization.Strings.AppNameNotFound,
            };
        }

        public static Canvas GetIconByName(ApplicationName? name)
        {
            Canvas canvas = new();
            if (name is null)
            {
                canvas.Children.Add(new PackIconMaterial { Kind = PackIconMaterialKind.AlertCircleOutline });
                return canvas;
            }
            switch (name)
            {
                case ApplicationName.Dashboard:
                    canvas.Children.Add(new PackIconMaterial { Kind = PackIconMaterialKind.ViewDashboardOutline });
                    break;
                case ApplicationName.Customers:
                    canvas.Children.Add(new PackIconMaterial { Kind = PackIconMaterialKind.AccountHeartOutline });
                    break;
                case ApplicationName.Materials:
                    canvas.Children.Add(new PackIconMaterial { Kind = PackIconMaterialKind.CubeOutline });
                    break;
                case ApplicationName.Printers:
                    canvas.Children.Add(new PackIconMaterial { Kind = PackIconMaterialKind.Printer3dNozzleOutline });
                    break;
                case ApplicationName.Calcualtions:
                    canvas.Children.Add(new PackIconMaterial { Kind = PackIconMaterialKind.Calculator });
                    break;
                case ApplicationName.Worksteps:
                    canvas.Children.Add(new PackIconMaterial { Kind = PackIconMaterialKind.AccountHardHat });
                    break;
                case ApplicationName.Files:
                    canvas.Children.Add(new PackIconMaterial { Kind = PackIconMaterialKind.FileOutline });
                    break;
                case ApplicationName.MachineHourRateCalc:
                    canvas.Children.Add(new PackIconMaterial { Kind = PackIconMaterialKind.ProgressWrench });
                    break;
                case ApplicationName.RepetierServerProDashboard:
                    canvas.Children.Add(new PackIconMaterial { Kind = PackIconMaterialKind.RemoteDesktop });
                    break;
                case ApplicationName.OctoPrintDashboard:
                    canvas.Children.Add(new PackIconSimpleIcons { Kind = PackIconSimpleIconsKind.OctopusDeploy });
                    break;
                case ApplicationName.EventLog:
                    canvas.Children.Add(new PackIconMaterial { Kind = PackIconMaterialKind.DebugStepInto });
                    break;
                default:
                    canvas.Children.Add(new PackIconMaterial { Kind = PackIconMaterialKind.AlertCircleOutline });
                    break;
            }
            return canvas;
        }

        //Application Names
        public static void InvalidateByName(ApplicationName ApplicationName)
        {
            ApplicationViewInfo? app = GetList().Find(x => x.Name == ApplicationName);
            if (app is not null)
            {

            }
        }
        public static void Invalidate(ApplicationViewInfo AppName)
        {
            ApplicationViewInfo? app = GetList().Find(x => x.Name == AppName.Name);
            if (app is not null)
            {

            }
        }
    }
}
