using System.Runtime.InteropServices;
using Encore.Core;
using Windows.Foundation.Metadata;
using Windows.Graphics.Capture;
using Windows.Graphics.DirectX;
using Windows.Graphics.DirectX.Direct3D11;
using WinRT;

namespace Encore.Services;

public sealed class GameCapture
{
    private readonly GameTracker _game;
    private readonly Lock _gate = new();
    private IDirect3DDevice? _device;
    private Direct3D11CaptureFramePool? _pool;
    private GraphicsCaptureSession? _session;
    private IntPtr _window;
    private Windows.Graphics.SizeInt32 _size;

    public GameCapture(GameTracker game)
    {
        _game = game;
        game.Changed += Apply;
    }

    public bool Wanted
    {
        get;
        set
        {
            field = value;
            Apply();
        }
    }

    public event Action<TimeSpan>? Frame;

    private void Apply()
    {
        var target = Wanted ? _game.Open?.Window ?? IntPtr.Zero : IntPtr.Zero;
        if (target == _window)
            return;
        Stop();
        _window = target;
        if (target != IntPtr.Zero)
            Begin(target);
    }

    private void Begin(IntPtr window)
    {
        try
        {
            var item = GraphicsCaptureItem.TryCreateFromWindowId(new Windows.UI.WindowId((ulong)window));
            if (item is null)
                return;
            _device ??= CreateDevice();
            _size = item.Size;
            _pool = Direct3D11CaptureFramePool.CreateFreeThreaded(_device, DirectXPixelFormat.B8G8R8A8UIntNormalized, 2, _size);
            _pool.FrameArrived += OnFrame;
            var session = _pool.CreateCaptureSession(item);
            session.IsCursorCaptureEnabled = false;
            session.IsBorderRequired = false;
            if (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 26100)
                && ApiInformation.IsPropertyPresent(typeof(GraphicsCaptureSession).FullName, nameof(GraphicsCaptureSession.MinUpdateInterval)))
                session.MinUpdateInterval = TimeSpan.FromMilliseconds(1);
            lock (_gate)
                _session = session;
            session.StartCapture();
        }
        catch (Exception error) when (error is COMException or InvalidOperationException or ArgumentException or UnauthorizedAccessException)
        {
            Stop();
        }
    }

    private void Stop()
    {
        lock (_gate)
        {
            _session?.Dispose();
            _pool?.Dispose();
            _session = null;
            _pool = null;
        }
    }

    private void OnFrame(Direct3D11CaptureFramePool pool, object args)
    {
        lock (_gate)
        {
            if (pool != _pool)
                return;
            using var frame = pool.TryGetNextFrame();
            if (frame is null)
                return;
            Frame?.Invoke(frame.SystemRelativeTime);
            if (frame.ContentSize != _size && frame.ContentSize is { Width: > 0, Height: > 0 })
            {
                _size = frame.ContentSize;
                pool.Recreate(_device, DirectXPixelFormat.B8G8R8A8UIntNormalized, 2, _size);
            }
        }
    }

    private static IDirect3DDevice CreateDevice()
    {
        const uint bgraSupport = 0x20;
        Marshal.ThrowExceptionForHR(D3D11CreateDevice(IntPtr.Zero, 1, IntPtr.Zero, bgraSupport, IntPtr.Zero, 0, 7, out var device, out _, out var context));
        Marshal.Release(context);
        try
        {
            var dxgi = new Guid("54ec77fa-1377-44e6-8c32-88fd5f44c84c");
            Marshal.ThrowExceptionForHR(Marshal.QueryInterface(device, in dxgi, out var adapter));
            Marshal.ThrowExceptionForHR(CreateDirect3D11DeviceFromDXGIDevice(adapter, out var inspectable));
            Marshal.Release(adapter);
            var result = MarshalInterface<IDirect3DDevice>.FromAbi(inspectable);
            Marshal.Release(inspectable);
            return result;
        }
        finally
        {
            Marshal.Release(device);
        }
    }

    [DllImport("d3d11.dll")]
    private static extern int D3D11CreateDevice(IntPtr adapter, int driverType, IntPtr software, uint flags, IntPtr levels, uint levelCount, uint sdk, out IntPtr device, out int level, out IntPtr context);

    [DllImport("d3d11.dll")]
    private static extern int CreateDirect3D11DeviceFromDXGIDevice(IntPtr dxgi, out IntPtr device);
}
