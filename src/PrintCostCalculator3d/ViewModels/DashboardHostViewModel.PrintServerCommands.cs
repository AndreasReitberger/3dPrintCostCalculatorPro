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
        #region PrintServer
        //public ICommand SendGCodeFilesCommand => new RelayCommand(async (p) => await SendGCodeFilesAction(p));
        [RelayCommand]
        async Task SendGCodeFiles(object parameter)
        {
            try
            {
#if PERFORMANCECHECK
                string name = nameof(SendGCodeFilesAction);
                Stopwatch watch = new();
                StopWatchHelper.Start(ref watch, name, logger);
#endif
                List<Gcode> failedGcodes = [];
                ObservableCollection<_File> gcodes = new(
                    SelectedGcodeFiles
                    .Cast<Gcode>()
                    .Select(file => new _File()
                    {
                        FileName = file.FileName,
                        FilePath = file.FilePath,
                    })
                    );
                string printServer = parameter as string;
                if (string.IsNullOrEmpty(printServer))
                {
                    return;
                }
                switch (printServer)
                {
                    case "OctoPrint":
                        await OctoPrint.CheckOnlineAsync();
                        if (OctoPrint.IsOnline)
                        {
                            CustomDialog _dialog = new() { Title = Strings.UploadFiles };
                            OctoPrintUploadModelDialogViewModel newDialogViewModel = new(async instance =>
                            {
                                await DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                            }, instance =>
                            {
                                _ = DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                            },
                            DialogCoordinator,
                            null,
                            "",
                            gcodes.Count > 0 ? gcodes : null
                            );

                            _dialog.Content = new OctoPrintUploadModelDialogView()
                            {
                                DataContext = newDialogViewModel
                            };
                            await DialogCoordinator.ShowMetroDialogAsync(this, _dialog);
                        }
                        break;
                    case "RepetierServerPro":
                        //RepetierServerPro.IsOnline = await RepetierServerPro.CheckOnlineAsync();
                        await RepetierServerPro.CheckOnlineAsync();
                        if (RepetierServerPro.IsOnline)
                        {

                            CustomDialog _dialog = new() { Title = Strings.UploadFiles };
                            RepetierUploadModelDialogViewModel newViewModel = new(async instance =>
                            {
                                await DialogCoordinator.HideMetroDialogAsync(this, _dialog);

                            }, instance =>
                            {
                                DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                            },
                            DialogCoordinator,
                            "",
                            gcodes.Count > 0 ? gcodes : null
                            );

                            _dialog.Content = new RepetierServerUploadModelDialogView()
                            {
                                DataContext = newViewModel
                            };
                            await DialogCoordinator.ShowMetroDialogAsync(this, _dialog);
                        }
                        break;
                    default:
                        LogHelper.LogErrorFormatThreadSave(logger, Strings.EventUnknownPrintServerFormated, printServer);
                        break;
                }
                if (failedGcodes.Count == 0)
                {
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventGcodeSentToRepetierServerPro, Gcode.FilePath, RepetierServerPro.ToString()));
                }
                else
                {
                    StringBuilder sb = new();
                    for (int i = 0; i < failedGcodes.Count; i++)
                    {
                        _ = sb.Append(failedGcodes[i].FileName);
                        if (i < failedGcodes.Count - 1)
                        {
                            _ = sb.Append("; ");
                        }
                    }
                    _ = await DialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogGcodeFileSentFailedHeadline,
                        string.Format(Strings.DialogGcodeFileSentFailedFormatedContent, sb.ToString())
                        , MessageDialogStyle.Affirmative);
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

        #region OctoPrint
        //public ICommand LoadGcodeAnalysisFromOctoPrintCommand => new RelayCommand(async (p) => await LoadGcodeAnalysisFromOctoPrint());
        [RelayCommand]
        async Task LoadGcodeAnalysisFromOctoPrint()
        {
            try
            {
#if PERFORMANCECHECK
                string name = nameof(LoadGcodeAnalysisFromOctoPrintAction);
                Stopwatch watch = new();
                StopWatchHelper.Start(ref watch, name, logger);
#endif
                CustomDialog _dialog = new() { Title = Strings.SelectGcodeFiles };
                OctoPrintSelectGcodeFromServerDialogViewModel newViewModel = new(async instance =>
                {
                    await DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    Stack<OctoPrintFile> files = new(instance.SelectedModelsView.OfType<Models.Applications.OctoPrintModelViewInfo>().Select(info => info.Model.File).ToList());
                    while (files.Count > 0)
                    {
                        OctoPrintFile octoFile = files.Pop();
                        if (octoFile.Children is not null && octoFile.Children.Count > 0)
                        {
                            foreach (OctoPrintFile file in octoFile.Children)
                            {
                                files.Push(file);
                            }
                        }
                        else
                        {
                            await DispatchManager.UpdateUIThreadSaveAsync(() =>
                             {
                                 Gcode = GcodeParser.Instance.FromOctoPrintFile(octoFile);
                                 Gcodes.Add(Gcode);
                                 Files.Add(new File3d()
                                 {
                                     Name = Gcode.FileName,
                                     FileName = Gcode.FileName,
                                     FilePath = Gcode.FilePath,
                                     PrintTime = Gcode.PrintTime,
                                     Volume = Gcode.ExtrudedFilamentVolume,
                                     Weight = new File3dWeight(-1, Unit.Gram),
                                 });
                             });
                            LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, Gcode.FileName));
                        }
                    }
                }, instance =>
                {
                    _ = DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                }
                , DialogCoordinator
                );
                _dialog.Content = new OctoPrintSelectGcodeFromServerDialogView()
                {
                    DataContext = newViewModel
                };
                await DialogCoordinator.ShowMetroDialogAsync(this, _dialog);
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
        #endregion

        #endregion
    }
}
