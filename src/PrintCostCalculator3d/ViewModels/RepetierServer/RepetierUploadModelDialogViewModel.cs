using AndreasReitberger.API.Print3dServer.Core.Interfaces;
using AndreasReitberger.API.Repetier;
using AndreasReitberger.API.Repetier.Enum;
using AndreasReitberger.API.Repetier.Models;
using CommunityToolkit.Mvvm.Input;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Models;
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
    public partial class RepetierUploadModelDialogViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        readonly RepetierClient? Server;
        #endregion

        #region Properties
        [ObservableProperty]
        public partial bool IsUploading { get; set; } = false;

        [ObservableProperty]
        public partial int Progress { get; set; } = 0;

        [ObservableProperty]
        public partial string UploadMessage { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string PrinterName { get; set; } = string.Empty;

        [ObservableProperty]
        public partial _File? Gcode { get; set; }

        [ObservableProperty]
        public partial ObservableCollection<_File> Gcodes { get; set; } = [];

        [ObservableProperty]
        public partial IList SelectedGcodeFiles { get; set; } = new ArrayList();

        [ObservableProperty]
        public partial string ModelGroup { get; set; } = "#";

        [ObservableProperty]
        public partial ObservableCollection<IGcodeGroup> ModelGroups { get; set; } = [];

        [ObservableProperty]
        public partial string SelectedPrinterProfile { get; set; } = string.Empty;

        [ObservableProperty]
        public partial IPrinter3d? SelectedPrinter { get; set; }

        [ObservableProperty]
        public new partial ObservableCollection<IPrinter3d> Printers { get; set; } = [];

        #endregion

        #region Constructor
        public RepetierUploadModelDialogViewModel(
            Action<RepetierUploadModelDialogViewModel> saveCommand,
            Action<RepetierUploadModelDialogViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator,
            string printerName = "",
            ObservableCollection<_File>? files = null
            )
        {
            SaveCommand = new RelayCommand(() => saveCommand(this));
            CancelCommand = new RelayCommand(() => cancelHandler(this));
            _dialogCoordinator = dialogCoordinator;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            PrinterName = printerName;
            try
            {
                Gcodes = files ?? [];
                Server = Repetier;
                Task.Run(RefreshPrinterList);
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
        //public ICommand CreateNewGroupCommand => new RelayCommand(async (p) => await CreateNewGroup());
        [RelayCommand]
        async Task CreateNewGroup()
        {
            try
            {
                string result = await _dialogCoordinator.ShowInputAsync(this,
                    Strings.DialogRepetierCreateNewGroupHeadline,
                    Strings.DialogRepetierCreateNewGroupContent,
                    new MetroDialogSettings()
                    {
                        AffirmativeButtonText = Strings.Add,
                        NegativeButtonText = Strings.Cancel,
                    }
                );
                if (!string.IsNullOrEmpty(result))
                {
                    IGcodeGroup gg = new RepetierModelGroup()
                    {
                        Name = result,
                    };
                    if (!ModelGroups.Contains(gg))
                    {
                        bool res = await Server.AddModelGroupAsync(PrinterName, result);
                        if (res)
                        {
                            List<IGcodeGroup> modelGroups = await Server.GetModelGroupsAsync();
                            await DispatchManager.UpdateUIThreadSaveAsync(() => ModelGroups = [.. modelGroups]);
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

        //public ICommand ReadGcodeFileCommand => new RelayCommand(p => ReadGcodeFile());
        [RelayCommand]
        void ReadGcodeFile()
        {
            try
            {
                System.Windows.Forms.OpenFileDialog openFileDialog = new()
                {
                    Filter = StaticStrings.FilterGCodeFile,
                    Multiselect = true,
                };

                if (openFileDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    foreach (string file in openFileDialog.FileNames)
                    {
                        string ext = Path.GetExtension(file);
                        if (ext.ToLower() is not ".gcode" and not ".gc" and not ".gco")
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
                DragEventArgs args = p as DragEventArgs;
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
                                if (ext.ToLower() is not ".gcode" and not ".gc" and not ".gco")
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
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand SelectedPrinterChangedCommand => new RelayCommand(async (p) => await SelectedPrinterChangedAction(p));
        [RelayCommand]
        async Task SelectedPrinterChanged(object p)
        {
            try
            {
                DragEventArgs? args = p as DragEventArgs;
                if (p is not null)
                {
                    if (SelectedPrinter is not null)
                    {
                        await DispatchManager.UpdateUIThreadSaveAsync(() => PrinterName = SelectedPrinter.Slug);
                        await Server.SetPrinterActiveAsync(PrinterName);
                        List<IGcodeGroup> modelGroups = await Server.GetModelGroupsAsync();
                        await DispatchManager.UpdateUIThreadSaveAsync(() => ModelGroups = [.. modelGroups]);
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
                            {
                                continue;
                            }
                            LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, file.FileName));
                            await DispatchManager.UpdateUIThreadSaveAsync(() => _ = Gcodes.Remove(file));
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
            }
        }

        //public ICommand UploadFilesCommand => new RelayCommand(async (p) => await UploadFiles());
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
                    if (ModelGroup == "#")
                    {
                        RepetierErrorCodes res = await Server.SendGcodeFileAsync(PrinterName, f.FilePath);
                    }
                    else
                    {
                        RepetierErrorCodes res = await Server.SendAndMoveGcodeFileAsync(PrinterName, f.FilePath, ModelGroup);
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

        //public ICommand RefreshPrinterListCommand => new RelayCommand(async (p) => await RefreshPrinterList());
        [RelayCommand]
        async Task RefreshPrinterList()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                List<IPrinter3d> printers = await Server.GetPrintersAsync();
                await DispatchManager.UpdateUIThreadSaveAsync(() => Printers = [.. printers]);
                if (Printers?.Count > 0)
                {
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        SelectedPrinter = Printers.FirstOrDefault(printer => printer.Slug == PrinterName);
                        if (SelectedPrinter is not null)
                        {
                            SelectedPrinterProfile = SelectedPrinter.Slug;
                        }
                        else if (Printers.Count > 0)
                        {
                            SelectedPrinter = Printers[0];
                            SelectedPrinterProfile = SelectedPrinter.Slug;
                        }
                    });
                    if (!string.IsNullOrEmpty(SelectedPrinterProfile))
                    {
                        await Server.SetPrinterActiveAsync(SelectedPrinterProfile);
                        List<IGcodeGroup> modelGroups = await Server.GetModelGroupsAsync();
                        await DispatchManager.UpdateUIThreadSaveAsync(() => ModelGroups = [.. modelGroups]);
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter--);
        }

        public RelayCommand SaveCommand { get; }

        public RelayCommand CancelCommand { get; }
        #endregion
    }
}
