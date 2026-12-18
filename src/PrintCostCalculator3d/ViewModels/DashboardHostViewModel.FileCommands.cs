using AndreasReitberger.API.OctoPrint;
using AndreasReitberger.API.OctoPrint.Models;
using AndreasReitberger.API.Repetier;
using AndreasReitberger.Parser.Gcode;
using AndreasReitberger.Parser.Gcode.Slicer;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Dragablz;
using MahApps.Metro.Controls.Dialogs;
using MahApps.Metro.IconPacks;
using MahApps.Metro.Controls;
using PrintCostCalculator3d.Controls;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models;
using PrintCostCalculator3d.Models.Events;
using PrintCostCalculator3d.Models.Exporter;
using PrintCostCalculator3d.Models.Files;
using PrintCostCalculator3d.Models.Messaging;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Models.Syncfusion;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.ViewModels.Dialogs;
using PrintCostCalculator3d.Views;
using PrintCostCalculator3d.Views.Dashboard;
using PrintCostCalculator3d.Views.Dialogs;
using PrintCostCalculator3d.Utilities;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using EventManager = PrintCostCalculator3d.Models.EventLogger.EventManager;

namespace PrintCostCalculator3d.ViewModels
{
    public partial class DashboardHostViewModel
    {
        #region Expander

        #region Stl
        //public ICommand SliceSelectedStlFilesCommand => new RelayCommand(async (p) => await SliceSelectedStlFiles());
        [RelayCommand]
        async Task SliceSelectedStlFiles()
        {
            try
            {
                ObservableCollection<Stl> _files = new([.. SelectedStlFiles.Cast<Stl>()]);
                CustomDialog _dialog = new()
                {
                    Title = Strings.PrepareSlicing,
                    Style = Application.Current.FindResource("FullWidthDialogStyle") as Style
                };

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

                                    bool result = await ReadFileInformation(file);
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
                    _ = DialogCoordinator.HideMetroDialogAsync(this, _dialog);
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
            }
        }

        //public ICommand SliceSelectedStlFilesChildWindowCommand => new RelayCommand(async (p) => await SliceSelectedStlFilesChildWindow());
        [RelayCommand]
        async Task SliceSelectedStlFilesChildWindow()
        {
            try
            {
                ObservableCollection<Stl> _files = new([.. SelectedStlFiles.Cast<Stl>()]);

                ChildWindow _childWindow = new()
                {
                    Title = Strings.PrepareSlicing,
                    AllowMove = true,
                    ShowTitleBarCloseButton = false,
                    CloseByEscape = false,
                    IsModal = true,
                    OverlayBrush = new SolidColorBrush() { Opacity = 0.7, Color = (System.Windows.Media.Color)Application.Current.Resources["MahApps.Colors.Gray2"] },
                    Padding = new Thickness(50),
                };
                SliceStlDialogViewModel newSlicerDialogViewModel = new(async instance =>
                {
                    _childWindow.Close();
                    if (instance.SlicerName.ExecutionType == SlicerExecutionType.CLI)
                    {
                        ObservableCollection<string> files = instance.FilesForImport;
                        if (files.Count > 0)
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
                _ = await DialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogExceptionHeadline,
                        string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                        );
            }
        }

        //public ICommand OpenStlFileLocationCommand => new RelayCommand(async (p) => await OpenStlFileLocation());
        [RelayCommand]
        async Task OpenStlFileLocation()
        {
            try
            {
                if (SelectedStlFiles?.Count == 0)
                    return;

                else if (SelectedStlFiles?.Count == 1)
                {
                    string? path = Path.GetDirectoryName(StlFile.StlFilePath);
                    FileManager.OpenFileOrParentFolder(path);
                    LogHelper.LogInfoFormatThreadSave(logger, Strings.EventOpenFolderFormated, path);
                }
                else
                {
                    MessageDialogResult res = await DialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogOpenMultipleFileLocationsHeadline,
                        Strings.DialogOpenMultipleFileLocationsContent
                        );
                    if (res == MessageDialogResult.Affirmative)
                    {
                        foreach (Stl file in SelectedStlFiles)
                        {
                            string path = Path.GetDirectoryName(file.StlFilePath);
                            FileManager.OpenFileOrParentFolder(path);
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventOpenFolderFormated, path);
                        }
                        OnPropertyChanged(nameof(StlFiles));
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

        //public ICommand DeleteSelectedStlFilesCommand => new RelayCommand(async (p) => await DeleteSelectedStlFiles());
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
        #endregion

        #region Gcode
        //public ICommand OpenGCodeFileLocationCommand => new RelayCommand(async (p) => await OpenGCodeFileLocation());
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
                    string path = Path.GetDirectoryName(Gcode.FilePath);
                    FileManager.OpenFileOrParentFolder(path);
                    LogHelper.LogInfoFormatThreadSave(logger, Strings.EventOpenFolderFormated, path);
                }
                else
                {
                    MessageDialogResult res = await DialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogOpenMultipleFileLocationsHeadline,
                        Strings.DialogOpenMultipleFileLocationsContent
                        );
                    if (res == MessageDialogResult.Affirmative)
                    {
                        foreach (Gcode file in SelectedGcodeFiles)
                        {
                            string path = Path.GetDirectoryName(file.FilePath);
                            FileManager.OpenFileOrParentFolder(path);
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventOpenFolderFormated, path);
                        }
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

        //public ICommand OpenGCodeViewerCommand => new RelayCommand(async (p) => await OpenGCodeViewer());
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
                    OverlayBrush = new SolidColorBrush() { Opacity = 0.7, Color = (Color)Application.Current.Resources["MahApps.Colors.Gray2"] },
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
                _ = await DialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogExceptionHeadline,
                        string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                        );
            }
        }

        //public ICommand OpenGCodeViewerNewWindowCommand => new RelayCommand(async (p) => await OpenGCodeViewerNewWindow());
        [RelayCommand]
        async Task OpenGCodeViewerNewWindow()
        {
            try
            {
                // If the editor is not open as tab, add it first
                if (!IsTabAvailable(DashboardTabContentType.GcodeEditor))
                {
                    UserControl view = new DashboardGcodeEditorView(DashboardTabContentType.GcodeEditor);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        if (view is not null)
                        {
                            TabItems.Add(new DragablzTabItem(GetLocalizedTabName(DashboardTabContentType.GcodeEditor), view, _tabId));
                        }
                        SelectedTabIndex = TabItems.Count - 1;
                    });
                }
                if (SelectedGcodeFiles is not null && SelectedGcodeFiles?.Count > 0)
                {
                    WeakReferenceMessenger.Default.Send(new GcodesEditActionMessage()
                    {
                        GcodeFiles = [.. SelectedGcodeFiles.Cast<Gcode>()],
                    });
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

        //public ICommand DeleteSelectedGCodeFilesCommand => new RelayCommand(async (p) => await DeleteSelectedGCodeFilesAction());
        [RelayCommand]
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
                        for (int i = 0; i < collection.Count; i++)
                        {
                            if (collection[i] is not Gcode file)
                            {
                                continue;
                            }

                            LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, file.FileName));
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

        //public ICommand AddSelectedGcodesToCalculationCommand => new RelayCommand(async (p) => await AddSelectedGcodesToCalculation());
        [RelayCommand]
        async Task AddSelectedGcodesToCalculation()
        {
            try
            {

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

        #endregion
    }
}
