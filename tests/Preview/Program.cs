global using Gcode = AndreasReitberger.Parser.Gcode.Gcode;
using HelixToolkit.Nex.Wpf;
using PrintCostCalculator3d.Controls;
using PrintCostCalculator3d.Models;
using System.IO;
using System.Numerics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

internal static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, "solid test\nfacet normal 0 0 1\nouter loop\nvertex 0 0 0\nvertex 10 0 0\nvertex 0 20 0\nendloop\nendfacet\nendsolid");
            var ascii = PreviewGeometry.Build(path, -1, default)!;
            using var asciiMesh = ascii.Mesh;
            using (var file = new BinaryWriter(File.Create(path)))
            {
                file.Write(new byte[80]);
                file.Write(1u);
                foreach (float component in new float[] { 0,0,1, 0,0,0, 10,0,0, 0,20,0 })
                    file.Write(component);
                file.Write((ushort)0);
            }
            var binary = PreviewGeometry.Build(path, -1, default)!;
            using var binaryMesh = binary.Mesh;
            if (binary.Center != new Vector3(5, 10, 0) || !binaryMesh.Vertices.SequenceEqual(asciiMesh.Vertices))
                throw new InvalidDataException("STL mismatch");

            Console.WriteLine("STL PASS");
            var code = new Gcode("test.gcode")
            {
                ZHeights = new() { [0.2] = 0, [0.4] = 1 },
                Commands = [
                    [new() { PrevX = 0, PrevY = 0, X = 10, Y = 5, IsExtruding = true }],
                    [new() { PrevX = 0, PrevY = 0, X = 4, Y = 3, IsExtruding = false },
                     new() { PrevX = 4, PrevY = 3, X = 10, Y = 1, IsExtruding = true }]
                ]
            };
            using var superseded = new CancellationTokenSource();
            superseded.Cancel();
            if (PreviewGeometry.Build(code, 1, superseded.Token) is not null)
                throw new InvalidOperationException("Superseded layer returned geometry");
            var lines = PreviewGeometry.Build(code, -1, default)!;
            using var toolpath = lines.Mesh;
            using var layer = PreviewGeometry.Build(code, 1, default)!.Mesh;
            if (lines.Segments != 2 || toolpath.Vertices.Count != 32 || toolpath.IndexCount != 72 ||
                layer.Vertices.Count != 2 ||
                layer.Vertices[0] != new Vector4(4, 3, .4f, 1))
                throw new InvalidDataException("G-code mismatch");
            if (PreviewGeometry.FirstVisibleLayer(code) != 0)
                throw new InvalidDataException("Visible layer zero skipped");
            code.Commands[0].Clear();
            code.Commands[0].Add(new() { PrevX = 0, PrevY = 0, X = 5, Y = 5, IsExtruding = false });
            code.Commands[0].Add(new() { PrevX = 5, PrevY = 5, X = 5, Y = 5, IsExtruding = true });
            if (PreviewGeometry.FirstVisibleLayer(code) != 1)
                throw new InvalidDataException("Travel-only layer selected");
            code.Commands[1].Clear();
            if (PreviewGeometry.FirstVisibleLayer(code) != 0)
                throw new InvalidDataException("Invalid fallback for empty job");
            Console.WriteLine("G-CODE PASS");
            var index = Array.IndexOf(args, "--gcode");
            if (index >= 0)
            {
                var parser = new AndreasReitberger.Parser.Gcode.GcodeParser();
                var parsed = parser.FromFileAsync(args[index + 1], new Progress<int>(), default, true)
                    .GetAwaiter().GetResult();
                if (parsed is null || parsed.PrintTime <= 0 || parsed.ExtrudedFilamentVolume <= 0)
                    throw new InvalidDataException("Missing slicer data");
                lines = PreviewGeometry.Build(parsed, -1, default)
                    ?? throw new InvalidDataException("No extrusion paths");
                Console.WriteLine($"{parsed.SlicerName}: {lines.Segments} segments");
            }
            using var importedMesh = index >= 0 ? lines.Mesh : null;
            if (!args.Contains("--render")) return;
            using var scene = new PrintScene();
            using var view = new HelixViewport();
            int frames = 0;
            view.BeforeRender += (_, _) => frames++;
            Task.Run(scene.Initialize).GetAwaiter().GetResult();
            view.ViewportClient = scene;
            view.Loaded += (_, _) => view.Engine = scene.Engine;
            scene.Show(binary);
            scene.Fit(Vector3.UnitZ, 1);
            var app = new Application();
            var window = new Window { Width = 320, Height = 320, Content = view,
                ShowInTaskbar = false, ShowActivated = false, Left = -5000, Top = -5000 };
            async Task CheckImage(string name)
            {
                await Task.Delay(1000);
                var image = new RenderTargetBitmap((int)view.ActualWidth, (int)view.ActualHeight, 96, 96, PixelFormats.Pbgra32);
                image.Render(view);
                var pixels = new int[image.PixelWidth * image.PixelHeight];
                image.CopyPixels(pixels, image.PixelWidth * 4, 0);
                int count = pixels.Count(p => p != pixels[0]);
                Console.WriteLine($"{name}: {frames} frames, {count} non-background pixels, background {pixels[0]:X}");
                frames = 0;
                if (count < 20) Environment.ExitCode = 1;
            }
            Exception? failure = null;
            window.ContentRendered += async (_, _) =>
            {
                try
                {
                    await CheckImage("STL");
                    scene.Show(lines);
                    scene.Fit(new Vector3(.75f, -1, .78f), (float)(view.ActualWidth / view.ActualHeight), focusModel: true);
                    await CheckImage("G-code");
                }
                catch (Exception ex) { failure = ex; }
                finally { window.Close(); }
            };
            app.Run(window);
            if (failure != null) throw failure;
            if (Environment.ExitCode == 0) Console.WriteLine("RENDER PASS");
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); Environment.ExitCode = 1; }
        finally { File.Delete(path); }
    }
}
