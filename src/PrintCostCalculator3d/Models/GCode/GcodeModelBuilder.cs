using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Media3D;
using HelixToolkit.SharpDX;
using PrintCostCalculator3d.Resources.Localization;
using log4net;
using AndreasReitberger.Parser.Gcode.Interfaces;
using AndreasReitberger.Parser.Gcode;
using EventManager = PrintCostCalculator3d.Models.EventLogger.EventManager;

namespace PrintCostCalculator3d.Models.GCode
{
    public class GcodeModelBuilder : IGcodeModelBuilder
    {
        #region Logger
        static readonly ILog logger = LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);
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
            gcode.IsWorking = true;
            List<LineBuilder> lineBuilders = [];
            SortedDictionary<double, LineBuilder> gcodeLayers = [];

            try
            {
                List<List<GcodeCommandLine>> Commands = gcode.Commands;
                await Task.Run(() =>
                {
                    try
                    {
                        int i = 0;
                        foreach (List<GcodeCommandLine> commands in Commands)
                        {
                            double z = gcode.ZHeights.Keys.ElementAt(i);

                            Application.Current.Dispatcher.Invoke((() =>
                            {
                                LineBuilder builder = BuildLineFromCommands(commands, z);
                                gcodeLayers.Add(z, builder);
                            }));

                            if (prog is not null)
                            {
                                double test = (((double)i / Commands.Count) * 100f);
                                if (i < Commands.Count - 1)
                                    prog.Report(Convert.ToInt32(test));
                                else
                                    prog.Report(100);
                            }
                            i++;
                        }
                    }
                    catch (Exception exc)
                    {
                        LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                        EventManager.Instance.LogError(exc);
                    }
                });
                Application.Current.Dispatcher.Invoke(() =>
                {
                    gcode.LayerModelGenerated = true;
                    lineBuilders = [.. gcodeLayers.Select(pair => pair.Value)];
                });
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            gcode.IsWorking = false;
            return lineBuilders;
        }
        /*
        public async Task<List<LinesVisual3D>> Create2dGcodeLayerModelListAsync(Gcode gcode, IProgress<int> prog)
        {
            gcode.IsWorking = true;
            List<LinesVisual3D> list = [];
            //var line = new LinesVisual3D();
            SortedDictionary<double, LinesVisual3D> gcodeLayers = [];
            //ConcurrentBag<LinesVisual3D> layers = new ConcurrentBag<LinesVisual3D>();
            try
            {
                List<List<GcodeCommandLine>> Commands = gcode.Commands;
                await Task.Run(() =>
                {
                    try
                    {
                        List<LinesVisual3D> temp = new();
                        int i = 0;
                        //foreach (List<GCodeCommand> commands in Commands)
                        foreach (List<GcodeCommandLine> commands in Commands)
                        {
                            double z = gcode.ZHeights.Keys.ElementAt(i);
                            List<Point3D> pointsPerLayer = GetLayerPointsCollection(commands, z);
                            if (pointsPerLayer.Count > 0)
                            {
                                Application.Current.Dispatcher.Invoke((() =>
                                {
                                    gcodeLayers.Add(z, new LinesVisual3D() {  Points = new Point3DCollection(pointsPerLayer) });
                                    //layers.Add(new LinesVisual3D() { Points = new Point3DCollection(pointsPerLayer) });
                                }));
                            }
                            if (prog is not null)
                            {
                                float test = (((float)i / Commands.Count) * 100f);
                                if (i < Commands.Count - 1)
                                    prog.Report(Convert.ToInt32(test));
                                else
                                    prog.Report(100);
                            }
                            i++;
                        }
                    }
                    catch (Exception exc)
                    {
                        LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                        EventManager.Instance.LogError(exc);
                    }
                });
                Application.Current.Dispatcher.Invoke(() =>
                {
                    gcode.LayerModelGenerated = true;
                    list = [.. gcodeLayers.Select(pair => pair.Value)];
                });
                //list = layers.ToList();
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            gcode.IsWorking = false;
            return list;
        }
        */

        public async Task<LineBuilder> Create2dGcodeLayerModelAsync(Gcode gcode, IProgress<int> prog)
        {
            gcode.IsWorking = true;
            LineBuilder lineBuilder = await Create3dGcodeLayerModelAsync(gcode, prog);
            /*
            try
            {
                List<List<GcodeCommandLine>> Commands = gcode.Commands;
                await Task.Run(() =>
                {
                    try
                    {
                        int i = 0;
                        foreach (List<GcodeCommandLine> commands in Commands)
                        {
                            double z = gcode.ZHeights.Keys.ElementAt(i);
                            List<Point3D> pointsPerLayer = GetLayerPointsCollection(commands, z);
                            if (pointsPerLayer.Count > 0)
                            {
                                Application.Current.Dispatcher.Invoke((() =>
                                {
                                    gcodeLayers.Add(z, new PointGeometry3D() {  Positions = new (pointsPerLayer) });
                                    //layers.Add(new LinesVisual3D() { Points = new Point3DCollection(pointsPerLayer) });
                                }));
                            }
                            if (prog is not null)
                            {
                                float test = (((float)i / Commands.Count) * 100f);
                                if (i < Commands.Count - 1)
                                    prog.Report(Convert.ToInt32(test));
                                else
                                    prog.Report(100);
                            }
                            i++;
                        }
                    }
                    catch (Exception exc)
                    {
                        LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                        EventManager.Instance.LogError(exc);
                    }
                });
                Application.Current.Dispatcher.Invoke(() =>
                {
                    gcode.LayerModelGenerated = true;
                    list = [.. gcodeLayers.Select(pair => pair.Value)];
                });
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            */
            gcode.IsWorking = false;
            return lineBuilder;
        }

        /*
        public async Task<List<LinesVisual3D>> Create3dGcodeLayerModelListAsync(Gcode gcode, IProgress<int> prog)
        {
            gcode.IsWorking = true;
            List<LinesVisual3D> list = [];

            SortedDictionary<double, LinesVisual3D> gcodeLayers = [];

            try
            {
                List<List<GcodeCommandLine>> Commands = gcode.Commands;
                LinesVisual3D normalmoves = new();
                LinesVisual3D rapidmoves = new();
                LinesVisual3D wirebox = new();

                await Task.Run(() =>
                {
                    List<LinesVisual3D> temp = new();
                    int i = 0;

                    foreach (List<GcodeCommandLine> commands in Commands)
                    {
                        double z = gcode.ZHeights.Keys.ElementAt(i);
                        for (int j = 0; j < commands.Count; j++)
                        {
                            GcodeCommandLine cmd = commands[j];
                            if (cmd.Command != "g0" && cmd.Command != "g1" && cmd.Command != "g2" && cmd.Command != "g3")
                                continue;

                            double x_prev = !double.IsInfinity(cmd.PrevX) ? cmd.PrevX : 0;
                            double y_prev = !double.IsInfinity(cmd.PrevY) ? cmd.PrevY : 0;
                            double z_prev = !double.IsInfinity(cmd.PrevZ) ? cmd.PrevZ : 0;
                            double x = !double.IsInfinity(cmd.X) ? cmd.X : x_prev;
                            double y = !double.IsInfinity(cmd.Y) ? cmd.Y : y_prev;
                            //z = cmd.Z;

                            switch (cmd.Command)
                            {
                                case "g0":
                                    Application.Current.Dispatcher.Invoke((() =>
                                    {
                                        DrawLine(rapidmoves, x_prev, y_prev, z_prev, x, y, z);
                                    }));
                                    break;
                                case "g1":
                                    Application.Current.Dispatcher.Invoke((() =>
                                    {
                                        DrawLine(normalmoves, x_prev, y_prev, z_prev, x, y, z);
                                    }));
                                    break;
                                case "g2":
                                case "g3":
                                    throw new Exception("Not supported!");
                            }

                            x_prev = x;
                            y_prev = y;
                            z_prev = z;
                        }
                        Application.Current.Dispatcher.Invoke((() =>
                        {
                            //gcodeLayers.Add(z, new LinesVisual3D() { Points = new Point3DCollection(boundingBox) });
                            gcodeLayers.Add(z, normalmoves);
                            //layers.Add(new LinesVisual3D() { Points = new Point3DCollection(pointsCollection.Sel) });
                        }));
                        
                        if (prog is not null)
                        {
                            double test = (((double)i / Commands.Count) * 100f);
                            if (i < Commands.Count - 1)
                                prog.Report(Convert.ToInt32(test));
                            else
                                prog.Report(100);
                        }
                        i++;
                    }
                });

                Application.Current.Dispatcher.Invoke(() =>
                {
                    list = [normalmoves];
                });
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            gcode.IsWorking = false;
            return list;
        }
        */

        public async Task<LineBuilder> Create3dGcodeLayerModelAsync(Gcode gcode, IProgress<int> prog)
        {
            gcode.IsWorking = true;
            LineBuilder lineBuilder = new();
            try
            {
                List<List<GcodeCommandLine>> Commands = gcode.Commands;
                await Task.Run(() =>
                {
                    int i = 0;
                    foreach (List<GcodeCommandLine> commands in Commands)
                    {
                        double z = gcode.ZHeights.Keys.ElementAt(i);
                        for (int j = 0; j < commands.Count; j++)
                        {
                            GcodeCommandLine cmd = commands[j];
                            if (cmd.Command != "g0" && cmd.Command != "g1" && cmd.Command != "g2" && cmd.Command != "g3")
                                continue;

                            double x_prev = !double.IsInfinity(cmd.PrevX) ? cmd.PrevX : 0;
                            double y_prev = !double.IsInfinity(cmd.PrevY) ? cmd.PrevY : 0;
                            double z_prev = !double.IsInfinity(cmd.PrevZ) ? cmd.PrevZ : 0;
                            double x = !double.IsInfinity(cmd.X) ? cmd.X : x_prev;
                            double y = !double.IsInfinity(cmd.Y) ? cmd.Y : y_prev;
                            //z = cmd.Z;

                            switch (cmd.Command)
                            {
                                case "g0":
                                    // rapidmoves
                                    Application.Current.Dispatcher.Invoke(() =>
                                    {
                                        DrawLine(lineBuilder, x_prev, y_prev, z_prev, x, y, z);
                                    });
                                    break;
                                case "g1":
                                    // normalmoves
                                    Application.Current.Dispatcher.Invoke(() =>
                                    {
                                        DrawLine(lineBuilder, x_prev, y_prev, z_prev, x, y, z);
                                    });
                                    break;
                                case "g2":
                                case "g3":
                                    /*
                                    bool clockwise = false;
                                    if (cmd.Command == "g2")
                                        clockwise = true;
                                    */
                                    throw new Exception("Not supported!");
                            }
                            x_prev = x;
                            y_prev = y;
                            z_prev = z;
                        }

                        if (prog is not null)
                        {
                            double test = (((double)i / Commands.Count) * 100f);
                            if (i < Commands.Count - 1)
                                prog.Report(Convert.ToInt32(test));
                            else
                                prog.Report(100);
                        }
                        i++;
                    }
                });
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            gcode.IsWorking = false;
            return lineBuilder;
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
        /*
        void DrawLine(LinesVisual3D lines, double x_start, double y_start, double z_start, double x_stop, double y_stop, double z_stop)
        {
            lines.Points.Add(new Point3D(x_start, y_start, z_start));
            lines.Points.Add(new Point3D(x_stop, y_stop, z_stop));
        }
        */
        void DrawLine(LineBuilder lineBuilder, double x_start, double y_start, double z_start, double x_stop, double y_stop, double z_stop)
        {
            lineBuilder.AddLine(
                new System.Numerics.Vector3((float)x_start, (float)y_start, (float)z_start),
                new System.Numerics.Vector3((float)x_stop, (float)y_stop, (float)z_stop));
            //return lineBuilder;
        }
        #endregion
    }
}
