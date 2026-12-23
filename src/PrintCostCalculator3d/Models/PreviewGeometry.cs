using HelixToolkit.Nex.Geometries;
using HelixToolkit.Nex.Graphics;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Threading;

namespace PrintCostCalculator3d.Models;

internal sealed record PreviewGeometry(Geometry Mesh, Vector3 Center, float Radius, bool Lines)
{
    public static PreviewGeometry? Build(object source, int layer, CancellationToken token)
    {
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
                float x = 0, y = 0;
                foreach (var move in code.Commands[i])
                {
                    token.ThrowIfCancellationRequested();
                    float px = double.IsFinite(move.PrevX) ? (float)move.PrevX : x;
                    float py = double.IsFinite(move.PrevY) ? (float)move.PrevY : y;
                    x = double.IsFinite(move.X) ? (float)move.X : px;
                    y = double.IsFinite(move.Y) ? (float)move.Y : py;
                    if (!move.IsExtruding || (x == px && y == py)) continue;
                    Add(new(px, py, z));
                    Add(new(x, y, z));
                }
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
            if (points.Count == 0) throw new InvalidDataException();
        }

        if (points.Count == 0) return null;
        token.ThrowIfCancellationRequested();
        var mesh = source is Gcode
            ? new Geometry(points, Topology.Line)
            : new Geometry(points, normals, Enumerable.Range(0, points.Count).Select(i => (uint)i));
        mesh.CreateBoundingBox();
        mesh.CreateBoundingSphere();
        return new(mesh, (min + max) / 2, Math.Max(0.01f, Vector3.Distance(min, max) / 2), source is Gcode);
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
                    token.ThrowIfCancellationRequested();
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
            token.ThrowIfCancellationRequested();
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
