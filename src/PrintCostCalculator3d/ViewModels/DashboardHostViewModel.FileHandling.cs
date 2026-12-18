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
        #region FileHandling
        //public ICommand ReadStlGcodeFileCommand => new RelayCommand(async (p) => await ReadStlGcodeFile());
        [RelayCommand]
        async Task ReadStlGcodeFile()
        {
            try
            {
#if PERFORMANCECHECK
                string name = nameof(ReadStlGcodeFileAction);
                Stopwatch watch = new();
                StopWatchHelper.Start(ref watch, name, logger);
#endif
                System.Windows.Forms.OpenFileDialog openFileDialog = new()
                {
                    Filter = StaticStrings.FilterGCodeSTLCalculationFile,
                };
                if (openFileDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    string filename = openFileDialog.FileName;
                    bool res = await ReadFileInformation(filename);
                    if (res)
                    {
                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventFileLoadedForamated, filename));
                    }
                    else
                    {
                        LogHelper.LogWarningThreadSave(logger, string.Format(Strings.EventCouldNotReadFileInformation, filename));
                    }
                }

#if PERFORMANCECHECK
                StopWatchHelper.Stop(ref watch, name, logger);
                watch = null;
#endif
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand OnDropStlFileCommand => new RelayCommand(async (p) => await OnDropStlFileAction(p));
        [RelayCommand]
        async Task OnDropStlFile(object p)
        {
            try
            {
#if PERFORMANCECHECK
                string name = nameof(OnDropStlFileAction);
                Stopwatch watch = new();
                StopWatchHelper.Start(ref watch, name, logger);
#endif
                if (p is DragEventArgs args)
                {
                    await DispatchManager.UpdateUIThreadSaveAsync(() => IsDragging = false);
                    if (args.Data.GetDataPresent(DataFormats.FileDrop))
                    {
                        string[] files = (string[])args.Data.GetData(DataFormats.FileDrop);
                        if (files.Length > 0)
                        {
                            foreach (string file in files)
                            {
                                try
                                {
                                    _ = await ReadFileInformation(file);
                                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventFileLoadedForamated, file));
                                }
                                catch (Exception exc)
                                {
                                    LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                                    EventManager.Instance.LogError(exc);
                                }

                            }
                            _ = await DialogCoordinator.ShowMessageAsync(this,
                                Strings.DialogFileLoadedHeadline,
                                Strings.DialogFileLoadedContent
                                );
                        }
                    }
                    args.Handled = true;
                }
#if PERFORMANCECHECK
                StopWatchHelper.Stop(ref watch, name, logger);
                watch = null;
#endif
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand OnDragOverCommand => new RelayCommand((p) => OnDragOverAction(p));
        [RelayCommand]
        void OnDragOver(object p)
        {
            try
            {
                if (p is DragEventArgs args)
                {
                    if (mainDropGrid == null) return;
                    Point ptTargetClient = args.GetPosition(mainDropGrid);

                    if (ptTargetClient.X >= 0 && ptTargetClient.X <= mainDropGrid.ActualWidth
                        && ptTargetClient.Y >= 0 && ptTargetClient.Y <= mainDropGrid.ActualHeight)
                    {
                        args.Handled = true;
                        args.Effects = DragDropEffects.Move;
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand OnDragEnterCommand => new RelayCommand((p) => OnDragEnterAction(p));
        [RelayCommand]
        void OnDragEnter(object p)
        {
            try
            {
                if (p is DragEventArgs args)
                {
                    IsDragging = true;
                    args.Effects = DragDropEffects.Move;
                    args.Handled = true;
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand OnDragLeaveCommand => new RelayCommand((p) => OnDragLeaveAction(p));
        [RelayCommand]
        void OnDragLeave(object p)
        {
            try
            {
                if (p is DragEventArgs args)
                {
                    IsDragging = false;
                    args.Effects = DragDropEffects.None;
                    args.Handled = true;
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand ParseMultipleGcodesCommand => new RelayCommand(async (p) => await ParseMultipleGcodesAction());
        [RelayCommand]
        async Task ParseMultipleGcodes()
        {
            try
            {
#if PERFORMANCECHECK
                string name = nameof(ParseMultipleGcodesAction);
                Stopwatch watch = new();
                StopWatchHelper.Start(ref watch, name, logger);
#endif
                if (PrinterConfig == null)
                {
                    MessageDialogResult res = await DialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogSlicerPrinterConfigIsMissingHeadline,
                        Strings.DialogSlicerPrinterConfigIsMissingContent,
                        MessageDialogStyle.AffirmativeAndNegative,
                        new MetroDialogSettings()
                        {
                            AffirmativeButtonText = Strings.GoToSettings,
                            NegativeButtonText = Strings.Cancel,
                        });
                    if (res == MessageDialogResult.Affirmative)
                    {
                        EventSystem.RedirectToSettings(SettingsViewName.Gcode);
                    }
                    return;
                }
                else
                {
                    ObservableCollection<Gcode> _files = [];
                    System.Windows.Forms.OpenFileDialog openFileDialog = new()
                    {
                        Filter = StaticStrings.FilterGCodeFile,
                        Multiselect = true,
                    };
                    cts = new CancellationTokenSource();
                    if (openFileDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                    {
                        // Split lists in small sizes
                        Progress<int> overallProg = new(OnProgressUpdateAction);
                        List<List<string>> filesList = [.. CollectionHelper.Split(openFileDialog.FileNames.ToList(), 4)];
                        await ParseGcodeFiles(filesList, overallProg);
                    }
                }
#if PERFORMANCECHECK
                StopWatchHelper.Stop(ref watch, name, logger);
                watch = null;
#endif
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand CancelGcodeAnalyseCommand => new RelayCommand((p) => CancelGcodeAnalyse());
        [RelayCommand]
        void CancelGcodeAnalyse()
        {
            try
            {
                cts?.Cancel();
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        #endregion
    }
}
