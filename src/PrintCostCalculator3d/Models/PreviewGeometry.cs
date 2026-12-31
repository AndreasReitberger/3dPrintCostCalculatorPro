using HelixToolkit.Nex.Geometries;
using HelixToolkit.Nex.Graphics;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Threading;

namespace PrintCostCalculator3d.Models;

internal sealed record PreviewGeometry(Geometry Mesh, Vector3 Center, float Radius, int Segments)
{
    public HelixToolkit.Nex.Maths.BoundingBox? ModelBounds { get; private init; }
    // Keep large jobs within a reasonable upload budget (sixteen vertices per extrusion).
    private const int MaxSolidSegments = 120_000;

    internal static int FirstVisibleLayer(Gcode? code)
    {
        if (code?.Commands is not { Count: > 1 } commands) return 0;
        int count = Math.Min(commands.Count, code.ZHeights.Count);
        for (int i = 0; i < count; i++)
            if (LayerSegments(code, i, default).Any()) return i;
        return 0;
    }

    private static IEnumerable<(Vector3 Start, Vector3 End)> LayerSegments(
        Gcode code, int index, CancellationToken token, float z = 0)
    {
        float x = 0, y = 0;
        foreach (var move in code.Commands[index])
        {
            if (token.IsCancellationRequested) yield break;
            float px = double.IsFinite(move.PrevX) ? (float)move.PrevX : x;
            float py = double.IsFinite(move.PrevY) ? (float)move.PrevY : y;
            x = double.IsFinite(move.X) ? (float)move.X : px;
            y = double.IsFinite(move.Y) ? (float)move.Y : py;
            if (move.IsExtruding && (x != px || y != py))
                yield return (new(px, py, z), new(x, y, z));
        }
    }

    public static PreviewGeometry? Build(object source, int layer, CancellationToken token)
    {
        if (token.IsCancellationRequested) return null;
        List<Vector4> points = [];
        List<VertexProperties> normals = [];
        var min = new Vector3(float.MaxValue);
        var max = new Vector3(float.MinValue);
        void Add(Vector3 point)
        {
            if (!float.IsFinite(point.LengthSquared()))
                throw new InvalidDataException();
            min = Vector3.Min(min, point);
            max = Vector3.Max(max, point);
            points.Add(new(point, 1));
        }

        if (source is Gcode code)
        {
            var heights = code.ZHeights.Keys.ToArray();
            for (int i = Math.Max(0, layer); i < code.Commands.Count && i < heights.Length; i++)
            {
                if (layer >= 0 && i != layer) break;
                float z = (float)heights[i];
                foreach (var (start, end) in LayerSegments(code, i, token, z))
                {
                    Add(start);
                    Add(end);
                }
                if (token.IsCancellationRequested) return null;
            }
        }
        else
        {
            void Triangle(Vector3 a, Vector3 b, Vector3 c)
            {
                var normal = Vector3.Cross(b - a, c - a);
                if (normal.LengthSquared() == 0) return;
                var properties = new VertexProperties(Vector3.Normalize(normal));
                Add(a); Add(b); Add(c);
                normals.Add(properties); normals.Add(properties); normals.Add(properties);
            }
            ReadStl((string)source, Triangle, token);
            if (token.IsCancellationRequested) return null;
            if (points.Count == 0) throw new InvalidDataException();
        }

        if (token.IsCancellationRequested || points.Count == 0) return null;
        int segments = source is Gcode ? points.Count / 2 : 0;
        Geometry mesh;
        if (source is Gcode job && layer < 0 && segments <= MaxSolidSegments)
        {
            var solid = Extrusions(job, points, token);
            if (solid == null) return null;
            mesh = solid;
        }
        else if (segments > 0)
        {
            mesh = new Geometry(points, Topology.Line);
            if (layer < 0)
            {
                // Nex lines are unlit. Encode height and direction so large jobs retain contours.
                for (int i = 0; i < points.Count; i += 2)
                {
                    if (token.IsCancellationRequested) { mesh.Dispose(); return null; }
                    var direction = Vector4.Normalize(points[i + 1] - points[i]);
                    float height = (points[i].Z - min.Z) / Math.Max(0.01f, max.Z - min.Z);
                    float light = MathF.Abs(direction.X * .8f + direction.Y * .6f);
                    var color = new Vector4(.26f + .44f * light + .3f * height, .08f + .37f * height, .04f, 1);
                    mesh.VertexColors.Add(color);
                    mesh.VertexColors.Add(color);
                }
            }
        }
        else mesh = new Geometry(points, normals, Enumerable.Range(0, points.Count).Select(i => (uint)i));
        mesh.CreateBoundingBox();
        mesh.CreateBoundingSphere();
        var bounds = mesh.BoundingBoxLocal;
        return new(mesh, bounds.Center, Math.Max(0.01f, bounds.Size.Length() / 2), segments)
        {
            ModelBounds = segments >= 100 && layer < 0 ? FindModelBounds(points, min, max) : null
        };
    }

    // Prime lines near the edge of the bed can dominate the initial camera fit.
    // Sample the central 98% of endpoints, but keep the complete mesh for Zoom Extents.
    private static HelixToolkit.Nex.Maths.BoundingBox? FindModelBounds(List<Vector4> points, Vector3 min, Vector3 max)
    {
        int count = Math.Min(8192, points.Count);
        var xs = new float[count];
        var ys = new float[count];
        for (int i = 0; i < count; i++)
        {
            var p = points[(int)((long)i * points.Count / count)];
            xs[i] = p.X;
            ys[i] = p.Y;
        }
        Array.Sort(xs);
        Array.Sort(ys);
        int trim = count / 100;
        var low = new Vector3(xs[trim], ys[trim], min.Z);
        var high = new Vector3(xs[count - trim - 1], ys[count - trim - 1], max.Z);
        float margin = Math.Max(1f, (high - low).Length() * .08f);
        if ((max - min).Length() < (high - low).Length() * 1.4f) return null;
        return new(low - new Vector3(margin, margin, .4f), high + new Vector3(margin, margin, .4f));
    }

    private static Geometry? Extrusions(Gcode code, List<Vector4> points, CancellationToken token)
    {
        var nozzle = code.NozzleDiameter > 0 ? code.NozzleDiameter : code.NozzleDiameters.FirstOrDefault();
        float width = nozzle is > 0 and <= 3 ? (float)nozzle : .4f;
        var heights = new Dictionary<float, float>();
        float previous = 0;
        foreach (float z in code.ZHeights.Keys.OrderBy(z => z).Select(z => (float)z))
        {
            float step = z - previous;
            heights[z] = step > 0 && step <= width ? step : width / 2;
            previous = z;
        }

        var vertices = new List<Vector4>(points.Count * 8);
        var properties = new List<VertexProperties>(points.Count * 8);
        var indices = new List<uint>(points.Count * 18);
        for (int i = 0; i < points.Count; i += 2)
        {
            if (token.IsCancellationRequested) return null;
            var a = new Vector3(points[i].X, points[i].Y, points[i].Z);
            var b = new Vector3(points[i + 1].X, points[i + 1].Y, points[i + 1].Z);
            var tangent = Vector3.Normalize(b - a);
            var side = Vector3.Cross(Vector3.UnitZ, tangent);
            float halfHeight = heights[a.Z] / 2;
            // Separate face normals keep neighbouring layers from producing false stripes at a distance.
            var across = side * (width / 2);
            var down = Vector3.UnitZ * (2 * halfHeight);
            var left = a - across;
            var right = a + across;
            uint first = (uint)vertices.Count;
            void Face(Vector3 u, Vector3 v, Vector3 normal)
            {
                uint offset = (uint)vertices.Count;
                vertices.Add(new(u, 1));
                vertices.Add(new(v, 1));
                vertices.Add(new(u + (b - a), 1));
                vertices.Add(new(v + (b - a), 1));
                for (int k = 0; k < 4; k++) properties.Add(new(normal));
                indices.Add(offset); indices.Add(offset + 1); indices.Add(offset + 2);
                indices.Add(offset + 1); indices.Add(offset + 3); indices.Add(offset + 2);
            }
            Face(right, left, Vector3.UnitZ);
            Face(left, left - down, -side);
            Face(left - down, right - down, -Vector3.UnitZ);
            Face(right - down, right, side);
            indices.Add(first); indices.Add(first + 8); indices.Add(first + 1);
            indices.Add(first); indices.Add(first + 9); indices.Add(first + 8);
            indices.Add(first + 2); indices.Add(first + 3); indices.Add(first + 10);
            indices.Add(first + 2); indices.Add(first + 10); indices.Add(first + 11);
        }
        return new Geometry(vertices, properties, indices);
    }

    private static void ReadStl(string path, Action<Vector3, Vector3, Vector3> triangle, CancellationToken token)
    {
        using var stream = File.OpenRead(path);
        if (stream.Length >= 84)
        {
            using var reader = new BinaryReader(stream, System.Text.Encoding.ASCII, leaveOpen: true);
            stream.Position = 80;
            uint count = reader.ReadUInt32();
            if (84L + 50L * count == stream.Length)
            {
                Vector3 ReadPoint() => new(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                for (uint i = 0; i < count; i++)
                {
                    if (token.IsCancellationRequested) return;
                    ReadPoint(); // Recompute normals from the winding, including for files with zero normals.
                    triangle(ReadPoint(), ReadPoint(), ReadPoint());
                    reader.ReadUInt16();
                }
                return;
            }
        }
        stream.Position = 0;
        using var text = new StreamReader(stream);
        var vertices = new Vector3[3];
        int index = 0;
        while (text.ReadLine() is { } line)
        {
            if (token.IsCancellationRequested) return;
            if (!line.TrimStart().StartsWith("vertex", StringComparison.OrdinalIgnoreCase)) continue;
            var parts = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 4) throw new InvalidDataException();
            static float Parse(string value) => float.Parse(value, NumberStyles.Float, CultureInfo.InvariantCulture);
            vertices[index++] = new(Parse(parts[1]), Parse(parts[2]), Parse(parts[3]));
            if (index != 3) continue;
            triangle(vertices[0], vertices[1], vertices[2]);
            index = 0;
        }
        if (index != 0) throw new InvalidDataException();
    }
}
