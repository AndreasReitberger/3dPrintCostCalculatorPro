using AndreasReitberger.Parser.Gcode;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using MahApps.Metro.Controls.Dialogs;
using MahApps.Metro.IconPacks;
using MahApps.Metro.Controls;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models;
using PrintCostCalculator3d.Models.Documentation;
using PrintCostCalculator3d.Models.Events;
using PrintCostCalculator3d.Models.Exporter;
using PrintCostCalculator3d.Models.Files;
using PrintCostCalculator3d.Models.Messaging;
using PrintCostCalculator3d.Models.Syncfusion;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using PrintCostCalculator3d.ViewModels.Dialogs;
using PrintCostCalculator3d.Views.Dialogs;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using EventManager = PrintCostCalculator3d.Models.EventLogger.EventManager;

namespace PrintCostCalculator3d.ViewModels.Dashboard
{
    public partial class DashboardCalculatorViewModel
    {
        #region File Commands
        //public ICommand SaveCalculationCommand => new RelayCommand(async (p) => await SaveCalculationAction());
        [RelayCommand]
        async Task SaveCalculation()
        {
            try
            {
                if (Calculation is not null)
                {
                    System.Windows.Forms.SaveFileDialog saveFileDialog = new()
                    {
                        Filter = StaticStrings.FilterCalculationFileLibrary,
                    };
                    if (saveFileDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                    {
                        try
                        {
                            bool result = Calculator3dExporter.EncryptAndSerialize(saveFileDialog.FileName, Calculation);
                            LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventCalculationSavedFormated, Calculation.Name, saveFileDialog.FileName));
                            if (result)
                            {
                                MessageDialogResult res = await DialogCoordinator.ShowMessageAsync(this, Strings.DialogExportToFileSucceededHeadline,
                                    string.Format(Strings.DialogExportToFileSucceededForamtedContent, saveFileDialog.FileName),
                                    MessageDialogStyle.AffirmativeAndNegative, new MetroDialogSettings()
                                    {
                                        AffirmativeButtonText = Strings.OpenFolder,
                                        NegativeButtonText = Strings.Close
                                    });
                                if (res == MessageDialogResult.Affirmative)
                                {
                                    string? folder = Path.GetDirectoryName(saveFileDialog.FileName);
                                    FileManager.OpenFileOrParentFolder(folder, openFolder: true);
                                }
                            }
                        }
                        catch (Exception exc)
                        {
                            _ = await DialogCoordinator.ShowMessageAsync(this,
                                Strings.DialogSaveCalculationFailedHeadline,
                                Strings.DialogSaveCalculationFailedContent
                                );
                            LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                            EventManager.Instance.LogError(exc);
                        }
                    }
                }
                else
                {
                    _ = await DialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogRunCalculationFirstHeadline,
                        Strings.DialogRunCalculationFirstContent
                        );
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand LoadCalculationCommand => new RelayCommand(async (p) => await LoadCalculationAction());
        [RelayCommand]
        async Task LoadCalculation()
        {
            try
            {
                System.Windows.Forms.OpenFileDialog openFileDialog = new()
                {
                    // Allow to also load all calculations for awhile
                    Filter = StaticStrings.FilterCalculationFileAll,
                };

                if (openFileDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    try
                    {
                        Calculation3dEnhanced temp = new();
                        string fileExtension = Path.GetExtension(openFileDialog.FileName);
                        switch (fileExtension)
                        {
                            // Old calculation format
                            case ".3dc":
                                throw new NotSupportedException(string.Format(Strings.FormatNotSupportedAnyMore, fileExtension));
                            case ".3dcx":
                                temp = Calculator3dExporter.DecryptAndDeserialize(openFileDialog.FileName);
                                break;
                            default:
                                break;
                        }
                        await LoadCalculation(temp);
                    }
                    catch (Exception exc)
                    {
                        LogHelper.LogErrorThreadSave(logger, exc.Message);
                        EventManager.Instance.LogError(exc);
                        _ = await DialogCoordinator.ShowMessageAsync(this,
                            Strings.DialogLoadCalculationFailedHeadline,
                            Strings.DialogLoadCalculationFailedContent
                        );
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand SelectedGcodeChangedCommand => new RelayCommand((p) => SelectedGcodeChangedAction(p));
        [RelayCommand]
        void SelectedGcodeChanged(object p)
        {
            try
            {
                Gcode? gcode = Gcode;
                // Update 2D/3D viewers
                WeakReferenceMessenger.Default.Send(new GcodesChangedMessage() { Gcode = gcode, Action = MessagingAction.SetSelected });
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand AddCustomAdditionCommand => new RelayCommand(async (p) => await AddCustomAdditionAction());
        [RelayCommand]
        async Task AddCustomAddition()
        {
            try
            {
                CustomDialog _dialog = new()
                {
                    Title = Strings.NewCustomAddition
                };
                NewCustomAdditionDialogViewModel newViewModel = new(async instance =>
                {
                    await DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    CustomAddition customAddition = InstanceConverter.GetCustomAdditionFromInstance(instance);
                    await DatabaseHandler.Instance.SetCustomAdditionWithChildrenAsync(customAddition);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        CustomAdditions.Add(new CustomAddition()
                        {
                            Name = instance.Name,
                            Order = instance.Order,
                            Percentage = instance.Percentage,
                            CalculationType = instance.CalculationType,
                        });
                    });
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, CustomAdditions[CustomAdditions.Count - 1].Name));
                }, instance =>
                {
                    _ = DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                    DialogCoordinator
                );
                _dialog.Content = new NewCustomAdditionDialogView()
                {
                    DataContext = newViewModel
                };
                await DialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
                _ = await DialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogExceptionHeadline,
                        string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                        );
            }
        }

        //public ICommand SliceSelectedStlFilesCommand => new RelayCommand(async (p) => await SliceSelectedStlFilesAction());
        [RelayCommand]
        async Task SliceSelectedStlFiles()
        {
            try
            {
                ObservableCollection<Stl> _files = [.. SelectedStlFiles.Cast<Stl>().ToList()];
                CustomDialog _dialog = new() { Title = Strings.PrepareSlicing };
                _dialog.Style = Application.Current.FindResource("FullWidthDialogStyle") as Style;

                SliceStlDialogViewModel newSlicerDialogViewModel = new(async instance =>
                {
                    await DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    if (instance.SlicerName.ExecutionType == SlicerExecutionType.CLI)
                    {
                        ObservableCollection<string> files = instance.FilesForImport;
                        if (files.Count > 0)
                        {
                            MessageDialogResult res = await DialogCoordinator.ShowMessageAsync(this,
                                 Strings.DialogFilesToImportHeadline,
                                 string.Format(Strings.DialogFilesToImportFormatedContent, files.Count)
                                 );
                            if (res == MessageDialogResult.Affirmative)
                            {
                                foreach (string file in files)
                                {
                                    //var result = await readFileInformation(file);
                                }
                            }
                        }
                    }
                    else
                    {
                        MessageDialogResult res = await DialogCoordinator.ShowMessageAsync(this,
                            Strings.DialogImportedSlicedGcodeFilesHeadline,
                            Strings.DialogImportedSlicedGcodeFilesContent,
                            MessageDialogStyle.AffirmativeAndNegative);
                        if (res == MessageDialogResult.Affirmative)
                        {
                            System.Windows.Forms.OpenFileDialog openFileDialog = new()
                            {
                                Filter = StaticStrings.FilterGCodeFile,
                            };

                            if (openFileDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                            {
                                foreach (string file in openFileDialog.FileNames)
                                {

                                    bool result = true;//await readFileInformation(file);
                                    if (result)
                                    {
                                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventFileLoadedForamated, file));
                                    }
                                    else
                                    {
                                        LogHelper.LogWarningThreadSave(logger, string.Format(Strings.EventCouldNotReadFileInformation, file));
                                    }
                                }

                            }
                        }
                    }
                }, instance =>
                {
                    DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                DialogCoordinator,
                _files
                );

                _dialog.Content = new SliceStlFilesDialog()
                {
                    DataContext = newSlicerDialogViewModel
                };
                await DialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
                _ = await DialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogExceptionHeadline,
                    string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                    );
            }
        }

        //public ICommand SliceSelectedStlFilesChildWindowCommand => new RelayCommand(async (p) => await SliceSelectedStlFilesChildWindowAction());
        [RelayCommand]
        async Task SliceSelectedStlFilesChildWindow()
        {
            try
            {
                ObservableCollection<Stl> _files = [.. SelectedStlFiles.Cast<Stl>().ToList()];

                ChildWindow _childWindow = new()
                {
                    Title = Strings.PrepareSlicing,
                    AllowMove = true,
                    ShowTitleBarCloseButton = false,
                    CloseByEscape = false,
                    IsModal = true,
                    OverlayBrush = new SolidColorBrush() { Opacity = 0.7, Color = (Color)Application.Current.Resources["MahApps.Colors.Gray2"] },
                    Padding = new Thickness(50),
                };
                SliceStlDialogViewModel newSlicerDialogViewModel = new(async instance =>
                {
                    _childWindow.Close();
                    if (instance.SlicerName.ExecutionType == SlicerExecutionType.CLI)
                    {
                        ObservableCollection<string> files = instance.FilesForImport;
                        if (files?.Count > 0)
                        {
                            MessageDialogResult res = await DialogCoordinator.ShowMessageAsync(this,
                                 Strings.DialogFilesToImportHeadline,
                                 string.Format(Strings.DialogFilesToImportFormatedContent, files.Count),
                                 MessageDialogStyle.AffirmativeAndNegative
                                 );
                            if (res == MessageDialogResult.Affirmative)
                            {
                                foreach (string file in files)
                                {
                                    //var result = await readFileInformation(file);
                                }
                            }
                        }
                    }
                    else
                    {
                        MessageDialogResult res = await DialogCoordinator.ShowMessageAsync(this,
                            Strings.DialogImportedSlicedGcodeFilesHeadline,
                            Strings.DialogImportedSlicedGcodeFilesContent,
                            MessageDialogStyle.AffirmativeAndNegative);
                        if (res == MessageDialogResult.Affirmative)
                        {
                            System.Windows.Forms.OpenFileDialog openFileDialog = new()
                            {
                                Filter = StaticStrings.FilterGCodeFile,
                            };

                            if (openFileDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                            {
                                foreach (string file in openFileDialog.FileNames)
                                {
                                    bool result = true; //await readFileInformation(file);
                                    if (result)
                                    {
                                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventFileLoadedForamated, file));
                                    }
                                    else
                                    {
                                        LogHelper.LogWarningThreadSave(logger, string.Format(Strings.EventCouldNotReadFileInformation, file));
                                    }
                                }
                            }
                        }
                    }
                }, instance =>
                {
                    _childWindow.Close();
                },
                    DialogCoordinator,
                    _files
                );

                _childWindow.Content = new SliceStlFilesDialog()
                {
                    DataContext = newSlicerDialogViewModel,
                    Width = Application.Current.MainWindow.ActualWidth * 0.8,
                    Height = Application.Current.MainWindow.ActualHeight * 0.8,
                };
                await ChildWindowManager.ShowChildWindowAsync((MetroWindow)Application.Current.MainWindow, _childWindow);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        //public ICommand OpenStlFileLocationCommand => new RelayCommand(async (p) => await OpenStlFileLocationAction());
        [RelayCommand]
        async Task OpenStlFileLocation()
        {
            try
            {
                if (SelectedStlFiles?.Count == 0)
                {
                    return;
                }
                else if (SelectedStlFiles?.Count == 1)
                {
                    string? path = Path.GetDirectoryName(StlFile?.StlFilePath);
                    FileManager.OpenFileOrParentFolder(path);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventOpenFolderFormated, path));
                }
                else
                {
                    MessageDialogResult res = await DialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogOpenMultipleFileLocationsHeadline,
                        Strings.DialogOpenMultipleFileLocationsContent
                        );
                    if (res == MessageDialogResult.Affirmative && SelectedStlFiles is not null)
                    {
                        foreach (Stl file in SelectedStlFiles)
                        {
                            string? path = Path.GetDirectoryName(file.StlFilePath);
                            FileManager.OpenFileOrParentFolder(path);
                            LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventOpenFolderFormated, path));
                        }
                        OnPropertyChanged(nameof(StlFiles));
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand DeleteSelectedStlFilesCommand => new RelayCommand(async (p) => await DeleteSelectedStlFilesAction());
        [RelayCommand]
        async Task DeleteSelectedStlFiles()
        {
            try
            {
                MessageDialogResult res = await DialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogRemoveSelectedFilesFromListHeadline,
                    Strings.DialogRemoveSelectedFilesFromListContent,
                    MessageDialogStyle.AffirmativeAndNegative
                    );
                if (res == MessageDialogResult.Affirmative)
                {
                    try
                    {
                        IList collection = new ArrayList(SelectedStlFiles);
                        for (int i = 0; i < collection.Count; i++)
                        {
                            if (collection[i] is not Stl file)
                            {
                                continue;
                            }

                            LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, file.FileName));
                            await DispatchManager.UpdateUIThreadSaveAsync(() => _ = StlFiles.Remove(file));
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

        //public ICommand OpenGCodeFileLocationCommand => new RelayCommand(async (p) => await OpenGCodeFileLocationAction());
        [RelayCommand]
        async Task OpenGCodeFileLocation()
        {
            try
            {
                if (SelectedGcodeFiles?.Count == 0)
                {
                    return;
                }
                else if (SelectedGcodeFiles?.Count == 1)
                {
                    string? path = Path.GetDirectoryName(Gcode?.FilePath);
                    FileManager.OpenFileOrParentFolder(path);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventOpenFolderFormated, path));
                }
                else
                {
                    MessageDialogResult res = await DialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogOpenMultipleFileLocationsHeadline,
                        Strings.DialogOpenMultipleFileLocationsContent
                        );
                    if (res == MessageDialogResult.Affirmative && SelectedGcodeFiles is not null)
                    {
                        foreach (Gcode file in SelectedGcodeFiles)
                        {
                            string? path = Path.GetDirectoryName(file.FilePath);
                            FileManager.OpenFileOrParentFolder(path);
                            LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventOpenFolderFormated, path));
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

        //public ICommand OpenGCodeViewerCommand => new RelayCommand(async (p) => await OpenGCodeViewerAction());
        [RelayCommand]
        async Task OpenGCodeViewer()
        {
            try
            {
                ChildWindow _childWindow = new()
                {
                    Title = Strings.GCodeInfo,
                    AllowMove = true,
                    ShowTitleBarCloseButton = false,
                    CloseByEscape = false,
                    IsModal = true,
                    OverlayBrush = new SolidColorBrush() { Opacity = 0.7, Color = (System.Windows.Media.Color)Application.Current.Resources["MahApps.Colors.Gray2"] },
                    Padding = new Thickness(50),
                };
                GcodeEditorDialogViewModel newGcodeViewDialogViewModel = new(instance =>
                {
                    _childWindow.Close();

                }, instance =>
                {
                    _childWindow.Close();
                },
                    DialogCoordinator,
                    Gcode
                );

                _childWindow.Content = new GcodeEditorDialogView()
                {
                    DataContext = newGcodeViewDialogViewModel
                };
                await ChildWindowManager.ShowChildWindowAsync((MetroWindow)Application.Current.MainWindow, _childWindow);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand OpenGCodeViewerNewWindowCommand => new RelayCommand((p) => OpenGCodeViewerNewWindowAction());
        [RelayCommand]
        void OpenGCodeViewerNewWindow()
        {
            try
            {
                WeakReferenceMessenger.Default.Send(new NotificationMessage(SelectedGcodeFiles, "ShowGcodeEditor"));
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand DeleteSelectedGCodeFilesCommand => new RelayCommand(async (p) => await DeleteSelectedGCodeFilesAction(), p => DeleteSelectedGCodeFilesCommand_CanExecute());
        bool DeleteSelectedGCodeFilesCommand_CanExecute() => SelectedGcodeFiles?.Count > 0;

        [RelayCommand(CanExecute = nameof(DeleteSelectedGCodeFilesCommand_CanExecute))]
        async Task DeleteSelectedGCodeFiles()
        {
            try
            {
                MessageDialogResult res = await DialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogRemoveSelectedFilesFromListHeadline,
                    Strings.DialogRemoveSelectedFilesFromListContent,
                    MessageDialogStyle.AffirmativeAndNegative
                    );
                if (res == MessageDialogResult.Affirmative)
                {
                    try
                    {
                        IList collection = new ArrayList(SelectedGcodeFiles);
                        for (int i = 0; i < collection?.Count; i++)
                        {
                            if (collection[i] is not Gcode file)
                            {
                                continue;
                            }
                            LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, file.FileName));
                            WeakReferenceMessenger.Default.Send(new GcodesChangedMessage() { Gcode = file, Action = MessagingAction.Remove });
                            await DispatchManager.UpdateUIThreadSaveAsync(() => _ = Gcodes.Remove(file));
                        }
                        OnPropertyChanged(nameof(Gcodes));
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

        //public ICommand DeleteSelectedFilesCommand => new RelayCommand(async (p) => await DeleteSelectedFilesAction(), p => DeleteSelectedFilesCommand_CanExecute());
        bool DeleteSelectedFilesCommand_CanExecute() => SelectedFiles?.Count > 0;
        [RelayCommand(CanExecute = nameof(DeleteSelectedFilesCommand_CanExecute))]
        async Task DeleteSelectedFiles()
        {
            try
            {
                MessageDialogResult res = await DialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogRemoveSelectedFilesFromListHeadline,
                    Strings.DialogRemoveSelectedFilesFromListContent,
                    MessageDialogStyle.AffirmativeAndNegative
                    );
                if (res == MessageDialogResult.Affirmative)
                {
                    try
                    {
                        IList collection = new ArrayList(SelectedFiles);
                        for (int i = 0; i < collection.Count; i++)
                        {
                            if (collection[i] is not File3d file)
                            {
                                continue;
                            }
                            LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, file.FileName));
                            await DispatchManager.UpdateUIThreadSaveAsync(() => _ = Files.Remove(file));
                        }
                        OnPropertyChanged(nameof(Files));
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

        //public ICommand DeleteSelectedFileCommand => new RelayCommand(async (p) => await DeleteSelectedFileAction(p));
        [RelayCommand]
        async Task DeleteSelectedFile(object parameter)
        {
            try
            {
                if (parameter is File3d file)
                {
                    MessageDialogResult res = await DialogCoordinator.ShowMessageAsync(this,
                    string.Format(Strings.DialogDeleteSelectionFormatedHeadline, Strings.File),
                    string.Format(Strings.DialogDeleteSelectionFormatedContent, file.FileName),
                    MessageDialogStyle.AffirmativeAndNegative
                    );
                    if (res == MessageDialogResult.Affirmative)
                    {
                        try
                        {
                            if (Files.Remove(file))
                                OnPropertyChanged(nameof(Files));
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

        //public ICommand EditSelectedFileCommand => new RelayCommand(async (p) => await EditSelectedFileAction(p));
        [RelayCommand]
        async Task EditSelectedFile(object parameter)
        {
            try
            {
                if (parameter is File3d file)
                {
                    CustomDialog _dialog = new() { Title = Strings.ManualPrintJobInformation };
                    NewManualPrintJobInfoDialogViewModel newViewModel = new(async instance =>
                    {
                        await DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                        // Either use the volume or the weight
                        double volume = -1;
                        File3dWeight? weight = null;
                        if (instance.UseVolumeForCalculation)
                        {
                            volume = instance.Volume;
                        }
                        else
                        {
                            weight = new File3dWeight()
                            {
                                Weight = instance.Weight,
                                Unit = instance.Unit
                            };
                            // Needs to be saved first
                            await DatabaseHandler.Instance.SetModalWeightAsync(weight);
                        }

                        file.Name = instance.Name;
                        file.FileName = instance.Name;
                        file.PrintTime = instance.Duration;
                        file.Volume = volume;
                        file.Weight = weight ?? new();
                        file.Quantity = instance.Quantity;
                        // Save changes back to the database
                        await DatabaseHandler.Instance.SetFileWithChildrenAsync(file);
                        if (Calculation is not null)
                            await DatabaseHandler.Instance.SetCalculationWithChildrenAsync(Calculation);
                    }, instance =>
                    {
                        _ = DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    }
                    , DialogCoordinator
                    , file
                    );
                    _dialog.Content = new NewManualPrintJobInfoDialog()
                    {
                        DataContext = newViewModel
                    };
                    await DialogCoordinator.ShowMetroDialogAsync(this, _dialog);
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand ExportCalculationsCommand => new RelayCommand(async (p) => await ExportCalculationsAction());
        [RelayCommand]
        async Task ExportCalculations()
        {
            try
            {
                ObservableCollection<Calculation3dEnhanced> calculations = SelectedCalculationsView is not null ?
                    [.. SelectedCalculationsView.OfType<CalculationViewInfo>().ToList().Select(i => i.Calculation).ToList()] :
                    [];
                if (calculations.Count == 0) return;

                //If write to template is set
                //if (SettingsManager.Current.ExporterExcel_WriteToTemplate)
                if (DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.ExporterExcel_WriteToTemplate, false))
                {
                    CustomDialog _dialog = new() { Title = Strings.Export };
                    ExportCalculationDialogViewModel exportCalculationsViewModel = new(async instance =>
                    {
                        await DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                        bool result = false;
                        foreach (ExporterTemplate template in instance.Templates)
                        {
                            ExcelHandler.WriteCalculationsToExporterTemplate(calculations, instance.ExportPath, template, CultureInfo.CurrentCulture, instance.ExportAsPdf);
                            if (!result)
                                break;
                        }
                        if (result)
                        {
                            MessageDialogResult res = await DialogCoordinator.ShowMessageAsync(this, Strings.DialogExportToFileSucceededHeadline,
                                    string.Format(Strings.DialogExportToFileSucceededForamtedContent, instance.ExportPath),
                                    MessageDialogStyle.AffirmativeAndNegative, new MetroDialogSettings()
                                    {
                                        AffirmativeButtonText = Strings.OpenFolder,
                                        NegativeButtonText = Strings.Close
                                    });
                            if (res == MessageDialogResult.Affirmative)
                            {
                                string? folder = Path.GetDirectoryName(instance.ExportPath);
                                FileManager.OpenFileOrParentFolder(folder, openFolder: true);
                            }
                        }
                    }, instance =>
                    {
                        DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    }
                    , Calculations
                    , ExporterTarget.List
                    , DialogCoordinator
                    );

                    _dialog.Content = new ExportCalculationsDialogView()
                    {
                        DataContext = exportCalculationsViewModel
                    };
                    await DialogCoordinator.ShowMetroDialogAsync(this, _dialog);
                }
                //
                else
                {
                    string filePath = FileManager.SaveFile(StaticStrings.FilterExcelFile, file: Strings.Calculations);
                    if (!string.IsNullOrEmpty(filePath))
                    {
                        FileInfo info = new(filePath);
                        try
                        {
                            bool result = ExcelHandler.ExportCaclulations(calculations, filePath, CultureInfo.CurrentCulture, false);
                            if (result)
                            {
                                MessageDialogResult res = await DialogCoordinator.ShowMessageAsync(this, Strings.DialogExportToFileSucceededHeadline,
                                    string.Format(Strings.DialogExportToFileSucceededForamtedContent, info.Name),
                                    MessageDialogStyle.AffirmativeAndNegativeAndSingleAuxiliary, new MetroDialogSettings()
                                    {
                                        AffirmativeButtonText = Strings.OpenFile,
                                        FirstAuxiliaryButtonText = Strings.OpenFolder,
                                        NegativeButtonText = Strings.Close
                                    });
                                if (res == MessageDialogResult.Affirmative)
                                {
                                    FileManager.OpenFileOrParentFolder(filePath);
                                }
                                else if (res == MessageDialogResult.FirstAuxiliary)
                                {
                                    string? folder = Path.GetDirectoryName(filePath);
                                    FileManager.OpenFileOrParentFolder(folder, openFolder: true);
                                }
                            }
                        }
                        catch (Exception exc)
                        {
                            _ = await DialogCoordinator.ShowMessageAsync(this,
                                Strings.DialogSaveCalculationFailedHeadline,
                                Strings.DialogSaveCalculationFailedContent
                                );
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

        //public ICommand ExportCalculationCommand => new RelayCommand(async (p) => await ExportCalculationAction(p));
        [RelayCommand]
        async Task ExportCalculation(object calc)
        {
            try
            {
                if (calc is not Calculation3dEnhanced currentCalculation)
                {
                    return;
                }
                if (DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.ExporterExcel_WriteToTemplate, false))
                {
                    CustomDialog _dialog = new() { Title = Strings.Export };
                    ExportCalculationDialogViewModel exportCalculationsViewModel = new(async instance =>
                    {
                        await DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                        bool result = false;
                        foreach (ExporterTemplate template in instance.SelectedTemplates)
                        {
                            result = ExcelHandler.WriteCalculationToExporterTemplate(currentCalculation, instance.ExportPath, template, CultureInfo.CurrentCulture, instance.ExportAsPdf);
                            if (!result)
                            {
                                break;
                            }
                        }
                        if (result)
                        {
                            MessageDialogResult res = await DialogCoordinator.ShowMessageAsync(this, Strings.DialogExportToFileSucceededHeadline,
                                    string.Format(Strings.DialogExportToFileSucceededForamtedContent, instance.ExportPath),
                                    MessageDialogStyle.AffirmativeAndNegative, new MetroDialogSettings()
                                    {
                                        AffirmativeButtonText = Strings.OpenFolder,
                                        NegativeButtonText = Strings.Close
                                    });
                            if (res == MessageDialogResult.Affirmative)
                            {
                                FileManager.OpenFileOrParentFolder(instance.ExportPath, openFolder: true);
                            }
                        }
                    }, instance =>
                    {
                        _ = DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    }
                    , Calculations
                    , ExporterTarget.Single
                    , DialogCoordinator
                    );

                    _dialog.Content = new ExportCalculationsDialogView()
                    {
                        DataContext = exportCalculationsViewModel
                    };
                    await DialogCoordinator.ShowMetroDialogAsync(this, _dialog);
                }
                //
                else
                {
                    string filePath = FileManager.SaveFile(StaticStrings.FilterExcelFile, file: Strings.Calculations);
                    if (!string.IsNullOrEmpty(filePath))
                    {
                        FileInfo info = new(filePath);
                        try
                        {
                            ObservableCollection<Calculation3dEnhanced> calculations = [currentCalculation];
                            bool result = ExcelHandler.ExportCaclulations(calculations, filePath, CultureInfo.CurrentCulture, false);
                            if (result)
                            {
                                MessageDialogResult res = await DialogCoordinator.ShowMessageAsync(this, Strings.DialogExportToFileSucceededHeadline,
                                    string.Format(Strings.DialogExportToFileSucceededForamtedContent, info.Name),
                                    MessageDialogStyle.AffirmativeAndNegativeAndSingleAuxiliary, new MetroDialogSettings()
                                    {
                                        AffirmativeButtonText = Strings.OpenFile,
                                        FirstAuxiliaryButtonText = Strings.OpenFolder,
                                        NegativeButtonText = Strings.Close
                                    });
                                if (res == MessageDialogResult.Affirmative)
                                {
                                    FileManager.OpenFileOrParentFolder(filePath);
                                }
                                else if (res == MessageDialogResult.FirstAuxiliary)
                                {
                                    string? folder = Path.GetDirectoryName(filePath);
                                    FileManager.OpenFileOrParentFolder(folder, openFolder: true);
                                }
                            }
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

        //public ICommand SaveCalculationFromTemplateCommand => new RelayCommand(async (p) => await SaveCalculationFromTemplateAction(p));
        [RelayCommand]
        async Task SaveCalculationFromTemplate(object calc)
        {
            try
            {
                if (calc is not Calculation3dEnhanced currentCalculation)
                {
                    return;
                }
                string filePath = FileManager.SaveFile(StaticStrings.FilterCalculationFileLibrary, file: Strings.Calculations);
                if (!string.IsNullOrEmpty(filePath))
                {
                    try
                    {
                        bool result = Calculator3dExporter.EncryptAndSerialize(filePath, Calculation);
                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventCalculationSavedFormated, Calculation.Name, filePath));
                        if (result)
                        {
                            MessageDialogResult res = await DialogCoordinator.ShowMessageAsync(this, Strings.DialogExportToFileSucceededHeadline,
                                string.Format(Strings.DialogExportToFileSucceededForamtedContent, filePath),
                                MessageDialogStyle.AffirmativeAndNegativeAndSingleAuxiliary, new MetroDialogSettings()
                                {
                                    AffirmativeButtonText = Strings.OpenFile,
                                    FirstAuxiliaryButtonText = Strings.OpenFolder,
                                    NegativeButtonText = Strings.Close
                                });
                            if (res == MessageDialogResult.Affirmative)
                            {
                                FileManager.OpenFileOrParentFolder(filePath);
                            }
                            else if (res == MessageDialogResult.FirstAuxiliary)
                            {
                                string? folder = Path.GetDirectoryName(filePath);
                                FileManager.OpenFileOrParentFolder(folder, openFolder: true);
                            }
                        }
                    }
                    catch (Exception exc)
                    {
                        _ = await DialogCoordinator.ShowMessageAsync(this,
                            Strings.DialogSaveCalculationFailedHeadline,
                            Strings.DialogSaveCalculationFailedContent
                            );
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

        //public ICommand LoadCalculationIntoCalculatorFromTemplateCommand => new RelayCommand((p) => LoadCalculationIntoCalculatorFromTemplateAction(p));
        [RelayCommand]
        void LoadCalculationIntoCalculatorFromTemplate(object calc)
        {
            try
            {
                if (calc is not Calculation3dEnhanced currentCalculation)
                {
                    return;
                }
                DispatchManager.UpdateUIThreadSave(() => Calculation = currentCalculation);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand ExportCalculationToExcelCommand => new RelayCommand(async (p) => await ExportCalculationToExcelAction());
        [RelayCommand]
        async Task ExportCalculationToExcel()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.Export };
                ExportCalculationDialogViewModel exportCalculationsViewModel = new(async instance =>
                {
                    await DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    foreach (ExporterTemplate template in instance.SelectedTemplates)
                    {
                        _ = ExcelHandler.WriteCalculationToExporterTemplate(SelectedCalculationView.Calculation, instance.ExportPath, template, CultureInfo.CurrentCulture, instance.ExportAsPdf);
                    }
                }, instance =>
                {
                    _ = DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                }
                , Calculations
                , ExporterTarget.Single
                , DialogCoordinator
                );

                _dialog.Content = new ExportCalculationsDialogView()
                {
                    DataContext = exportCalculationsViewModel
                };
                await DialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        #endregion

        #region Gcode
        //public ICommand SendGCodeFileCommand => new RelayCommand(async (p) => await SendGCodeFileAction(p));
        [RelayCommand]
        async Task SendGCodeFile(object parameter)
        {
            try
            {
                if (Gcode == null)
                {
                    _ = await DialogCoordinator.ShowMessageAsync(this,
                                    Strings.DialogNoFileSelectedHeadline,
                                    Strings.DialogNoFileSelectedContent,
                                    MessageDialogStyle.Affirmative);
                    return;
                }

                if (Gcode.IsOctoPrintGcodeAnalysis)
                {
                    _ = await DialogCoordinator.ShowMessageAsync(this,
                                    Strings.DialogGcodeCannotBeSentHeadline,
                                    string.Format(Strings.DialogGcodeCannotBeSentFormatContent, Gcode.FileName)
                                    , MessageDialogStyle.Affirmative);
                    return;
                }

                string? printServer = parameter as string;
                if (string.IsNullOrEmpty(printServer))
                {
                    return;
                }

                IsSendingGcode = true;

                // Use WeakReferenceMessenger for this


                IsSendingGcode = false;
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
                IsSendingGcode = false;
            }
        }

        //public ICommand DeleteSelectedGcodeFileCommand => new RelayCommand((p) => DeleteSelectedGcodeFileAction(p));
        [RelayCommand]
        void DeleteSelectedGcodeFile(object p)
        {
            try
            {
                if (p is Gcode gcode)
                {
                    if (Gcode == gcode)
                    {
                        // Clear 2D/3D views on deletion
                        WeakReferenceMessenger.Default.Send(new GcodesChangedMessage() { Gcode = gcode, Action = MessagingAction.ClearHelixView });
                    }
                    WeakReferenceMessenger.Default.Send(new GcodesChangedMessage() { Gcode = gcode, Action = MessagingAction.Remove });
                    _ = Gcodes.Remove(gcode);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, gcode.FileName));
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand AddPrintInformationManuallyCommand => new RelayCommand(async (p) => await AddPrintInformationManuallyAction());
        [RelayCommand]
        async Task AddPrintInformationManually()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.ManualPrintJobInformation };
                NewManualPrintJobInfoDialogViewModel newViewModel = new(async instance =>
                {
                    await DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    // Either use the volume or the weight
                    double volume = -1;
                    File3dWeight? weight = null;
                    if (instance.UseVolumeForCalculation)
                    {
                        volume = instance.Volume;
                    }
                    else
                    {
                        weight = new File3dWeight()
                        {
                            Weight = instance.Weight,
                            Unit = instance.Unit
                        };
                        await DatabaseHandler.Instance.SetModalWeightAsync(weight);
                    }
                    File3d file = new()
                    {
                        Name = instance.Name,
                        FileName = instance.Name,
                        PrintTime = instance.Duration,
                        Volume = volume,
                        Weight = weight ?? new(),
                        Quantity = instance.Quantity,
                    };
                    await DispatchManager.UpdateUIThreadSaveAsync(() => Files?.Add(file));
                    if (Files?.Count > 0)
                    {
                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, Files[^1]?.Name));
                    }
                    await DatabaseHandler.Instance.SetFileWithChildrenAsync(file);
                }, instance =>
                {
                    _ = DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                }
                , DialogCoordinator
                );

                _dialog.Content = new NewManualPrintJobInfoDialog()
                {
                    DataContext = newViewModel
                };

                await DialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
                _ = await DialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogExceptionHeadline,
                        string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                        );
            }
        }

        //public ICommand FileInfoDropDownCommand => new RelayCommand(async (p) => await FileInfoDropDownAction(p));
        [RelayCommand]
        async Task FileInfoDropDown(object parameter)
        {
            try
            {
                if (parameter is string target)
                {
                    if (target == Strings.BulkFileInput)
                    {
                        await AddBulkPrintInformation();
                    }
                    else if (target == Strings.ManualPrintJobInformation)
                    {
                        await AddPrintInformationManually();
                    }
                    else if (target == Strings.SelectFromList)
                    {
                        await SelectGcodeFromList();
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
                _ = await DialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogExceptionHeadline,
                        string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                        );
            }
        }

        //public ICommand AddBulkPrintInformationCommand => new RelayCommand(async (p) => await AddBulkPrintInformationAction());
        [RelayCommand]
        async Task AddBulkPrintInformation()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.BulkFileInput };
                BulkFileInfoInputDialogViewModel newViewModel = new(async instance =>
                {
                    await DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        if (instance?.Files is not null)
                        {
                            foreach (File3d? file in instance?.Files)
                            {
                                Files.Add(file);
                            }
                        }
                    });
                }, instance =>
                {
                    _ = DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                }
                , DialogCoordinator
                );
                _dialog.Content = new BulkFileInfoInputDialogView()
                {
                    DataContext = newViewModel
                };
                await DialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
                _ = await DialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogExceptionHeadline,
                        string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                        );
            }
        }

        //public ICommand SelectGcodeFromListCommand => new RelayCommand(async (p) => await SelectGcodeFromListAction());
        [RelayCommand]
        async Task SelectGcodeFromList()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.SelectFiles };
                SelectGcodesDialogViewModel newViewModel = new(async instance =>
                {
                    await DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    foreach (Gcode file in instance.SelectedGcodeFiles)
                    {
                        try
                        {
                            File3d? existingFile = Files?.FirstOrDefault(f => f?.Id == file?.Id);
                            if (existingFile is not null)
                            {
                                existingFile.Quantity += 1;
                            }
                            else
                            {
                                await DispatchManager.UpdateUIThreadSaveAsync(() =>
                                {
                                    Files?.Add(new File3d()
                                    {
                                        Id = file.Id,
                                        FileName = file.FileName,
                                        Name = file.FileName,
                                        FilePath = file.FilePath,
                                        PrintTime = file.PrintTime,
                                        Volume = file.ExtrudedFilamentVolume,
                                    });
                                });
                            }
                        }
                        catch (Exception exc)
                        {
                            LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                            EventManager.Instance.LogError(exc);
                            continue;
                        }
                    }
                    foreach (Stl file in instance.SelectedStlFiles)
                    {
                        try
                        {
                            string? printTime = null;
                            bool retry = false;
                            // If the file already exists, just update the quantity
                            File3d? existingFile = Files?.FirstOrDefault(f => f?.Id == file?.Id);
                            if (existingFile is not null)
                            {
                                existingFile.Quantity += 1;
                            }
                            else
                            {
                                do
                                {
                                    printTime = await DialogCoordinator.ShowInputAsync(this,
                                        Strings.DialogAddPrintTimeToFileHeadline,
                                        string.Format(Strings.DialogAddPrintTimeToFileFormatContent, file.FileName),
                                        new MetroDialogSettings()
                                        {
                                            AffirmativeButtonText = Strings.OK
                                        });
                                    if (double.TryParse(printTime, out double pt))
                                    {
                                        await DispatchManager.UpdateUIThreadSaveAsync(() =>
                                        {
                                            Files?.Add(new File3d()
                                            {
                                                Id = file.Id,
                                                FileName = file.FileName,
                                                Name = file.FileName,
                                                FilePath = file.StlFilePath,
                                                PrintTime = pt,
                                                Volume = file.Volume,
                                            });
                                        });
                                        retry = false;
                                    }
                                    else
                                    {
                                        retry = true;
                                        //printTime = null;
                                    }
                                }
                                while (retry && printTime is not null);
                            }
                        }
                        catch (Exception exc)
                        {
                            LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                            EventManager.Instance.LogError(exc);
                            continue;
                        }
                    }
                    foreach (File3d file in instance.SelectedFiles.OfType<FileViewInfo>().Select(v => v.File).OfType<File3d>())
                    {
                        try
                        {
                            // If the file already exists, just update the quantity
                            File3d? existingFile = Files?.FirstOrDefault(f => f?.Id == file?.Id);
                            if (existingFile is not null)
                            {
                                existingFile.Quantity += 1;
                            }
                            else
                            {
                                // It's needed to copy the file here, otherwise it will be unlinked from the previous calculation
                                File3d? newFile = file.Clone() as File3d;
                                if (newFile is not null)
                                {
                                    newFile.Id = Guid.NewGuid();
                                    newFile.Quantity = 1;
                                    await DispatchManager.UpdateUIThreadSaveAsync(() => Files?.Add(newFile));
                                }
                            }
                        }
                        catch (Exception exc)
                        {
                            LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                            EventManager.Instance.LogError(exc);
                            continue;
                        }
                    }
                }, instance =>
                {
                    _ = DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                    DialogCoordinator
                );
                _dialog.Content = new SelectGcodesDialogView()
                {
                    DataContext = newViewModel
                };
                await DialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
                _ = await DialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogExceptionHeadline,
                        string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                        );
            }
        }

        #endregion
    }
}
