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

        engine = EngineBuilder.Create(context).WithDefaultNodes().WithInteropTarget(EngineInteropTarget.WPF).Build();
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
        if (data.Lines)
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
            material.Properties.Albedo = new Vector3(0.35f, 0.64f, 0.85f);
            material.Properties.Roughness = 0.65f;
            material.Properties.Ao = material.Properties.Opacity = 1;
            model = world.World.CreateMeshNode("STL", new MeshDrawInfo(data.Mesh, material));
            foreach (var direction in new[] { new Vector3(1, 2, -3), new Vector3(-2, -1, 1) })
            {
                var light = new Node(world.World, "Light");
                light.Entity.Set(new DirectionalLightInfo { Direction = Vector3.Normalize(direction),
                    Color = new(1f, 1f, 1f, 1f), Intensity = 1f });
                model.AddChild(light);
            }
        }
    }

    public void Fit(Vector3 direction, float aspect)
    {
        if (current is null) return;
        Camera.Target = current.Center;
        var distance = current.Radius * 3 / Math.Clamp(aspect, 0.05f, 1f);
        Camera.Position = Camera.Target + Vector3.Normalize(direction) * distance;
        Camera.Up = direction.X == 0 && direction.Y == 0 ? Vector3.UnitY : Vector3.UnitZ;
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
