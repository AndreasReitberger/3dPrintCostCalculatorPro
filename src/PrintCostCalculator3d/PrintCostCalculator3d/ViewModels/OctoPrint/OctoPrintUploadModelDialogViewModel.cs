using AndreasReitberger.API.OctoPrint;
using AndreasReitberger.API.OctoPrint.Models;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Models;
using PrintCostCalculator3d.Models.Files;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels
{
    class OctoPrintUploadModelDialogViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        readonly OctoPrintClient Server;
        #endregion

        #region Properties
        bool _isUploading = false;
        public bool IsUploading
        {
            get => _isUploading;
            set
            {
                if (_isUploading == value)
                    return;
                _isUploading = value;
                OnPropertyChanged();
            }
        }

        int _Progress = 0;
        public int Progress
        {
            get => _Progress;
            set
            {
                if (_Progress == value)
                    return;
                _Progress = value;
                OnPropertyChanged();
            }
        }

        string _uploadMessage = string.Empty;
        public string UploadMessage
        {
            get => _uploadMessage;
            set
            {
                if (_uploadMessage == value)
                    return;
                _uploadMessage = value;
                OnPropertyChanged();
            }
        }

        OctoPrintFileLocation _location;
        public OctoPrintFileLocation Location
        {
            get => _location;
            set
            {
                if (_location == value) return;
                _location = value;
                OnPropertyChanged();
            }
        }

        ObservableCollection<OctoPrintFileLocation> _locations = new();
        public ObservableCollection<OctoPrintFileLocation> Locations
        {
            get => _locations; //OctoPrintFileLocation.GetList();
            set
            {
                if (_locations == value) return;
                _locations = value;
                OnPropertyChanged();
            }
        }

        _File _gcode;
        public _File Gcode
        {
            get => _gcode;
            set
            {
                if (_gcode != value)
                {
                    _gcode = value;
                    OnPropertyChanged();
                }
            }
        }

        ObservableCollection<_File> _gcodes = new();
        public ObservableCollection<_File> Gcodes
        {
            get => _gcodes;
            set
            {
                if (_gcodes != value)
                {
                    _gcodes = value;
                    OnPropertyChanged();
                }
            }
        }

        IList _selectedGcodeFiles = new ArrayList();
        public IList SelectedGcodeFiles
        {
            get => _selectedGcodeFiles;
            set
            {
                if (Equals(value, _selectedGcodeFiles))
                    return;

                _selectedGcodeFiles = value;
                OnPropertyChanged();
            }
        }

        string _target = "local";
        public string Target
        {
            get => _target;
            set
            {
                if (_target == value)
                    return;
                _target = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Constructor
        public OctoPrintUploadModelDialogViewModel(
            Action<OctoPrintUploadModelDialogViewModel> saveCommand,
            Action<OctoPrintUploadModelDialogViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator,
            OctoPrintFileLocation location = null,
            string target = "",
            ObservableCollection<_File> files = null)
        {
            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));
            _dialogCoordinator = dialogCoordinator;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;


            try
            {
                Locations = new ObservableCollection<OctoPrintFileLocation>(OctoPrintFileLocation.GetList());
                Gcodes = files ?? new ObservableCollection<_File>();
                Location = location ?? Locations[0];
                Target = target;
                Server = OctoPrintClient.Instance;
                //ModelGroups = new ObservableCollection<string>(server.getModelGroups().GroupNames);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }
        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object sender, Models.Events.LicenseStateChangedEventArgs e)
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
        public ICommand CreateNewGroupCommand => new RelayCommand(async (p) => await CreateNewGroupAction());
        async Task CreateNewGroupAction()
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

                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }

        public ICommand ReadGcodeFileCommand => new RelayCommand(p => ReadGcodeFileAction());
        void ReadGcodeFileAction()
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
                    }
                }
                /*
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
                        }
                    }

                }
                */
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }

        }

        public ICommand OnDropFileCommand => new RelayCommand(p => OnDropFileAction(p));
        void OnDropFileAction(object p)
        {
            try
            {
                DragEventArgs args = p as DragEventArgs;
                if (p != null)
                {
                    if (args.Data.GetDataPresent(DataFormats.FileDrop))
                    {
                        string[] files = (string[])args.Data.GetData(DataFormats.FileDrop);
                        if (files.Count() > 0)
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
                                }

                            }
                        }
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }

        public ICommand DeleteSelectedFilesCommand => new RelayCommand(async (p) => await DeleteSelectedFilesAction());
        async Task DeleteSelectedFilesAction()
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
                            Gcodes.Remove(file);
                        }
                    }
                    catch (Exception exc)
                    {
                        LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                _ = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogExceptionHeadline,
                        string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                        );
            }
        }

        public ICommand UploadFilesCommand => new RelayCommand(async (p) => await UploadFilesAction());
        async Task UploadFilesAction()
        {
            try
            {
                IsUploading = true;
                IProgress<int> prog = new Progress<int>(percent => OnProgressUpdateAction(percent));
                int i = 0;

                foreach (_File f in Gcodes)
                {
                    UploadMessage = string.Format(Strings.UploadingFileFromFilesFormated, i + 1, Gcodes.Count);

                    bool res = await Server.UploadFileAsync(Location, Target, f.FilePath, false, false);
                    if (!res)
                    {

                    }
                    if (prog != null)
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
                Progress = 0;
                Gcodes.Clear();

            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
            IsUploading = false;
        }
        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }
        #endregion
    }
}
