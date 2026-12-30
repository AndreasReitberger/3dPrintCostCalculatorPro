using HelixToolkit.Nex;
using HelixToolkit.Nex.Engine;
using HelixToolkit.Nex.Engine.Cameras;
using HelixToolkit.Nex.Engine.Components;
using HelixToolkit.Nex.Graphics;
using HelixToolkit.Nex.Graphics.Vulkan;
using HelixToolkit.Nex.Interop;
using HelixToolkit.Nex.Interop.DirectX;
using HelixToolkit.Nex.Material;
using HelixToolkit.Nex.Rendering;
using HelixToolkit.Nex.Rendering.Components;
using HelixToolkit.Nex.Scene;
using PrintCostCalculator3d.Models;
using System.Numerics;

namespace PrintCostCalculator3d.Controls;

internal sealed class PrintScene : IViewportClient, IDisposable
{
    private IContext? context;
    private Engine? engine;
    private WorldDataProvider? world;
    private Node? model;
    private PBRMaterialProperties? material;
    private PreviewGeometry? current;
    public PerspectiveCamera Camera { get; } = new();
    public IRenderDataProvider? DataProvider => world;
    public ICameraParamsProvider Update(RenderContext context, float deltaTime) => Camera;

    public Engine Engine => engine ?? throw new InvalidOperationException();

    public void Initialize()
    {
        // WPF shares a D3D9 surface with D3D11. Vulkan must select that adapter too.
        using var device = new D3D11DeviceManager(D3D9AdapterInfo.GetAdapterLuid());
        context = VulkanBuilder.CreateHeadless(new VulkanContextConfig
        {
            EnableExternalMemoryWin32 = true,
            RequiredDeviceLuid = device.AdapterLuid,
            EnableValidation = false
        }, initialize: false);
        var result = context.Initialize();
        if (result != ResultCode.Ok)
            throw new NotSupportedException($"Vulkan initialization: {result}");

        engine = EngineBuilder.Create(context).WithDefaultNodes().WithSSAO().WithSMAA().WithInteropTarget(EngineInteropTarget.WPF).Build();
        world = engine.CreateWorldDataProvider();
        if (!world.Initialize())
            throw new InvalidOperationException("Failed to initialize the Nex scene.");
    }

    public void Show(PreviewGeometry? data)
    {
        model?.Dispose();
        model = null;
        material?.Dispose();
        material = null;
        current?.Mesh.Dispose();
        current = data;
        if (data is null || world is null) return;
        if (!Engine.Add(data.Mesh).Valid)
            throw new InvalidOperationException("Failed to upload preview geometry.");
        if (data.Mesh.Topology == Topology.Line)
        {
            var lines = world.World.CreateLineNode("Extrusion");
            model = lines;
            lines.Geometry = data.Mesh;
            lines.LineThickness = 2;
            lines.LineColor = new(1f, 0.45f, 0.06f, 1f);
        }
        else
        {
            material = Engine.ResourceManager.PBRPropertyManager.Create("PBR");
            material.Properties.Albedo = data.Segments > 0
                ? new Vector3(.52f, .105f, .014f)
                : new Vector3(.12f, .32f, .54f);
            material.Properties.Roughness = 0.65f;
            material.Properties.Ao = material.Properties.Opacity = 1;
            model = world.World.CreateMeshNode(data.Segments > 0 ? "Extrusion" : "STL", new MeshDrawInfo(data.Mesh, material));
            void Light(string name, Vector3 direction, float intensity)
            {
                var light = new Node(world.World, name);
                light.Entity.Set(new DirectionalLightInfo { Direction = Vector3.Normalize(direction),
                    Color = new(1f, 1f, 1f, 1f), Intensity = intensity });
                model.AddChild(light);
            }
            Light("Key", new(1, 1.05f, -3), 1.15f);
            Light("Fill", new(-2, 1, 1), .15f);
            Light("Rim", new(-1, -3, .1f), .22f);
        }
    }

    public void Fit(Vector3 direction, float aspect, bool focusModel = false)
    {
        if (current is null) return;
        var bounds = focusModel && current.ModelBounds is { } modelBounds
            ? modelBounds : current.Mesh.BoundingBoxLocal;
        Camera.Target = bounds.Center;
        var back = Vector3.Normalize(direction);
        var vertical = direction.X == 0 && direction.Y == 0 ? Vector3.UnitY : Vector3.UnitZ;
        var right = Vector3.Normalize(Vector3.Cross(vertical, back));
        Camera.Up = Vector3.Cross(back, right);
        Camera.Fov = MathF.PI / 6;
        float distance = 0;
        foreach (var corner in bounds.GetCorners())
        {
            var delta = corner - Camera.Target;
            float span = Math.Max(Math.Abs(Vector3.Dot(delta, right)) / Math.Max(.05f, aspect),
                Math.Abs(Vector3.Dot(delta, Camera.Up)));
            distance = Math.Max(distance, Vector3.Dot(delta, back) + 1.12f * span / MathF.Tan(Camera.Fov / 2));
        }
        distance = Math.Max(distance, .55f * bounds.Size.Length());
        Camera.Position = Camera.Target + back * distance;
        Camera.NearPlane = current.Radius / 1000;
        Camera.FarPlane = distance * 100;
    }

    public void Dispose()
    {
        try { Show(null); }
        finally
        {
            try { world?.Dispose(); }
            finally
            {
                try { engine?.Teardown(); }
                finally { context?.Dispose(); }
            }
        }
    }
}
