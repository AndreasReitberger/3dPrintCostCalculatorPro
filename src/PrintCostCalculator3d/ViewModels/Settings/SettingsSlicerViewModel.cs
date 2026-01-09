using AndreasReitberger.Print3d.SQLite.SlicerAdditions;
using CommunityToolkit.Mvvm.Input;
using IWshRuntimeLibrary;
using MahApps.Metro.Controls.Dialogs;
using MahApps.Metro.IconPacks;
using MahApps.Metro.SimpleChildWindow;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Files;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.ViewModels.Dialogs;
using PrintCostCalculator3d.Views.Dialogs;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using EventManager = PrintCostCalculator3d.Models.EventLogger.EventManager;

namespace PrintCostCalculator3d.ViewModels
{
    public partial class SettingsSlicerViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

        #region Slicers

        [ObservableProperty]
        public partial ObservableCollection<Slicer3d> Slicers { get; set; } = [];

        partial void OnSlicersChanged(ObservableCollection<Slicer3d> value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Slicer_Slicers, value);
            }
        }

        [ObservableProperty]
        public partial ICollectionView? SlicerViews { get; set; }

        [ObservableProperty]
        public partial SlicerViewInfo? SelectedSlicerView { get; set; }

        [ObservableProperty]
        public partial IList SelectedSlicersView { get; set; } = new ArrayList();

        #endregion

        #region Commands
        [ObservableProperty]
        public partial ObservableCollection<Slicer3dCommand> SlicerCommands { get; set; } = [];

        partial void OnSlicerCommandsChanged(ObservableCollection<Slicer3dCommand> value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Slicer_Commands, value);
            }
        }

        [ObservableProperty]
        public partial ICollectionView? SlicerCommandViews { get; set; }

        [ObservableProperty]
        public partial Slicer3dCommand? SelectedSlicerCommandView { get; set; }

        [ObservableProperty]
        public partial IList SelectedSlicerCommandsView { get; set; } = new ArrayList();

        #endregion

        #endregion

        #region Search

        [ObservableProperty]
        public partial string SearchSlicer { get; set; } = string.Empty;

        partial void OnSearchSlicerChanged(string value)
        {
            SlicerViews?.Refresh();

            ICollectionView view = CollectionViewSource.GetDefaultView(SlicerViews);
            IEqualityComparer<String> comparer = StringComparer.InvariantCultureIgnoreCase;
            view.Filter = o =>
            {
                if (o is not SlicerViewInfo p) return false;
                return p.Name.Contains(value);
            };
        }

        [ObservableProperty]
        public partial string SearchSlicerCommand { get; set; } = string.Empty;

        partial void OnSearchSlicerCommandChanged(string value)
        {
            SlicerCommandViews?.Refresh();

            ICollectionView view = CollectionViewSource.GetDefaultView(SlicerCommandViews);
            IEqualityComparer<String> comparer = StringComparer.InvariantCultureIgnoreCase;
            view.Filter = o =>
            {
                try
                {
                    if (o is not Slicer3dCommand scmd) return false;
                    string[] patterns = value.ToLower().Split(new string[] { " " }, StringSplitOptions.RemoveEmptyEntries);
                    if (patterns.Length == 1 || patterns.Length == 0)
                        return scmd.Name.ToLower().Contains(value.ToLower());
                    else
                    {
                        return (!string.IsNullOrEmpty(scmd.Name) && patterns.Any(scmd.Name.ToLower().Contains)) ||
                                (!string.IsNullOrEmpty(scmd.Name) && patterns.Any(scmd.Slicer.SlicerName.ToString().ToLower().Contains));
                    }
                }
                catch (Exception)
                { return false; }
            };
        }
        #endregion

        #region Constructor
        public SettingsSlicerViewModel(IDialogCoordinator instance)
        {
            _dialogCoordinator = instance;
            IsLicenseValid = LicenseManager.LicensesIsValid;
        }

        void SlicerCommands_CollectionChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            CreateSlicerCommandViewInfos();
            DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Slicer_Commands, SlicerCommands);
            //SettingsManager.Save();
        }

        void Slicers_CollectionChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            CreateSlicerViewInfos();
            DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Slicer_Slicers, Slicers);
            //SettingsManager.Save();
        }
        #endregion

        #region ICommand & Actions

        #region Database
        //public ICommand LoadDatabaseSettingsCommand => new RelayCommand(async (p) => await LoadDatabaseSettings());
        [RelayCommand]
        async Task LoadDatabaseSettings()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                await Task.Run(async () =>
                {
                    Dictionary<ApplicationSettingsKey, object> settings = await DatabaseHandler.Instance.GetSettingsDictionaryAsync(
                    [
                        ApplicationSettingsKey.Slicer_Slicers,
                        ApplicationSettingsKey.Slicer_Commands,

                    ]);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            Slicers = DatabaseHandler.GetSettingsObject<ObservableCollection<Slicer3d>>(settings, ApplicationSettingsKey.Slicer_Slicers, []);
                            Slicers.CollectionChanged += Slicers_CollectionChanged;
                            CreateSlicerViewInfos();

                            SlicerCommands = DatabaseHandler.GetSettingsObject<ObservableCollection<Slicer3dCommand>>(settings, ApplicationSettingsKey.Slicer_Commands, []);
                            SlicerCommands.CollectionChanged += SlicerCommands_CollectionChanged;
                            CreateSlicerCommandViewInfos();

                            IsLoading = false;
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(SettingsSlicerViewModel));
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

        #region Slicer
        //public ICommand OnDropLnkFileCommand => new RelayCommand(async (p) => await OnDropLnkFileAction(p));
        [RelayCommand]
        async Task OnDropLnkFile(object p)
        {
            try
            {
                DragEventArgs? args = p as DragEventArgs;
                if (args is not null)
                {
                    if (args.Data.GetDataPresent(DataFormats.FileDrop))
                    {
                        string[] files = (string[])args.Data.GetData(DataFormats.FileDrop);

                        if (files.Count() > 0)
                        {
                            foreach (string file in files)
                            {
                                string ext = Path.GetExtension(file);
                                if (ext.ToLower() != ".lnk")
                                {
                                    _ = await _dialogCoordinator.ShowMessageAsync(this,
                                        Strings.DialogFileTypeNotSupportedHeadline,
                                        string.Format(Strings.DialogFileTypeNotSupportedFormatedContent, ext, file)
                                        );
                                    continue;
                                }
                                else
                                {
                                    try
                                    {
                                        WshShell shell = new(); //Create a new WshShell Interface
                                        IWshShortcut link = (IWshShortcut)shell.CreateShortcut(file);

                                        CustomDialog _dialog = new() { Title = Strings.AddSlicer };
                                        NewSlicerDialogViewModel newSlicerViewModel = new(async instance =>
                                        {
                                            await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                                            await DispatchManager.UpdateUIThreadSaveAsync(() =>
                                            {
                                                Slicers.Add(new Slicer3d()

                                                {
                                                    Id = instance.Id,
                                                    SlicerName = instance.SlicerName,
                                                    ExecutionType = instance.SlicerGroup,
                                                    InstallationPath = instance.SlicerPath,
                                                    DownloadUri = instance.SlicerPath,

                                                });
                                            });
                                            LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, Slicers[Slicers.Count - 1].SlicerName));
                                        }, instance =>
                                        {
                                            _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                                        },
                                        _dialogCoordinator,
                                        link.TargetPath
                                        );
                                        _dialog.Content = new NewSlicerDialog()
                                        {
                                            DataContext = newSlicerViewModel
                                        };
                                        await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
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
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand AddNewSlicerCommand => new RelayCommand(async (p) => await AddNewSlicer());
        [RelayCommand]
        async Task AddNewSlicer()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.AddSlicer };
                NewSlicerDialogViewModel newSlicerViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    Slicers.Add(new Slicer3d()
                    {
                        Id = instance.Id,
                        SlicerName = instance.SlicerName,
                        ExecutionType = instance.SlicerGroup,
                        InstallationPath = instance.SlicerPath,
                        DownloadUri = instance.SlicerPath
                    });
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, Slicers[Slicers.Count - 1].SlicerName));
                }, instance =>
                {
                    _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                _dialogCoordinator
                );

                _dialog.Content = new NewSlicerDialog()
                {
                    DataContext = newSlicerViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand AddNewSlicerChildWindowCommand => new RelayCommand(async (p) => await AddNewSlicerChildWindow());
        [RelayCommand]
        async Task AddNewSlicerChildWindow()
        {
            try
            {
                ChildWindow _childWindow = new()
                {
                    Title = Strings.AddSlicer,
                    AllowMove = true,
                    ShowCloseButton = false,
                    CloseByEscape = false,
                    IsModal = true,
                    OverlayBrush = new SolidColorBrush() { Opacity = 0.7, Color = (Color)Application.Current.Resources["MahApps.Colors.Gray2"] },
                    Padding = new Thickness(50),
                };
                NewSlicerDialogViewModel newSlicerViewModel = new(instance =>
                {
                    _childWindow.Close();
                    Slicers.Add(new Slicer3d()
                    {
                        Id = instance.Id,
                        SlicerName = instance.SlicerName,
                        ExecutionType = instance.SlicerGroup,
                        InstallationPath = instance.SlicerPath,
                        DownloadUri = instance.DownloadUri,
                    });
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, Slicers[Slicers.Count - 1].SlicerName));
                }, instance =>
                {
                    _childWindow.Close();
                },
                    _dialogCoordinator
                );

                _childWindow.Content = new NewSlicerDialog()
                {
                    DataContext = newSlicerViewModel
                };
                await ChildWindowManager.ShowChildWindowAsync(Application.Current.MainWindow, _childWindow);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand DeleteSlicerCommand => new RelayCommand(async (p) => await DeleteSlicerAction(p));
        [RelayCommand]
        async Task DeleteSlicer(object p)
        {
            try
            {
                if (p is Slicer3d slicer)
                {
                    MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogDeleteSlicerHeadline,
                        string.Format(Strings.DialogDeleteSlicerFormatedContent, slicer.SlicerName),
                        MessageDialogStyle.AffirmativeAndNegative
                        );
                    if (res == MessageDialogResult.Affirmative)
                    {
                        Slicers.Remove(slicer);
                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, slicer.SlicerName));
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand DeleteSlicersCommand => new RelayCommand(async (p) => await DeleteSlicersAction(p));
        [RelayCommand]
        async Task DeleteSlicers(object items)
        {
            try
            {
                //var type = items.GetType();
                if (items is IList<Slicer3d> slicers)
                {
                    MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogDeleteSlicersHeadline,
                        Strings.DialogDeleteSlicersContent,
                        MessageDialogStyle.AffirmativeAndNegative
                        );
                    if (res == MessageDialogResult.Affirmative)
                    {
                        for (int i = 0; i < slicers.Count; i++)
                        {
                            Slicer3d slicer = slicers[i];
                            LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, slicer.SlicerName));
                            Slicers.Remove(slicer);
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

        //public ICommand DeleteSelectedSlicersCommand => new RelayCommand(async (p) => await DeleteSelectedSlicers());
        [RelayCommand]
        async Task DeleteSelectedSlicers()
        {
            try
            {
                MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                       Strings.DialogDeleteSlicersHeadline, Strings.DialogDeleteSlicersContent,
                       MessageDialogStyle.AffirmativeAndNegative
                       );
                if (res == MessageDialogResult.Affirmative)
                {
                    IList collection = new ArrayList(SelectedSlicersView);
                    for (int i = 0; i < collection.Count; i++)
                    {
                        if (collection[i] is not SlicerViewInfo obj)
                            continue;
                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, obj.Name));
                        Slicers.Remove(obj.Slicer);
                    }
                    OnPropertyChanged(nameof(Slicers));
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand EditSelectedSlicerCommand => new RelayCommand(async (p) => await EditSelectedSlicer());
        [RelayCommand]
        async Task EditSelectedSlicer()
        {
            try
            {
                Slicer3d? selectedSlicer = SelectedSlicerView.Slicer;
                CustomDialog _dialog = new() { Title = Strings.EditPrinter };
                NewSlicerDialogViewModel newSlicerViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    Slicers.Remove(selectedSlicer);
                    Slicers.Add(new Slicer3d()
                    {
                        Id = instance.Id,
                        SlicerName = instance.SlicerName,
                        ExecutionType = instance.SlicerGroup,
                        InstallationPath = instance.SlicerPath,
                        DownloadUri = instance.DownloadUri,
                    });
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, Slicers[Slicers.Count - 1].SlicerName));
                }, instance =>
                {
                    _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                _dialogCoordinator,
                selectedSlicer
                );

                _dialog.Content = new NewSlicerDialog()
                {
                    DataContext = newSlicerViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        // Edit Action from Template
        //public ICommand EditSlicerCommand => new RelayCommand(async (p) => await EditSlicerAction(p));
        [RelayCommand]
        async Task EditSlicer(object slicer)
        {
            try
            {
                if (slicer is not Slicer3d selectedSlicer)
                {
                    return;
                }
                CustomDialog _dialog = new() { Title = Strings.EditSlicer };
                NewSlicerDialogViewModel newSlicerViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    Slicers.Remove(selectedSlicer);
                    Slicers.Add(new Slicer3d()
                    {
                        Id = instance.Id,
                        SlicerName = instance.SlicerName,
                        ExecutionType = instance.SlicerGroup,
                        InstallationPath = instance.SlicerPath,
                        DownloadUri = instance.DownloadUri
                    });
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, Slicers[Slicers.Count - 1].SlicerName));
                }, instance =>
                {
                    _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                _dialogCoordinator,
                selectedSlicer
                );

                _dialog.Content = new NewSlicerDialog()
                {
                    DataContext = newSlicerViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand RunSlicerFromTemplateCommand => new RelayCommand((p) => RunSlicerFromTemplateAction(p));
        [RelayCommand]
        void RunSlicerFromTemplate(object slicer)
        {
            try
            {
                if (slicer is not Slicer3d selectedSlicer)
                {
                    return;
                }
                FileManager.OpenFileOrParentFolder(selectedSlicer.InstallationPath);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        //public ICommand DeleteSlicerFromTemplateCommand => new RelayCommand(async (p) => await DeleteSlicerFromTemplateAction(p));
        [RelayCommand]
        async Task DeleteSlicerFromTemplate(object obj)
        {
            try
            {
                MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                       Strings.DialogDeleteSlicersHeadline, Strings.DialogDeleteSlicersContent,
                       MessageDialogStyle.AffirmativeAndNegative
                       );
                if (res == MessageDialogResult.Affirmative)
                {
                    if (obj is Slicer3d slicer)
                    {
                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, slicer.SlicerName));
                        Slicers.Remove(slicer);
                        OnPropertyChanged(nameof(Slicers));
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        #endregion

        #region SlicerCommands
        //public ICommand AddNewSlicerCommandCommand => new RelayCommand(async (p) => await AddNewSlicerCommand());
        [RelayCommand]
        async Task AddNewSlicerCommand()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.AddSlicerCommand };
                NewSlicerCommandDialogViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        SlicerCommands.Add(new Slicer3dCommand()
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

        //public ICommand AddNewSlicerCommandChildWindowCommand => new RelayCommand(async (p) => await AddNewSlicerCommandChildWindow());
        [RelayCommand]
        async Task AddNewSlicerCommandChildWindow()
        {
            try
            {
                ChildWindow _childWindow = new()
                {
                    Title = Strings.AddSlicerCommand,
                    AllowMove = true,
                    ShowCloseButton = false,
                    CloseByEscape = false,
                    IsModal = true,
                    OverlayBrush = new SolidColorBrush() { Opacity = 0.7, Color = (Color)Application.Current.Resources["MahApps.Colors.Gray2"] },
                    Padding = new Thickness(50),
                };
                NewSlicerCommandDialogViewModel newViewModel = new(instance =>
                {
                    _childWindow.Close();
                    DispatchManager.UpdateUIThreadSave(() =>
                    {
                        SlicerCommands.Add(new Slicer3dCommand()
                        {
                            Name = instance.Name,
                            Slicer = instance.Slicer,
                            Command = instance.SlicerCommand,
                            AutoAddFilePath = instance.AutoAddFilePath,
                            OutputFilePatternString = instance.OutputFileFormat,
                        });
                    });
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, Slicers[Slicers.Count - 1].SlicerName));
                }, instance =>
                {
                    _childWindow.Close();
                },
                    _dialogCoordinator
                );
                _childWindow.Content = new NewSlicerCommandDialogView()
                {
                    DataContext = newViewModel
                };
                await ChildWindowManager.ShowChildWindowAsync(Application.Current.MainWindow, _childWindow);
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

        //public ICommand DeleteSlicerCommandCommand => new RelayCommand(async (p) => await DeleteSlicerCommandAction(p));
        [RelayCommand]
        async Task DeleteSlicerCommand(object p)
        {
            try
            {
                if (p is Slicer3dCommand scmd)
                {
                    MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogDeleteSlicerHeadline,
                        string.Format(Strings.DialogDeleteSlicerFormatedContent, scmd.Name),
                        MessageDialogStyle.AffirmativeAndNegative
                        );
                    if (res == MessageDialogResult.Affirmative)
                    {
                        await DispatchManager.UpdateUIThreadSaveAsync(() => SlicerCommands.Remove(scmd));
                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, scmd.Name));
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand DeleteSlicerCommandsCommand => new RelayCommand(async (p) => await DeleteSlicerCommandsAction(p));
        [RelayCommand]
        async Task DeleteSlicerCommands(object items)
        {
            try
            {
                //var type = items.GetType();
                if (items is IList<Slicer3dCommand> scmds)
                {
                    MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogDeleteSlicersHeadline,
                        Strings.DialogDeleteSlicersContent,
                        MessageDialogStyle.AffirmativeAndNegative
                        );
                    if (res == MessageDialogResult.Affirmative)
                    {
                        for (int i = 0; i < scmds.Count; i++)
                        {
                            Slicer3dCommand scmd = scmds[i];
                            LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, scmd.Name));
                            await DispatchManager.UpdateUIThreadSaveAsync(() => SlicerCommands.Remove(scmd));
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

        //public ICommand DeleteSelectedSlicerCommandsCommand => new RelayCommand(async (p) => await DeleteSelectedSlicerCommandsAction());
        [RelayCommand]
        async Task DeleteSelectedSlicerCommands()
        {
            try
            {
                MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                       Strings.DialogDeleteSlicersHeadline, Strings.DialogDeleteSlicersContent,
                       MessageDialogStyle.AffirmativeAndNegative
                       );
                if (res == MessageDialogResult.Affirmative)
                {
                    IList collection = new ArrayList(SelectedSlicerCommandsView);
                    for (int i = 0; i < collection.Count; i++)
                    {
                        if (collection[i] is not Slicer3dCommand obj)
                        {
                            continue;
                        }
                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, obj.Name));
                        await DispatchManager.UpdateUIThreadSaveAsync(() => SlicerCommands.Remove(obj));
                    }
                    OnPropertyChanged(nameof(Slicers));
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand EditSelectedSlicerCommandCommand => new RelayCommand(async (p) => await EditSelectedSlicerCommand());
        [RelayCommand]
        async Task EditSelectedSlicerCommand()
        {
            try
            {
                Slicer3dCommand selectedSlicerCommand = SelectedSlicerCommandView;
                CustomDialog _dialog = new() { Title = Strings.EditSlicerCommand };
                NewSlicerCommandDialogViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        SlicerCommands.Remove(selectedSlicerCommand);
                        SlicerCommands.Add(new Slicer3dCommand()
                        {
                            Name = instance.Name,
                            Slicer = instance.Slicer,
                            Command = instance.SlicerCommand,
                            AutoAddFilePath = instance.AutoAddFilePath,
                            OutputFilePatternString = instance.OutputFileFormat,
                        });
                    });
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, SlicerCommands[SlicerCommands.Count - 1].Name));
                }, instance =>
                {
                    _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                _dialogCoordinator,
                selectedSlicerCommand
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

        // Edit Action from Template
        //public ICommand EditSlicerCommandCommand => new RelayCommand(async (p) => await EditSlicerCommandAction(p));
        [RelayCommand]
        async Task EditSlicerCommand(object slicerCommand)
        {
            try
            {
                if (slicerCommand is not Slicer3dCommand selectedSlicerCommand)
                {
                    return;
                }
                CustomDialog _dialog = new() { Title = Strings.EditSlicerCommand };
                NewSlicerCommandDialogViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        SlicerCommands.Remove(selectedSlicerCommand);
                        SlicerCommands.Add(new Slicer3dCommand()
                        {
                            Name = instance.Name,
                            Slicer = instance.Slicer,
                            Command = instance.SlicerCommand,
                            AutoAddFilePath = instance.AutoAddFilePath,
                            OutputFilePatternString = instance.OutputFileFormat
                        });
                    });
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, SlicerCommands[SlicerCommands.Count - 1].Name));
                }, instance =>
                {
                    _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                _dialogCoordinator,
                selectedSlicerCommand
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

        //public ICommand DeleteSlicerCommandFromTemplateCommand => new RelayCommand(async (p) => await DeleteSlicerCommandFromTemplateAction(p));
        [RelayCommand]
        async Task DeleteSlicerCommandFromTemplate(object obj)
        {
            try
            {
                MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                       Strings.DialogDeleteSlicersHeadline, Strings.DialogDeleteSlicersContent,
                       MessageDialogStyle.AffirmativeAndNegative
                       );
                if (res == MessageDialogResult.Affirmative)
                {
                    if (obj is Slicer3dCommand scmd)
                    {
                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, scmd.Name));
                        await DispatchManager.UpdateUIThreadSaveAsync(() =>
                        {
                            SlicerCommands.Remove(scmd);
                            OnPropertyChanged(nameof(SlicerCommands));
                        });
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        #endregion

        #endregion

        #region Methods
        void CreateSlicerViewInfos()
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                Canvas c = new();
                c.Children.Add(new PackIconMaterial { Kind = PackIconMaterialKind.Printer3d });
                SlicerViews = new CollectionViewSource
                {
                    Source = (Slicers.Select(p => new SlicerViewInfo()
                    {
                        Name = p.SlicerName.ToString(),
                        Slicer = p,
                        Icon = c,
                        Group = (SlicerViewManager.Group)Enum.Parse(typeof(SlicerViewManager.Group), p.ExecutionType.ToString(), true),
                    })).ToList()
                }.View;
                SlicerViews.SortDescriptions.Add(new SortDescription(nameof(SlicerViewManager.Group), ListSortDirection.Ascending));
                SlicerViews.GroupDescriptions.Add(new PropertyGroupDescription(nameof(SlicerViewManager.Group)));
            });
        }

        void CreateSlicerCommandViewInfos()
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                SlicerCommandViews = new CollectionViewSource
                {
                    Source = (SlicerCommands.Select(p => p)).ToList()
                }.View;
                SlicerCommandViews.SortDescriptions.Add(new SortDescription(nameof(Slicer3dCommand.Name), ListSortDirection.Ascending));
                SlicerCommandViews.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Slicer3dCommand.Slicer)));
            });
        }

        #endregion

        #region Lifecycle
        public async Task OnViewVisibleAsync()
        {
            await Task.Run(async () =>
            {
                await LoadDatabaseSettings();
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
