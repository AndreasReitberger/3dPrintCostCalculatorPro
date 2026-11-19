using AndreasReitberger.API.OctoPrint;
using AndreasReitberger.API.OctoPrint.Models;
using CommunityToolkit.Mvvm.Input;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Models;
using PrintCostCalculator3d.Models.Files;
using PrintCostCalculator3d.Resources.Localization;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using EventManager = PrintCostCalculator3d.Models.EventLogger.EventManager;

namespace PrintCostCalculator3d.ViewModels
{
    public partial class OctoPrintUploadModelDialogViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        readonly OctoPrintClient? Server;
        #endregion

        #region Properties
        [ObservableProperty]
        public partial bool IsUploading { get; set; } = false;

        [ObservableProperty]
        public partial int Progress { get; set; } = 0;

        [ObservableProperty]
        public partial string UploadMessage { get; set; } = string.Empty;

        [ObservableProperty]
        public partial OctoPrintFileLocation? Location { get; set; }

        [ObservableProperty]
        public partial ObservableCollection<OctoPrintFileLocation> Locations { get; set; } = [];

        [ObservableProperty]
        public partial _File? Gcode { get; set; }

        [ObservableProperty]
        public partial ObservableCollection<_File> Gcodes { get; set; } = [];

        [ObservableProperty]
        public partial IList SelectedGcodeFiles { get; set; } = new ArrayList();

        [ObservableProperty]
        public partial string Target { get; set; } = "local";

        #endregion

        #region Constructor
        public OctoPrintUploadModelDialogViewModel(
            Action<OctoPrintUploadModelDialogViewModel> saveCommand,
            Action<OctoPrintUploadModelDialogViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator,
            OctoPrintFileLocation? location = null,
            string target = "",
            ObservableCollection<_File>? files = null)
        {
            SaveCommand = new RelayCommand(() => saveCommand(this));
            CancelCommand = new RelayCommand(() => cancelHandler(this));
            _dialogCoordinator = dialogCoordinator;
#if OpenSource
            IsLicenseValid = true;
#else
            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
#endif

            try
            {
                Locations = new ObservableCollection<OctoPrintFileLocation>(OctoPrintFileLocation.GetList());
                Gcodes = files ?? [];
                Location = location ?? Locations[0];
                Target = target;
                Server = OctoPrintClient.Instance;
                //ModelGroups = new ObservableCollection<string>(server.getModelGroups().GroupNames);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object? sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
        }
        void OnProgressUpdateAction(int progress)
        {
            Progress = progress;
        }
        #endregion

        #region Commands & Actions

        //public ICommand ReadGcodeFileCommand => new RelayCommand(p => ReadGcodeFile());
        [RelayCommand]
        void ReadGcodeFile()
        {
            try
            {
                List<string> files = FileManager.BrowseFiles(StaticStrings.FilterGCodeFile);
                foreach (string file in files)
                {
                    string ext = Path.GetExtension(file);
                    if (ext.ToLower() != ".gcode" && ext.ToLower() != ".gc" && ext.ToLower() != ".gco")
                    {
                        continue;
                    }
                    try
                    {
                        _File f = new(Path.GetFileName(file), file);
                        Gcodes.Add(f);
                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventFileLoadedForamated, file));
                    }
                    catch (Exception exc)
                    {
                        LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                        EventManager.Instance.LogError(exc);
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }

        }

        //public ICommand OnDropFileCommand => new RelayCommand(p => OnDropFileAction(p));
        [RelayCommand]
        void OnDropFile(object p)
        {
            try
            {
                DragEventArgs? args = p as DragEventArgs;
                if (p is not null)
                {
                    if (args.Data.GetDataPresent(DataFormats.FileDrop))
                    {
                        string[] files = (string[])args.Data.GetData(DataFormats.FileDrop);
                        if (files.Length > 0)
                        {
                            foreach (string file in files)
                            {
                                string ext = Path.GetExtension(file);
                                if (ext.ToLower() != ".gcode" && ext.ToLower() != ".gc" && ext.ToLower() != ".gco")
                                    continue;
                                try
                                {
                                    _File f = new(Path.GetFileName(file), file);
                                    Gcodes.Add(f);
                                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventFileLoadedForamated, file));
                                }
                                catch (Exception exc)
                                {
                                    LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                                    EventManager.Instance.LogError(exc);
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand DeleteSelectedFilesCommand => new RelayCommand(async (p) => await DeleteSelectedFiles());
        [RelayCommand]
        async Task DeleteSelectedFiles()
        {
            try
            {
                MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogRemoveSelectedFilesFromListHeadline,
                    Strings.DialogRemoveSelectedFilesFromListContent,
                    MessageDialogStyle.AffirmativeAndNegative
                    );
                if (res == MessageDialogResult.Affirmative)
                {
                    try
                    {
                        IList collection = new ArrayList(SelectedGcodeFiles);
                        for (int i = 0; i < collection.Count; i++)
                        {
                            if (collection[i] is not _File file)
                                continue;
                            LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, file.FileName));
                            await DispatchManager.UpdateUIThreadSaveAsync(() => Gcodes.Remove(file));
                        }
                    }
                    catch (Exception exc)
                    {
                        LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                        EventManager.Instance.LogError(exc);
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
                _ = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogExceptionHeadline,
                        string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                        );
            }
        }

        //public ICommand UploadFilesCommand => new RelayCommand(async (p) => await UploadFilesAction());
        [RelayCommand]
        async Task UploadFiles()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsUploading = true);
                IProgress<int> prog = new Progress<int>(OnProgressUpdateAction);
                int i = 0;

                foreach (_File f in Gcodes)
                {
                    await DispatchManager.UpdateUIThreadSaveAsync(() => UploadMessage = string.Format(Strings.UploadingFileFromFilesFormated, i + 1, Gcodes.Count));
                    bool res = await Server.UploadFileAsync(Location, Target, f.FilePath, false, false);
                    if (!res)
                    {

                    }
                    if (prog is not null)
                    {
                        float test = (float)i / Gcodes.Count * 100f;
                        if (i < Gcodes.Count - 1)
                        {
                            prog.Report(Convert.ToInt32(test));
                        }
                        else
                        {
                            prog.Report(100);
                        }
                    }
                    i++;
                }
                await DispatchManager.UpdateUIThreadSaveAsync(() =>
                {
                    Progress = 0;
                    Gcodes.Clear();
                });
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsUploading = false);
        }

        public RelayCommand SaveCommand { get; }

        public RelayCommand CancelCommand { get; }
        #endregion
    }
}
