using AndreasReitberger.Print3d.SQLite.SlicerAdditions;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models;
using PrintCostCalculator3d.Models.Dispatch;
using PrintCostCalculator3d.Models.Documentation;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using PrintCostCalculator3d.Views.Dialogs;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Data;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    class FirebaseLoginDialogViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties
        Slicer3d _slicerName;
        public Slicer3d SlicerName
        {
            get => _slicerName;
            set
            {
                if (_slicerName == value) return;

                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Slicer_ActiveSlicer, value);
                }
                _slicerName = value;

                CreateSlicerCommandViewInfos();
                OnPropertyChanged();
                UpdateExecutionString();
            }
        }

        #region Commands 


        ObservableCollection<Slicer3dCommand> _commands = new();
        public ObservableCollection<Slicer3dCommand> Commands
        {
            get => _commands;
            set
            {
                if (_commands == value) return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Slicer_Commands, value);
                }
                _commands = value;
                CreateSlicerCommandViewInfos();
                OnPropertyChanged();
            }
        }

        public ICollectionView CommandsView
        {
            get => _commandsView;
            set
            {
                if (_commandsView != value)
                {
                    _commandsView = value;
                    OnPropertyChanged();
                }
            }
        }
        ICollectionView _commandsView;

        Slicer3dCommand _selectedSlicerCommand;
        public Slicer3dCommand SelectedSlicerCommand
        {
            get => _selectedSlicerCommand;
            set
            {
                if (_selectedSlicerCommand == value)
                    return;
                _selectedSlicerCommand = value;
                SlicerCommand = value?.Command;
                OnPropertyChanged();
            }
        }

        IList _SelectedSlicerCommands = new ArrayList();
        public IList SelectedSlicerCommands
        {
            get => _SelectedSlicerCommands;
            set
            {
                if (Equals(value, _SelectedSlicerCommands))
                    return;
                _SelectedSlicerCommands = value;
                OnPropertyChanged();
            }
        }
        #endregion

        string _slicerCommand = string.Empty;
        public string SlicerCommand
        {
            get => _slicerCommand;
            set
            {
                if (_slicerCommand != value)
                {
                    _slicerCommand = value;
                    OnPropertyChanged();
                    UpdateExecutionString();
                    if (SelectedSlicerCommand?.Command != value)
                    {
                        SelectedSlicerCommand = null;
                    }
                }
            }
        }

        string _outputFileFormat = "([filename])+([A-Za-z0-9-_.])+(.gcode|.gco|.gc)$";
        public string OutputFileFormat
        {
            get => _outputFileFormat;
            set
            {
                if (_outputFileFormat == value) return;
                _outputFileFormat = value;
                OnPropertyChanged();
            }
        }

        bool _isWorking = false;
        public bool IsWorking
        {
            get => _isWorking;
            set
            {
                if (_isWorking == value) return;
                _isWorking = value;
                OnPropertyChanged();
            }
        }

        bool _importGcode = true;
        public bool ImportGcode
        {
            get => _importGcode;
            set
            {
                if (_importGcode != value)
                {
                    _importGcode = value;
                    OnPropertyChanged();
                }
            }
        }

        bool _includeFilePathAutomatically = true;
        public bool IncludeFilePathAutomatically
        {
            get => _includeFilePathAutomatically;
            set
            {
                if (_includeFilePathAutomatically == value) return;

                _includeFilePathAutomatically = value;
                UpdateExecutionString();
                OnPropertyChanged();
            }
        }

        bool _multipleInstances = true;
        public bool MultipleInstances
        {
            get => _multipleInstances;
            set
            {
                if (_multipleInstances != value)
                {
                    _multipleInstances = value;
                    OnPropertyChanged();
                }
            }
        }

        string _executionString;
        public string ExecutionString
        {
            get => _executionString;
            set
            {
                if (_executionString == value) return;
                _executionString = value;
                UpdateExecutionString();
                OnPropertyChanged();
            }
        }

        string _console = string.Empty;
        public string Console
        {
            get => _console;
            set
            {
                if (_console != value)
                {
                    _console = value;
                    OnPropertyChanged();
                }
            }
        }

        ObservableCollection<string> _filesForImport = new();
        public ObservableCollection<string> FilesForImport
        {
            get => _filesForImport;
            set
            {
                if (_filesForImport != value)
                {
                    _filesForImport = value;
                    OnPropertyChanged();
                }
            }
        }

        ObservableCollection<Stl> _stlFiles = new();
        public ObservableCollection<Stl> StlFiles
        {
            get => _stlFiles;
            set
            {
                if (_stlFiles != value)
                {
                    _stlFiles = value;
                    OnPropertyChanged();
                }
            }
        }
        #endregion

        #region Settings
        ObservableCollection<Slicer3d> _slicers = new();
        public ObservableCollection<Slicer3d> Slicers
        {
            get => _slicers;
            set
            {
                if (_slicers == value) return;
                _slicers = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Constructor

        public FirebaseLoginDialogViewModel(
            Action<FirebaseLoginDialogViewModel> saveCommand,
            Action<FirebaseLoginDialogViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator,
            ObservableCollection<Stl> stlFiles)
        {
            _dialogCoordinator = dialogCoordinator;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));
            try
            {
                StlFiles = stlFiles ?? new();
                StlFiles.CollectionChanged += StlFiles_CollectionChanged;
                FilesForImport.CollectionChanged += FilesForImport_CollectionChanged;
                Task.Run(async () =>
                {
                    await OnDialogVisibleAsync();
                });
                LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventViewInitFormated, this.GetType().Name));
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        void Commands_CollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            CreateSlicerCommandViewInfos();
            DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Slicer_Commands, Commands);
        }
        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
        }
        void StlFiles_CollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            OnPropertyChanged(nameof(StlFiles));
        }
        void FilesForImport_CollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            OnPropertyChanged(nameof(FilesForImport));
        }
        #endregion

        #region Commands & Actions

        #region Database
        public ICommand LoadDatabaseSettingsCommand => new RelayCommand(async (p) => await LoadDatabaseSettingsAction());
        async Task LoadDatabaseSettingsAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                await Task.Run(async () =>
                {
                    Dictionary<ApplicationSettingsKey, object> settings = await DatabaseHandler.Instance.GetSettingsDictionaryAsync(new()
                    {
                        ApplicationSettingsKey.Slicer_Slicers,
                        ApplicationSettingsKey.Slicer_Commands,

                    });
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            Slicers = DatabaseHandler.Instance.GetSettingsObject<ObservableCollection<Slicer3d>>(settings, ApplicationSettingsKey.Slicer_Slicers, new());
                            SlicerName = Slicers?.FirstOrDefault();
                            Commands = DatabaseHandler.Instance.GetSettingsObject<ObservableCollection<Slicer3dCommand>>(settings, ApplicationSettingsKey.Slicer_Commands, new());
                            Commands.CollectionChanged += Commands_CollectionChanged;

                            IsLoading = false;
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(SliceStlDialogViewModel));
                        }
                        catch (Exception exc)
                        {
                            LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                            EventManager.Instance.LogError(exc);
                        }
                    });
                });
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
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter--);
        }

        #endregion

        public ICommand OpenDocumentationCommand => new RelayCommand(p => OpenDocumentationAction());
        void OpenDocumentationAction() => DocumentationManager.OpenDocumentation(DocumentationIdentifier.SlicerDialog);

        public ICommand SliceCommand => new RelayCommand(async (p) => await SliceAction());
        async Task SliceAction()
        {
            try
            {
                if (File.Exists(SlicerName.InstallationPath))
                {
                    string filePathPlacehoder = "[filepath]";
                    StringBuilder multileFiles = new StringBuilder();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Console = string.Empty;
                        IsWorking = true;
                        Console += string.Format("{0}: {1}\n", Strings.Slicer, SlicerName.SlicerName);
                    });
                    foreach (Stl file in StlFiles)
                    {
                        if (SlicerName?.ExecutionType == SlicerExecutionType.GUI)
                        {

                            if (MultipleInstances)
                            {
                                Process slicerGui = new()
                                {
                                    StartInfo = new ProcessStartInfo
                                    {
                                        FileName = SlicerName.InstallationPath,
                                        Arguments = string.IsNullOrEmpty(SlicerCommand) ? string.Format("\"{0}\"", file.StlFilePath) : SlicerCommand.Replace(filePathPlacehoder, string.Format("\"{0}\"", file.StlFilePath)), //string.Format("{0} \"{1}\"", SlicerCommand, file.StlFilePath),
                                        UseShellExecute = false,
                                        RedirectStandardOutput = true,
                                        CreateNoWindow = false,
                                        ErrorDialog = true,
                                    }
                                };
                                slicerGui.StartInfo.WindowStyle = ProcessWindowStyle.Minimized;
                                slicerGui.Start();
                            }
                            else
                                multileFiles.AppendFormat("{0} ", string.Format("\"{0}\"", file.StlFilePath));

                        }
                        else if (SlicerName?.ExecutionType == SlicerExecutionType.CLI)
                        {
                            if (string.IsNullOrEmpty(SlicerCommand)) // || !SlicerCommand.Contains(filePathPlacehoder))
                            {
                                await _dialogCoordinator.ShowMessageAsync(this,
                                    Strings.DialogCommandCannotBeEmptyOrMissingTheFilepathTagHeadline,
                                    Strings.DialogCommandCannotBeEmptyOrMissingTheFilepathTagContent
                                    );
                                await DispatchManager.UpdateUIThreadSaveAsync(() => IsWorking = false);
                                return;
                            }
                            Process slicer = new()
                            {
                                StartInfo = new ProcessStartInfo
                                {
                                    FileName = SlicerName.InstallationPath,
                                    Arguments = SlicerCommand.Replace(filePathPlacehoder, string.Format("\"{0}\"", file.StlFilePath)),
                                    UseShellExecute = false,
                                    RedirectStandardOutput = true,
                                    CreateNoWindow = true,
                                    ErrorDialog = true,
                                }
                            };
                            slicer.StartInfo.WindowStyle = ProcessWindowStyle.Minimized;
                            slicer.Start();

                            await DispatchManager.UpdateUIThreadSaveAsync(() => Console += string.Format("{0}: {1}\n", Strings.Command, slicer.StartInfo.Arguments));
                            // 1 min timeout
                            slicer.WaitForExit(1000 * 60 * 1);
                            await DispatchManager.UpdateUIThreadSaveAsync(() => Console += string.Format("{0}\n", slicer.StandardOutput.ReadToEnd()));
                            if (ImportGcode)
                            {
                                string filename = Path.GetFileNameWithoutExtension(file.StlFilePath);
                                string path = Path.GetDirectoryName(file.StlFilePath);
                                await DispatchManager.UpdateUIThreadSaveAsync(() =>
                                {
                                    Console += string.Format("{0}: {1}\n", Strings.FileName, filename);
                                    Console += string.Format("{0} {1}\n", Strings.LabelCurrentPath, path);
                                });
                                List<string> files = Directory
                                    .EnumerateFiles(path) //<--- .NET 4.5
                                    .Where(f => f.ToLower().EndsWith(".gcode") || f.ToLower().EndsWith(".gco") || f.ToLower().EndsWith(".g"))
                                    .ToList();
                                foreach (string f in files)
                                {
                                    string nFilename = Path.GetFileName(f);
                                    Regex r = new(OutputFileFormat);
                                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                                    {
                                        if (r.IsMatch(nFilename))
                                        {
                                            if (File.Exists(f))
                                            {
                                                if (!FilesForImport.Contains(f))
                                                    FilesForImport.Add(f);
                                                Console += string.Format("{0}: {1}\n", Strings.Import, f);
                                            }
                                            else
                                            {
                                                Console += string.Format("{0}: {1}\n", Strings.Import, string.Format(Strings.FileDoesNotExistsFormated, f));
                                            }
                                        }
                                        else
                                        {
                                            Console += string.Format("{0}: {1}\n", Strings.Import, string.Format(Strings.FileNameDoesNotMatchRegexPatternFormated, f, OutputFileFormat));
                                        }
                                    });
                                }
                            }
                        }
                    }
                    if (!MultipleInstances && multileFiles.Length > 0)
                    {
                        Process slicerGuiSingle = new()
                        {
                            StartInfo = new ProcessStartInfo
                            {
                                FileName = SlicerName.InstallationPath,
                                Arguments = string.Format("{0} {1}", SlicerCommand, multileFiles.ToString()),
                                UseShellExecute = false,
                                RedirectStandardOutput = true,
                                CreateNoWindow = false,
                                ErrorDialog = true,
                            }
                        };
                        await DispatchManager.UpdateUIThreadSaveAsync(() => Console += string.Format("{0}: {1}\n", Strings.Command, slicerGuiSingle.StartInfo.Arguments));
                        slicerGuiSingle.StartInfo.WindowStyle = ProcessWindowStyle.Maximized;
                        slicerGuiSingle.Start();
                    }
                    await DispatchManager.UpdateUIThreadSaveAsync(() => IsWorking = false);
                }
                else
                {
                    await DispatchManager.UpdateUIThreadSaveAsync(() => IsWorking = false);
                    await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogSlicerApplicationNotFoundHeadline,
                        string.Format(Strings.DialogSlicerApplicationNotFoundFormatedContent, SlicerName.SlicerName, SlicerName.InstallationPath)
                        );
                }
            }
            catch (Exception exc)
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsWorking = false);
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            finally
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsWorking = false);
            }
        }

        public ICommand AddNewSlicerCommandCommand => new RelayCommand(async (p) => await AddNewSlicerCommandAction());
        async Task AddNewSlicerCommandAction()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.AddSlicerCommand };
                NewSlicerCommandDialogViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Commands.Add(new Slicer3dCommand()
                        {
                            Name = instance.Name,
                            Slicer = instance.Slicer,
                            Command = instance.SlicerCommand,
                            AutoAddFilePath = instance.AutoAddFilePath,
                            OutputFilePatternString = instance.OutputFileFormat
                        });
                    });
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, Slicers[Slicers.Count - 1].SlicerName));
                }, instance =>
                {
                    _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                _dialogCoordinator
                );
                _dialog.Content = new NewSlicerCommandDialogView()
                {
                    DataContext = newViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand ClearConsoleCommand => new RelayCommand(p => ClearConsoleAction());
        void ClearConsoleAction()
        {
            try
            {
                Console = string.Empty;
                LogHelper.LogInfoThreadSave(logger, Strings.EventFormCleared);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand SelectedCommandChangedCommand => new RelayCommand(p => SelectedCommandChangedAction(p));
        void SelectedCommandChangedAction(object obj)
        {
            try
            {
                if (obj is not Slicer3dCommand cmd)
                    return;

                SlicerCommand = cmd.Command;
                IncludeFilePathAutomatically = cmd.AutoAddFilePath;
                OutputFileFormat = cmd.OutputFilePatternString;
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        public ICommand SelectedSlicerChangedCommand => new RelayCommand(p => SelectedSlicerChangedAction(p));
        void SelectedSlicerChangedAction(object obj)
        {
            try
            {
                SlicerCommand = SelectedSlicerCommand?.Command ?? string.Empty;
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand SaveSlicerCommandStringCommand => new RelayCommand(async (p) => await SaveSlicerCommandStringAction(p));
        async Task SaveSlicerCommandStringAction(object obj)
        {
            try
            {
                if (!string.IsNullOrEmpty(SlicerCommand))
                {
                    if (SelectedSlicerCommand != null)
                    {
                        Slicer3dCommand oldCMD = SelectedSlicerCommand;
                        MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                            Strings.DialogOverwriteSlicerCommandOrSaveAsNewHeadline,
                            string.Format(Strings.DialogOverwriteSlicerCommandOrSaveAsNewFormatedContent, oldCMD.Name),
                            MessageDialogStyle.AffirmativeAndNegative, new MetroDialogSettings()
                            {
                                AffirmativeButtonText = Strings.YesOverwrite,
                                NegativeButtonText = Strings.NoSaveAsNew,
                            }
                            );
                        if (res == MessageDialogResult.Affirmative)
                        {
                            await DispatchManager.UpdateUIThreadSaveAsync(() =>
                            {
                                Commands.Remove(Commands.First(item => item.Name == SelectedSlicerCommand.Name));
                                Commands.Add(new Slicer3dCommand()
                                {
                                    Name = oldCMD.Name,
                                    Command = SlicerCommand,
                                    AutoAddFilePath = IncludeFilePathAutomatically,
                                    OutputFilePatternString = OutputFileFormat,
                                    Slicer = SlicerName,
                                });
                                Commands = new(Commands);
                                CreateSlicerCommandViewInfos();
                                SelectedSlicerCommand = Commands[Commands.Count - 1];
                            });
                        }
                        else
                        {
                            string name = await _dialogCoordinator.ShowInputAsync(this,
                                Strings.AddAndSaveSliceCommandToList,
                                Strings.EnterANameForTheSlicerCommand
                                );
                            if (!string.IsNullOrEmpty(name))
                            {
                                Slicer3dCommand command = Commands.FirstOrDefault(cmd => cmd.Command == SlicerCommand);
                                if (command == null)
                                {
                                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                                    {
                                        Commands.Add(new Slicer3dCommand()
                                        {
                                            Command = SlicerCommand,
                                            Slicer = SlicerName,
                                            Name = name,
                                            AutoAddFilePath = IncludeFilePathAutomatically,
                                            OutputFilePatternString = OutputFileFormat,
                                        });
                                        Commands = new(Commands);
                                        CreateSlicerCommandViewInfos();
                                        SelectedSlicerCommand = Commands.FirstOrDefault(scmd => scmd.Slicer == command.Slicer && scmd.Command == command.Command);
                                    });
                                    await _dialogCoordinator.ShowMessageAsync(this,
                                        Strings.DialogSlicerCommandSavedHeadline,
                                        string.Format(Strings.DialogSlicerCommandSavedFormatContent, name)
                                        );
                                }
                                else
                                {
                                    SelectedSlicerCommand = command;
                                    await _dialogCoordinator.ShowMessageAsync(this,
                                        Strings.DialogSlicerCommandAlreadyExistsHeadline,
                                        string.Format(Strings.DialogSlicerCommandAlreadyExistsFormatContent, SlicerCommand, command.Name)
                                        );

                                }
                            }
                        }
                    }
                    else
                    {
                        string name = await _dialogCoordinator.ShowInputAsync(this,
                            Strings.AddAndSaveSliceCommandToList,
                            Strings.EnterANameForTheSlicerCommand
                            );
                        if (!string.IsNullOrEmpty(name))
                        {
                            Slicer3dCommand command = Commands.FirstOrDefault(cmd => cmd.Command == SlicerCommand);
                            if (command == null)
                            {
                                await DispatchManager.UpdateUIThreadSaveAsync(() =>
                                {
                                    Commands.Add(new Slicer3dCommand()
                                    {
                                        Command = SlicerCommand,
                                        Slicer = SlicerName,
                                        Name = name,
                                        AutoAddFilePath = IncludeFilePathAutomatically,
                                        OutputFilePatternString = OutputFileFormat,
                                    });
                                    Commands = new(Commands);
                                    CreateSlicerCommandViewInfos();
                                    SelectedSlicerCommand = Commands.FirstOrDefault(scmd => scmd.Slicer == command.Slicer && scmd.Command == command.Command);
                                });
                                await _dialogCoordinator.ShowMessageAsync(this,
                                    Strings.DialogSlicerCommandSavedHeadline,
                                    string.Format(Strings.DialogSlicerCommandSavedFormatContent, name)
                                    );
                            }
                            else
                            {
                                await DispatchManager.UpdateUIThreadSaveAsync(() => SelectedSlicerCommand = command);
                                await _dialogCoordinator.ShowMessageAsync(this,
                                    Strings.DialogSlicerCommandAlreadyExistsHeadline,
                                    string.Format(Strings.DialogSlicerCommandAlreadyExistsFormatContent, SlicerCommand, command.Name)
                                    );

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

        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }
        #endregion

        #region Methods
        void UpdateExecutionString()
        {
            try
            {
                ExecutionString = string.Format("{0} {1} {2}", Path.GetFileName(SlicerName.InstallationPath), SlicerCommand, IncludeFilePathAutomatically ? "[filepath]" : "");

            }
            catch (Exception exc)
            {
                ExecutionString = string.Empty;
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        void CreateSlicerCommandViewInfos()
        {
            CommandsView = new CollectionViewSource
            {
                Source = (Commands.Select(m => m)).ToList()
            }.View;
            CommandsView.SortDescriptions.Add(new SortDescription(nameof(Slicer3dCommand.Slicer.SlicerName), ListSortDirection.Ascending));
            CommandsView.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Slicer3dCommand.Slicer.SlicerName)));
            FilterModelView();
        }

        void FilterModelView()
        {
            CommandsView.Refresh();

            ICollectionView view = CollectionViewSource.GetDefaultView(CommandsView);
            IEqualityComparer<String> comparer = StringComparer.InvariantCultureIgnoreCase;
            view.Filter = o =>
            {
                Slicer3dCommand? cmd = o as Slicer3dCommand;
                return cmd.Slicer.SlicerName == SlicerName.SlicerName;
            };
        }

        #endregion

        #region Lifecycle
        public async Task OnDialogVisibleAsync()
        {
            await Task.Run(async () =>
            {
                await LoadDatabaseSettingsAction();
                await DispatchManager.UpdateUIThreadSaveAsync(() =>
                {
                    OnPropertyChanged(nameof(IsLicenseValid));
                });
            });
        }

        public void OnViewHide()
        {

        }
        #endregion
    }
}
