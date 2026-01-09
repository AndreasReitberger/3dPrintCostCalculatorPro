using AndreasReitberger;
using AndreasReitberger.Models;
using AndreasReitberger.Parser.Gcode;
using log4net;
using PrintCostCalculator3d.Resources.Localization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;


namespace PrintCostCalculator3d.Models.GCode
{
    public static class GcodeChannelWorker
    {
        #region Logger
        static readonly ILog logger = LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);
        #endregion

        public static async Task ProcessGcodesAsync(List<List<string>> filesList, IProgress<int> overallProg)
        {
            List<Gcode> gcodes = [];

            int bufferSize = 100;
            Channel<Gcode> channel = Channel.CreateBounded<Gcode>(bufferSize);

            ChannelReader<Gcode> reader = channel.Reader;
            ChannelWriter<Gcode> writer = channel.Writer;

            Task listener = Task.Run(() => ListenToGcodeChannel(channel.Reader));

            CancellationTokenSource cts = new CancellationTokenSource();
            try
            {
                int filecCount = filesList.SelectMany(list => list).Distinct().Count();
                int filesDone = 0;

                foreach (List<string> files in filesList)
                {
                    List<Task> tasks = [];
                    foreach (string file in files)
                    {
                        Gcode gc = new(file);

                        tasks.Add(Task.Run(async () =>
                        {
                            try
                            {
                                Progress<int> prog = new Progress<int>(percent =>
                                {
                                    gc.Progress = percent;
                                });
                                gc = await GcodeParser.Instance.FromGcodeAsync(gc, prog, cts.Token, true, null);
                                if (cts.Token.IsCancellationRequested)
                                {
                                    return;
                                }
                                if (gc is not null)
                                {

                                    gcodes.Add(gc);
                                    filesDone++;
                                    if (overallProg is not null)
                                    {
                                        try
                                        {
                                            float test = (((float)filesDone / filecCount) * 100f);
                                            if (filesDone < filecCount)
                                                overallProg.Report(Convert.ToInt32(test));
                                            else
                                                overallProg.Report(100);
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
                        }));
                    }
                    await Task.WhenAll(tasks);

                }
                writer.Complete();

            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }

        }

        static async Task ListenToGcodeChannel(ChannelReader<Gcode> reader)
        {
            List<Gcode> gcodes = [];
            while (await reader.WaitToReadAsync())
            {
                while (reader.TryRead(out Gcode parsedGcoce))
                {
                    gcodes.Add(parsedGcoce);
                }
            }
        }
    }
}
