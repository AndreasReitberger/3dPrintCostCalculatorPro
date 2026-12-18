using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf;
using HelixToolkit.SharpDX.Core;
using PrintCostCalculator3d.Resources.Localization;
using log4net;
using AndreasReitberger.Parser.Gcode.Interfaces;
using AndreasReitberger.Parser.Gcode;
using EventManager = PrintCostCalculator3d.Models.EventLogger.EventManager;
using PrintCostCalculator3d.Models.Dispatch;

namespace PrintCostCalculator3d.Models.GCode
{
    public class GcodeModelBuilder : IGcodeModelBuilder
    {
        #region Logger
        static readonly ILog logger = LogManager.GetLogger(typeof(GcodeModelBuilder));
        #endregion

        #region Instance
        static GcodeModelBuilder _instance = null;
        static readonly object Lock = new();
        public static GcodeModelBuilder Instance
        {
            get
            {
                lock (Lock)
                {
                    if (_instance == null)
                        _instance = new GcodeModelBuilder();
                }
                return _instance;
            }

            set
            {
                if (_instance == value) return;
                lock (Lock)
                {
                    _instance = value;
                }
            }

        }
        #endregion

        #region Public
        public async Task<List<LineBuilder>> BuildGcodeLayerModelListAsync(Gcode gcode, IProgress<int> prog)
        {
            List<LineBuilder> lineBuilders = [];
            await DispatchManager.UpdateUIThreadSaveAsync(() => gcode.IsWorking = true);
            try
            {
                List<List<GcodeCommandLine>> Commands = gcode.Commands;
                double[] layerHeights = [.. gcode.ZHeights.Keys];
                lineBuilders = await Task.Run(() =>
                {
                    SortedDictionary<double, LineBuilder> gcodeLayers = [];
                    try
                    {
                        for (int i = 0; i < Commands.Count; i++)
                        {
                            double z = layerHeights[i];
                            gcodeLayers.Add(z, BuildLineFromCommands(Commands[i], z));
                            prog?.Report(i < Commands.Count - 1
                                ? Convert.ToInt32((double)i / Commands.Count * 100)
                                : 100);
                        }
                    }
                    catch (Exception exc)
                    {
                        LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                        EventManager.Instance.LogError(exc);
                    }

                    return gcodeLayers.Values.ToList();
                });
                await DispatchManager.UpdateUIThreadSaveAsync(() => gcode.LayerModelGenerated = true);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            finally
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => gcode.IsWorking = false);
            }
            return lineBuilders;
        }

        public async Task<List<LinesVisual3D>> Create2dGcodeLayerModelListAsync(Gcode gcode, IProgress<int> prog)
        {
            List<LinesVisual3D> list = [];
            await DispatchManager.UpdateUIThreadSaveAsync(() => gcode.IsWorking = true);
            try
            {
                List<List<GcodeCommandLine>> Commands = gcode.Commands;
                double[] layerHeights = [.. gcode.ZHeights.Keys];
                SortedDictionary<double, Point3DCollection> gcodeLayers = await Task.Run(() =>
                {
                    SortedDictionary<double, Point3DCollection> result = [];
                    try
                    {
                        for (int i = 0; i < Commands.Count; i++)
                        {
                            double z = layerHeights[i];
                            List<Point3D> pointsPerLayer = GetLayerPointsCollection(Commands[i], z);
                            if (pointsPerLayer.Count > 0)
                            {
                                Point3DCollection points = new(pointsPerLayer);
                                points.Freeze();
                                result.Add(z, points);
                            }

                            prog?.Report(i < Commands.Count - 1
                                ? Convert.ToInt32((double)i / Commands.Count * 100)
                                : 100);
                        }
                    }
                    catch (Exception exc)
                    {
                        LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                        EventManager.Instance.LogError(exc);
                    }

                    return result;
                });
                await DispatchManager.UpdateUIThreadSaveAsync(() =>
                {
                    list = [.. gcodeLayers.Values.Select(points => new LinesVisual3D { Points = points })];
                    gcode.LayerModelGenerated = true;
                });
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            finally
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => gcode.IsWorking = false);
            }
            return list;
        }

        public async Task<List<LinesVisual3D>> Create3dGcodeLayerModelListAsync(Gcode gcode, IProgress<int> prog)
        {
            List<LinesVisual3D> list = [];
            await DispatchManager.UpdateUIThreadSaveAsync(() => gcode.IsWorking = true);
            try
            {
                List<List<GcodeCommandLine>> Commands = gcode.Commands;
                double[] layerHeights = [.. gcode.ZHeights.Keys];
                Point3DCollection normalMoves = await Task.Run(() =>
                {
                    Point3DCollection points = [];
                    try
                    {
                        for (int i = 0; i < Commands.Count; i++)
                        {
                            double z = layerHeights[i];
                            foreach (GcodeCommandLine cmd in Commands[i])
                            {
                                if (cmd.Command != "g0" && cmd.Command != "g1" && cmd.Command != "g2" && cmd.Command != "g3")
                                    continue;

                                double x_prev = !double.IsInfinity(cmd.PrevX) ? cmd.PrevX : 0;
                                double y_prev = !double.IsInfinity(cmd.PrevY) ? cmd.PrevY : 0;
                                double z_prev = !double.IsInfinity(cmd.PrevZ) ? cmd.PrevZ : 0;
                                double x = !double.IsInfinity(cmd.X) ? cmd.X : x_prev;
                                double y = !double.IsInfinity(cmd.Y) ? cmd.Y : y_prev;

                                switch (cmd.Command)
                                {
                                    case "g1":
                                        points.Add(new Point3D(x_prev, y_prev, z_prev));
                                        points.Add(new Point3D(x, y, z));
                                        break;
                                    case "g2":
                                    case "g3":
                                        throw new Exception("Not supported!");
                                }
                            }

                            prog?.Report(i < Commands.Count - 1
                                ? Convert.ToInt32((double)i / Commands.Count * 100)
                                : 100);
                        }
                    }
                    catch (Exception exc)
                    {
                        LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                        EventManager.Instance.LogError(exc);
                    }

                    points.Freeze();
                    return points;
                });

                await DispatchManager.UpdateUIThreadSaveAsync(() =>
                {
                    list = [new LinesVisual3D { Points = normalMoves }];
                });
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            finally
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => gcode.IsWorking = false);
            }
            return list;
        }
        #endregion

        #region Private
        List<Point3D> GetLayerPointsCollection(List<GcodeCommandLine> Commands, double z)
        {
            // https://github.com/hudbrog/gCodeViewer/blob/master/js/renderer.js
            List<Point3D> Points = [];
            try
            {
                int i = 0;
                double prevX = 0;
                double prevY = 0;
                double prevZ = z;

                List<GcodeCommandLine> cmd = Commands;
                double x = double.NegativeInfinity;
                double y = double.NegativeInfinity;


                for (i = 0; i < Commands.Count; i++)
                {
                    // ctx.lineWidth = 1;
                    try
                    {
                        GcodeCommandLine test = cmd[i];
                    }
                    catch (Exception)
                    {
                        continue;
                    }

                    if (!double.IsInfinity(cmd[i].PrevX) && !double.IsInfinity(cmd[i].PrevY))
                    {
                        prevX = cmd[i].PrevX;
                        prevY = cmd[i].PrevY;
                    }

                    if (double.IsInfinity(cmd[i].X) || double.IsNaN(cmd[i].X))
                        x = prevX;
                    else
                        x = cmd[i].X;

                    if (double.IsInfinity(cmd[i].Y) || double.IsNaN(cmd[i].Y))
                        y = prevY;
                    else
                        y = cmd[i].Y;



                    if (!cmd[i].IsExtruding && !cmd[i].NoMove)
                    {
                        if (cmd[i].Retract == -1)
                        {
                            // show retracts
                            if (true)
                            {
                                // void ctx.arc(x, y, radius, startAngle, endAngle [, anticlockwise]);
                                // (prevX, prevY, renderOptions["sizeRetractSpot"], 0, Math.PI*2, true);
                                //var m = GetCircleModel(2, new Vector3D(0, 0, 0), new Point3D(x, y, prevZ), 20);
                                //lines.Add(m);
                                //ctx.strokeStyle = renderOptions["colorRetract"];
                                //ctx.fillStyle = renderOptions["colorRetract"];
                                //ctx.beginPath();
                                //ctx.arc(prevX, prevY, renderOptions["sizeRetractSpot"], 0, Math.PI * 2, true);
                                //ctx.stroke();
                                //ctx.fill()
                            }
                            // show moves
                            if (false)
                            {
                                //Points.Add(new Point3D(prevX, prevY, prevZ));
                                //Points.Add(new Point3D(x, y, prevZ));

                                //ctx.strokeStyle = renderOptions["colorMove"];
                                //ctx.beginPath();
                                //ctx.moveTo(prevX, prevY);
                                //ctx.lineTo(x * zoomFactor, y * zoomFactor);
                                //ctx.stroke();
                            }
                        }
                    }
                    else if (cmd[i].IsExtruding)
                    {

                        Points.Add(new Point3D(prevX, prevY, prevZ));
                        Points.Add(new Point3D(x, y, prevZ));

                    }
                    else
                    {
                        // show retracts
                        if (true)
                        {
                            //ctx.strokeStyle = renderOptions["colorRestart"];
                            //ctx.fillStyle = renderOptions["colorRestart"];
                            //ctx.beginPath();
                            //ctx.arc(prevX, prevY, renderOptions["sizeRetractSpot"], 0, Math.PI * 2, true);
                            //ctx.stroke();
                            //ctx.fill();

                        }
                    }
                    prevX = x;
                    prevY = y;
                }
                return Points;
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
                return Points;
            }
        }
        LineBuilder BuildLineFromCommands(List<GcodeCommandLine> Commands, double z)
        {
            // https://github.com/hudbrog/gCodeViewer/blob/master/js/renderer.js
            LineBuilder lineBuilder = new();
            try
            {
                int i = 0;
                double prevX = 0;
                double prevY = 0;
                double prevZ = z;

                List<GcodeCommandLine> cmd = Commands;
                double x = double.NegativeInfinity;
                double y = double.NegativeInfinity;


                for (i = 0; i < Commands.Count; i++)
                {
                    // ctx.lineWidth = 1;
                    try
                    {
                        GcodeCommandLine test = cmd[i];
                    }
                    catch (Exception)
                    {
                        continue;
                    }

                    if (!double.IsInfinity(cmd[i].PrevX) && !double.IsInfinity(cmd[i].PrevY))
                    {
                        prevX = cmd[i].PrevX;
                        prevY = cmd[i].PrevY;
                    }

                    if (double.IsInfinity(cmd[i].X) || double.IsNaN(cmd[i].X))
                        x = prevX;
                    else
                        x = cmd[i].X;

                    if (double.IsInfinity(cmd[i].Y) || double.IsNaN(cmd[i].Y))
                        y = prevY;
                    else
                        y = cmd[i].Y;



                    if (!cmd[i].IsExtruding && !cmd[i].NoMove)
                    {
                        if (cmd[i].Retract == -1)
                        {
                            // show retracts
                            if (true)
                            {
                                // void ctx.arc(x, y, radius, startAngle, endAngle [, anticlockwise]);
                                // (prevX, prevY, renderOptions["sizeRetractSpot"], 0, Math.PI*2, true);
                                //var m = GetCircleModel(2, new Vector3D(0, 0, 0), new Point3D(x, y, prevZ), 20);
                                //lines.Add(m);
                                //ctx.strokeStyle = renderOptions["colorRetract"];
                                //ctx.fillStyle = renderOptions["colorRetract"];
                                //ctx.beginPath();
                                //ctx.arc(prevX, prevY, renderOptions["sizeRetractSpot"], 0, Math.PI * 2, true);
                                //ctx.stroke();
                                //ctx.fill()
                            }
                            // show moves
                            if (false)
                            {
                                //Points.Add(new Point3D(prevX, prevY, prevZ));
                                //Points.Add(new Point3D(x, y, prevZ));

                                //ctx.strokeStyle = renderOptions["colorMove"];
                                //ctx.beginPath();
                                //ctx.moveTo(prevX, prevY);
                                //ctx.lineTo(x * zoomFactor, y * zoomFactor);
                                //ctx.stroke();
                            }
                        }
                    }
                    else if (cmd[i].IsExtruding)
                    {
                        lineBuilder.Add(true, [new((float)prevX, (float)prevY, (float)prevZ), new((float)x, (float)y, (float)prevZ)]);
                        //Points.Add(new Point3D(prevX, prevY, prevZ));
                        //Points.Add(new Point3D(x, y, prevZ));

                    }
                    else
                    {
                        // show retracts
                        if (true)
                        {
                            //ctx.strokeStyle = renderOptions["colorRestart"];
                            //ctx.fillStyle = renderOptions["colorRestart"];
                            //ctx.beginPath();
                            //ctx.arc(prevX, prevY, renderOptions["sizeRetractSpot"], 0, Math.PI * 2, true);
                            //ctx.stroke();
                            //ctx.fill();

                        }
                    }
                    prevX = x;
                    prevY = y;
                }
                return lineBuilder;
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
                return lineBuilder;
            }
        }

        #endregion
    }
}
