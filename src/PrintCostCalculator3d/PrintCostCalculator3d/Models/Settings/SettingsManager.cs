using AndreasReitberger.Models;
using AndreasReitberger.Print3d.SQLite;
using log4net;
using PrintCostCalculator3d.Resources.Localization;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace PrintCostCalculator3d.Models.Settings
{
    [Obsolete]
    public static class SettingsManager
    {
        #region Logger
        static readonly ILog logger = LogManager.GetLogger(MethodBase.GetCurrentMethod().DeclaringType);
        #endregion

        const string SettingsFolderName = "Settings";
        const string SettingsFileName = "Settings";
        const string SettingsFileExtension = "xml";
        const string IsPortableFileName = "IsPortable";
        const string IsPortableExtension = "settings";

        public static SettingsInfo Current { get; set; }

        public static bool ForceRestart { get; set; }
        public static bool HotKeysChanged { get; set; }

        public static string GetApplicationName()
        {
            try
            {
                return Assembly.GetEntryAssembly().GetName().Name;
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                return string.Empty;
            }
        }

        public static string GetApplicationLocation()
        {
            try
            {
                return Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                return string.Empty;
            }
        }

        public static string GetSettingsFileName()
        {
            try
            {
                return $"{SettingsFileName}.{SettingsFileExtension}";
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                return string.Empty;
            }
        }

        public static string GetIsPortableFileName()
        {
            try
            {
                return $"{IsPortableFileName}.{IsPortableExtension}";
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                return string.Empty;
            }
        }

        #region Settings locations (default, custom, portable)
        public static string GetDefaultSettingsRootLocation()
        {
            try
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), GetApplicationName());
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                return string.Empty;
            }
        }
        public static string GetDefaultSettingsLocation()
        {
            try
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), GetApplicationName(), SettingsFolderName);
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                return string.Empty;
            }
        }

        public static string GetCustomSettingsLocation()
        {
            return Properties.Settings.Default.Settings_CustomSettingsLocation;
        }

        public static string GetPortableSettingsLocation()
        {
            return Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? throw new InvalidOperationException(), SettingsFolderName);
        }
        #endregion

        #region File paths
        static string GetIsPortableFilePath()
        {
            return Path.Combine(GetApplicationLocation(), GetIsPortableFileName());
        }

        public static string GetSettingsFilePath()
        {
            return Path.Combine(GetSettingsLocation(), GetSettingsFileName());
        }
        #endregion

        #region IsPortable, SettingsLocation, SettingsLocationNotPortable
        public static bool GetIsPortable()
        {
            return File.Exists(GetIsPortableFilePath());
        }

        public static string GetSettingsLocation()
        {
            return GetIsPortable() ? GetPortableSettingsLocation() : GetSettingsLocationNotPortable();
        }

        public static string GetSettingsLocationNotPortable()
        {
            string settingsLocation = GetCustomSettingsLocation();
            if (!string.IsNullOrEmpty(settingsLocation) && Directory.Exists(settingsLocation))
                return settingsLocation;

            return GetDefaultSettingsLocation();
        }
        #endregion

        public static void Load()
        {
            try
            {
                if (File.Exists(GetSettingsFilePath()))
                {
                    SettingsInfo settingsInfo;
                    XmlSerializer xmlSerializer = new(typeof(SettingsInfo));
                    //var xmlSerializer = new XmlSerializer(typeof(ExporterTemplate));
                    UpdateOutdatedApplicationNames(GetSettingsFilePath());
                    using (FileStream fileStream = new(GetSettingsFilePath(), FileMode.Open))
                    {
                        settingsInfo = (SettingsInfo)xmlSerializer.Deserialize(fileStream);
                    }

                    Current = settingsInfo;
                    // Set the setting changed to false after loading them from a file...
                    Current.SettingsChanged = false;
                }
                else
                {
                    Current = new SettingsInfo();
                }
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                // Move corrupted settings file
                Backup(Path.Combine(GetSettingsLocation(), "Corrupted", DateTime.Now.Ticks.ToString()));
                Current = new SettingsInfo();
            }
        }

        private static void UpdateOutdatedApplicationNames(string settingsFile)
        {
            try
            {
                Dictionary<string, string> outdatedAppNames = new()
                {
                    {"_3dPrintingCalculation", nameof(ApplicationName.Calcualtions)},
                    { "_3dPrintingPrinter", nameof(ApplicationName.Printers)},
                    { "_3dPrintingMaterial", nameof(ApplicationName.Materials)},
                    { "_3dPrintingWorkstep", nameof(ApplicationName.Worksteps)},
                };
                string text = File.ReadAllText(settingsFile);
                foreach(var keypair in outdatedAppNames)
                {
                    text = text.Replace(keypair.Key, keypair.Value);
                }               
                File.WriteAllText(settingsFile, text);
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }

        public static void Save()
        {
            try
            {
                // Create the directory if it does not exist
                _ = Directory.CreateDirectory(GetSettingsLocation());
                string t = GetSettingsLocation();
                XmlSerializer xmlSerializer = new(typeof(SettingsInfo));

                using (FileStream fileStream = new(Path.Combine(GetSettingsFilePath()), FileMode.Create))
                {
                    xmlSerializer.Serialize(fileStream, Current);
                }
                // Set the setting changed to false after saving them as file...
                Current.SettingsChanged = false;
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }

        public static Task MoveSettingsAsync(string sourceLocation, string targedLocation, bool overwrite, string[] filesTargedLocation)
        {
            return Task.Run(() => MoveSettings(sourceLocation, targedLocation, overwrite, filesTargedLocation));
        }

        static void MoveSettings(string sourceLocation, string targedLocation, bool overwrite, string[] filesTargedLocation = null)
        {
            string[] sourceFiles = Directory.GetFiles(sourceLocation);
            // Create the dircetory and copy the files to the new location
            _ = Directory.CreateDirectory(targedLocation);
            foreach (string file in sourceFiles)
            {
                // Skip if file exists and user don't want to overwrite it
                if (!overwrite && (filesTargedLocation ?? throw new ArgumentNullException(nameof(filesTargedLocation))).Any(x => Path.GetFileName(x) == Path.GetFileName(file)))
                {
                    continue;
                }
                File.Copy(file, Path.Combine(targedLocation, Path.GetFileName(file)), overwrite);
            }

            // Delete the old files
            foreach (string file in sourceFiles)
            {
                File.Delete(file);
            }

            // Delete the folder, if it is not the default settings locations and does not contain any files or directories
            if (sourceLocation != GetDefaultSettingsLocation() && Directory.GetFiles(sourceLocation).Length == 0 && Directory.GetDirectories(sourceLocation).Length == 0)
            {
                Directory.Delete(sourceLocation);
            }
        }

        public static Task MakePortableAsync(bool isPortable, bool overwrite)
        {
            return Task.Run(() => MakePortable(isPortable, overwrite));
        }

        public static void MakePortable(bool isPortable, bool overwrite)
        {
            if (isPortable)
            {
                MoveSettings(GetSettingsLocationNotPortable(), GetPortableSettingsLocation(), overwrite);

                // After moving the files, set the indicator that the settings are now portable
                File.Create(GetIsPortableFilePath());
            }
            else
            {
                MoveSettings(GetPortableSettingsLocation(), GetSettingsLocationNotPortable(), overwrite);

                // Remove the indicator after moving the files...
                File.Delete(GetIsPortableFilePath());
            }
        }

        public static void InitDefault()
        {
            // Init new Settings with default data
            Current = new SettingsInfo
            {
                SettingsChanged = true
            };
        }

        public static void Reset()
        {
            InitDefault();

            ForceRestart = true;
        }

        public static void Update(Version programmVersion, Version settingsVersion)
        {
            try
            {
                // Version is 0.0.0.0 on first run or settings reset --> skip updates 
                if (settingsVersion > new Version("0.0.0.0"))
                {
                    bool reorderApplications = false;

                    if (Current.GcodeParser_PrinterConfigs.Count == 0)
                    {
                        Current.GcodeParser_PrinterConfigs.Add(new SlicerPrinterConfiguration()
                        {
                            PrinterName = Strings.Default,
                            AMax_xy = 1000,
                            AMax_z = 1000,
                            AMax_e = 5000,
                            AMax_eExtrude = 1250,
                            AMax_eRetract = 1250,
                            PrintDurationCorrection = 1,
                        });
                    }

                    // Features added in 1.2.10.0
                    if (settingsVersion < new Version("1.2.10.0"))
                    {
                        if(Current.Slicers?.Count > 0)
                        {
                            // Migrate slicer, if any
                            Current.Slicer_Slicers = new(Current.Slicers.Select(slicer => new Slicer3d()
                            {
                                Id = slicer.Id,
                                SlicerName = (AndreasReitberger.Print3d.Enums.Slicer)Enum.Parse(typeof(AndreasReitberger.Print3d.Enums.Slicer), slicer.SlicerName.ToString()),
                                DownloadUri = slicer.DownloadUri,
                                InstallationPath = slicer.InstallationPath,                              
                            }));
                        }
                        reorderApplications = true;
                    }

                    // Reorder application view
                    if (reorderApplications)
                    {
                        Current.General_ApplicationList = new ObservableCollection<ApplicationViewInfo>(Current.General_ApplicationList.OrderBy(info => info.Name));
                    }
                }
                // Set material types if missing
                if (Current.MaterialTypes.Count == 0)
                {
                    Current.MaterialTypes = new(GlobalStaticConfiguration.DefaultMaterialTypes);
                }
                // Update settings version
                Current.SettingsVersion = programmVersion.ToString();
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }

        public static bool Backup(string destinationFolder)
        {
            try
            {
                FileInfo fileInfo = new(GetSettingsFilePath());
                if (fileInfo.Exists)
                {
                    string newPath = destinationFolder;
                    if (!Directory.Exists(newPath))
                    {
                        _ = Directory.CreateDirectory(newPath);
                    }
                    File.Copy(
                        fileInfo.FullName,
                        Path.Combine(newPath, fileInfo.Name),
                        true
                        );
                    logger.InfoFormat(Strings.EventSettingsBackupSucceededFormated, newPath);
                    return true;
                }
                else
                {
                    logger.InfoFormat(Strings.EventSettingsFileNotFoundAtFormated, fileInfo.FullName);
                    return false;
                }
            }
            catch (Exception exc)
            {
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.Message, exc.TargetSite);
                return false;
            }
        }
    }
}
