using HelixToolkit.Nex.Wpf;
using MahApps.Metro.Controls;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Models;
using PrintCostCalculator3d.Resources.Localization;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using EventManager = PrintCostCalculator3d.Models.EventLogger.EventManager;

namespace PrintCostCalculator3d.Controls;

public sealed class PrintViewport : Grid
{
    private static DependencyProperty Option(string name, object value, Type type) =>
        DependencyProperty.Register(name, type, typeof(PrintViewport),
            new PropertyMetadata(value, (sender, _) => ((PrintViewport)sender).Refresh()));
    public static readonly DependencyProperty SourceProperty = Option(nameof(Source), null!, typeof(object));
    public static readonly DependencyProperty LayerProperty = Option(nameof(Layer), -1, typeof(int));
    public static readonly DependencyProperty RotateAtPointerProperty = DependencyProperty.Register(
        nameof(RotateAtPointer), typeof(bool), typeof(PrintViewport), new PropertyMetadata(true));
    public static readonly DependencyProperty ShowCameraInfoProperty = DependencyProperty.Register(
        nameof(ShowCameraInfo), typeof(bool), typeof(PrintViewport),
        new PropertyMetadata(false, (sender, _) => ((PrintViewport)sender).UpdateInfo()));
    public object? Source { get => GetValue(SourceProperty); set => SetValue(SourceProperty, value); }
    public int Layer { get => (int)GetValue(LayerProperty); set => SetValue(LayerProperty, value); }
    public bool RotateAtPointer { get => (bool)GetValue(RotateAtPointerProperty); set => SetValue(RotateAtPointerProperty, value); }
    public bool ShowCameraInfo { get => (bool)GetValue(ShowCameraInfoProperty); set => SetValue(ShowCameraInfoProperty, value); }

    private readonly TextBlock status = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(12),
        VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
    private readonly TextBlock info = new() { IsHitTestVisible = false, Margin = new Thickness(6) };
    private readonly ProgressRing activity = new()
    {
        Width = 40, Height = 40, Foreground = Brushes.White, IsActive = false
    };
    private readonly Border loadingOverlay = new()
    {
        Background = new SolidColorBrush(Color.FromArgb(190, 24, 28, 36)),
        CornerRadius = new CornerRadius(32), Padding = new Thickness(12),
        HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
        Visibility = Visibility.Collapsed, IsHitTestVisible = false
    };
    private HelixViewport? viewport;
    private PrintScene? scene;
    private CancellationTokenSource? loading;
    private static bool unavailable;
    private Point last;
    private Vector3 pivot;
    private object? displayed;

    public PrintViewport()
    {
        Background = Brushes.Transparent;
        Focusable = true;
        ClipToBounds = true;
        Children.Add(status);
        Children.Add(info);
        loadingOverlay.Child = activity;
        Children.Add(loadingOverlay);
        Loaded += (_, _) => Refresh();
        Unloaded += (_, _) => Release();
        IsVisibleChanged += (_, _) => Refresh();
    }

    internal async void Refresh()
    {
        loading?.Cancel();
        if (viewport != null) viewport.BeforeRender -= FirstFrame;
        if (!IsLoaded || !IsVisible || Source is not { } source)
        {
            Release();
            status.Text = string.Empty;
            return;
        }
        if (unavailable)
        {
            SetLoading(false);
            status.Text = Strings.PreviewUnavailable;
            return;
        }
        using var request = new CancellationTokenSource();
        loading = request;
        var layer = Layer;
        try
        {
            status.Text = string.Empty;
            SetLoading(true);
            PreviewGeometry? data;
            try
            {
                // A slider change supersedes the previous frame. Skip it without throwing.
                await Task.Delay(60);
                if (request.IsCancellationRequested) return;
                data = await Task.Run(() => PreviewGeometry.Build(source, layer, request.Token));
            }
            catch (Exception ex)
            {
                if (request.IsCancellationRequested) return;
                Release();
                status.Text = Strings.PreviewFailed;
                EventManager.Instance.LogError(ex);
                return;
            }
            if (request.IsCancellationRequested || unavailable)
            {
                data?.Mesh.Dispose();
                if (unavailable)
                {
                    SetLoading(false);
                    status.Text = Strings.PreviewUnavailable;
                }
                return;
            }
            status.Text = string.Empty;
            if (data is null)
            {
                scene?.Show(null);
                SetLoading(false);
                return;
            }
            if (scene is null)
            {
                try
                {
                    var pending = new PrintScene();
                    try
                    {
                        await Task.Run(pending.Initialize);
                    }
                    catch
                    {
                        pending.Dispose();
                        throw;
                    }
                    if (request.IsCancellationRequested || unavailable)
                    {
                        pending.Dispose();
                        data.Mesh.Dispose();
                        if (!request.IsCancellationRequested) SetLoading(false);
                        return;
                    }
                    scene = pending;
                    viewport = new HelixViewport { IsHitTestVisible = false, ViewportClient = scene };
                    viewport.Loaded += AttachEngine;
                    Children.Insert(0, viewport);
                }
                catch
                {
                    data.Mesh.Dispose();
                    throw;
                }
            }
            scene.Show(data);
            if (!ReferenceEquals(displayed, source)) Fit(DefaultDirection, focusModel: true);
            displayed = source;
            viewport!.BeforeRender += FirstFrame;
        }
        catch (Exception ex)
        {
            if (!request.IsCancellationRequested) await DisableAsync(ex);
        }
        finally
        {
            if (ReferenceEquals(loading, request)) loading = null;
        }
    }

    private void SetLoading(bool active)
    {
        loadingOverlay.Visibility = active ? Visibility.Visible : Visibility.Collapsed;
        activity.IsActive = active;
    }

    private void FirstFrame(object? sender, HelixToolkit.Nex.Interop.ViewportRenderingEventArgs args)
    {
        if (sender != viewport || viewport is null) return;
        viewport.BeforeRender -= FirstFrame;
        SetLoading(false);
    }

    private async void AttachEngine(object sender, RoutedEventArgs args)
    {
        if (viewport != sender || scene is null) return;
        // Assign after Loaded so shared-surface creation happens inside our error boundary.
        try { viewport.Engine = scene.Engine; }
        catch (Exception ex) { await DisableAsync(ex); }
    }

    private async Task DisableAsync(Exception ex)
    {
        Release();
        EventManager.Instance.LogError(ex);
        status.Text = Strings.PreviewUnavailable;
        if (unavailable) return;
        unavailable = true;
        if (Window.GetWindow(this) is MetroWindow window)
        {
            try { await window.ShowMessageAsync(Strings.Error, status.Text); }
            catch (Exception dialogError) { EventManager.Instance.LogError(dialogError); }
        }
    }

    private void Release()
    {
        SetLoading(false);
        loading?.Cancel();
        displayed = null;
        info.Text = string.Empty;
        if (viewport is not null)
        {
            viewport.Loaded -= AttachEngine;
            viewport.BeforeRender -= FirstFrame;
            Children.Remove(viewport);
            try { viewport.Dispose(); }
            catch (Exception ex) { EventManager.Instance.LogError(ex); }
            viewport = null;
        }
        try { scene?.Dispose(); }
        catch (Exception ex) { EventManager.Instance.LogError(ex); }
        scene = null;
    }

    private Vector3 DefaultDirection => Layer >= 0 ? Vector3.UnitZ : new Vector3(0.75f, -1, 0.78f);
    public void ZoomExtents() => Fit(DefaultDirection);
    private void Fit(Vector3 direction, bool focusModel = false)
    {
        scene?.Fit(direction, (float)(ActualWidth / Math.Max(1, ActualHeight)), focusModel);
        UpdateInfo();
    }

    private void UpdateInfo() => info.Text = ShowCameraInfo && scene is { } view
        ? $"{view.Camera.Position:F1} → {view.Camera.Target:F1}" : string.Empty;

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        switch (e.Key)
        {
            case Key.B: Fit(Vector3.UnitY); break;
            case Key.F: Fit(-Vector3.UnitY); break;
            case Key.L: Fit(-Vector3.UnitX); break;
            case Key.R: Fit(Vector3.UnitX); break;
            case Key.U: Fit(Vector3.UnitZ); break;
            case Key.D: Fit(-Vector3.UnitZ); break;
            case Key.E when Keyboard.Modifiers == ModifierKeys.Control: ZoomExtents(); break;
            default: return;
        }
        e.Handled = true;
    }

    private Vector3 Offset(System.Windows.Vector delta)
    {
        var camera = scene!.Camera;
        var right = Vector3.Normalize(Vector3.Cross(camera.LookDir, camera.Up));
        var up = Vector3.Cross(right, camera.LookDir);
        var scale = 2 * Vector3.Distance(camera.Position, camera.Target) * MathF.Tan(camera.Fov / 2);
        return (right * (float)delta.X - up * (float)delta.Y) * scale / (float)Math.Max(1, ActualHeight);
    }

    protected override void OnMouseDown(MouseButtonEventArgs e)
    {
        base.OnMouseDown(e);
        if (scene is null) return;
        Focus();
        CaptureMouse();
        last = e.GetPosition(this);
        pivot = scene.Camera.Target;
        if (RotateAtPointer) pivot += Offset(last - new Point(ActualWidth / 2, ActualHeight / 2));
    }

    protected override void OnMouseUp(MouseButtonEventArgs e)
    {
        base.OnMouseUp(e);
        ReleaseMouseCapture();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!IsMouseCaptured || scene is null) return;
        var camera = scene.Camera;
        var delta = e.GetPosition(this) - last;
        last = e.GetPosition(this);
        if (e.RightButton == MouseButtonState.Pressed)
        {
            var right = Vector3.Normalize(Vector3.Cross(camera.LookDir, camera.Up));
            var rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, (float)-delta.X * .008f)
                * Quaternion.CreateFromAxisAngle(right, (float)-delta.Y * .008f);
            camera.Position = pivot + Vector3.Transform(camera.Position - pivot, rotation);
            camera.Target = pivot + Vector3.Transform(camera.Target - pivot, rotation);
            camera.Up = Vector3.Transform(camera.Up, rotation);
        }
        else if (e.LeftButton == MouseButtonState.Pressed)
        {
            var offset = Offset(delta);
            camera.Position -= offset;
            camera.Target -= offset;
        }
        else if (e.MiddleButton == MouseButtonState.Pressed) Zoom((float)delta.Y * .01f);
        UpdateInfo();
    }

    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        base.OnMouseWheel(e);
        if (scene is null) return;
        Zoom(-e.Delta * .001f);
        e.Handled = true;
        UpdateInfo();
    }

    private void Zoom(float step)
    {
        var camera = scene!.Camera;
        float distance = Vector3.Distance(camera.Target, camera.Position) * MathF.Exp(step);
        camera.Position = camera.Target - camera.LookDir * Math.Clamp(distance, camera.NearPlane * 2, camera.FarPlane / 2);
    }
}
