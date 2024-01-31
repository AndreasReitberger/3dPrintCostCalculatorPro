//using IWshRuntimeLibrary;
using log4net;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace PrintCostCalculator3d.Models.Files
{
    public static class FileManager
    {
        #region Logger
        public static readonly ILog logger = LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);
        #endregion

        #region Methods
        public static string SaveFile(string filter, string file = "")
        {
            try
            {
                string root = string.Empty, filename = string.Empty;
                if (!string.IsNullOrEmpty(file))
                {
                    file = StringHelper.ReplaceInvalidChars(file);
                    FileInfo fileInfo = new(file);
                    root = fileInfo.DirectoryName;
                    filename = fileInfo.Name;
                }
                System.Windows.Forms.SaveFileDialog dialog = new();
                if (File.Exists(file))
                {
                    dialog.InitialDirectory = root;
                    dialog.FileName = filename;
                }
                else
                {
                    dialog.FileName = file;
                }
                dialog.Filter = filter;

                if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    return dialog.FileName;
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            return string.Empty;
        }
        public static string BrowseFolder(string root = "")
        {
            try
            {
                System.Windows.Forms.FolderBrowserDialog dialog = new();
                if (Directory.Exists(root))
                {
                    dialog.SelectedPath = root;
                }
                if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    return dialog.SelectedPath;
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            return string.Empty;
        }

        public static string BrowseFile(string filter, string root = "", string filename = "")
        {
            try
            {
                System.Windows.Forms.OpenFileDialog openFileDialog = new()
                {
                    Filter = filter,
                    InitialDirectory = root,
                    FileName = filename,
                };

                if (openFileDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    return openFileDialog.FileName;
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            return string.Empty;
        }

        public static List<string> BrowseFiles(string filter, string root = "")
        {
            try
            {
                System.Windows.Forms.OpenFileDialog openFileDialog = new()
                {
                    Filter = filter,
                    InitialDirectory = root,
                    Multiselect = true,
                };

                if (openFileDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    return openFileDialog.FileNames?.ToList() ?? new();
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            return new();
        }

        public static bool OpenFileOrParentFolder(string path, bool openFolder = false)
        {
            // Check first if the passed path is already a folder or not
            FileInfo fileInfo = new(path);
            if (!openFolder)
            {
                if (File.Exists(path) || fileInfo.Extension == string.Empty)
                {
#if NET6_0_OR_GREATER
                    // Source: https://stackoverflow.com/a/54763978/10083577
                    new Process
                    {
                        StartInfo = new ProcessStartInfo(path)
                        {
                            UseShellExecute = true
                        }
                    }.Start();
#else
                    _ = Process.Start(path);
#endif
                    return true;
                }
            }
            else
            {
                string folder = fileInfo.Extension == string.Empty ? fileInfo.FullName : Path.GetDirectoryName(path);
                if (Directory.Exists(folder))
                {
#if NET6_0_OR_GREATER
                    // Source: https://stackoverflow.com/a/54763978/10083577
                    new Process
                    {
                        StartInfo = new ProcessStartInfo(folder)
                        {
                            UseShellExecute = true
                        }
                    }.Start();
#else
                    _ = Process.Start(folder);
#endif
                    return true;
                }
            }
            return false;
        }
        #endregion
    }
}
