using GlimmerWorks.Shared.Log;
using GlimmerWorks.Visual.Configs;
using SDL3;

namespace GlimmerWorks.Visual;

public class GameWindow : IDisposable
{
    private IntPtr _window;
    private IntPtr _gpuDevice;
    private bool _disposed;
    public bool Initialized { get; private set; }

    public IntPtr Window => _window;

    public IntPtr GpuDevice => _gpuDevice;

    /// <summary>
    /// <para>Init</para>
    /// <para>初始化窗口</para>
    /// </summary>
    /// <param name="windowConfig"></param>
    public void Init(WindowConfig windowConfig)
    {
        if (Initialized)
        {
            throw new InvalidOperationException("Window is already initialized.");
        }

        if (!SDL.Init(SDL.InitFlags.Video))
        {
            var error = SDL.GetError();
            LogCat.Error($"SDL initialization failed: {error}");
            throw new InvalidOperationException($"SDL initialization failed: {error}");
        }

        _window = SDL.CreateWindow(
            "GlimmerWorks",
            windowConfig.Width,
            windowConfig.Height,
            SDL.WindowFlags.Resizable
        );

        if (_window == IntPtr.Zero)
        {
            var error = SDL.GetError();
            LogCat.Error($"Failed to create window: {error}");
            SDL.Quit();
            throw new InvalidOperationException($"Failed to create window: {error}");
        }

        _gpuDevice = SDL.CreateGPUDevice(
            SDL.GPUShaderFormat.SPIRV,
            false,
            null
        );

        if (_gpuDevice == IntPtr.Zero)
        {
            var error = SDL.GetError();
            LogCat.Error($"Failed to create GPU device: {error}");
            SDL.DestroyWindow(_window);
            _window = IntPtr.Zero;
            SDL.Quit();
            throw new InvalidOperationException($"Failed to create GPU device: {error}");
        }

        if (!SDL.ClaimWindowForGPUDevice(_gpuDevice, _window))
        {
            var error = SDL.GetError();
            LogCat.Error($"Failed to claim window for GPU device: {error}");
            SDL.DestroyGPUDevice(_gpuDevice);
            _gpuDevice = IntPtr.Zero;
            SDL.DestroyWindow(_window);
            _window = IntPtr.Zero;
            SDL.Quit();
            throw new InvalidOperationException($"Failed to claim window for GPU device: {error}");
        }

        var presentMode = SelectPresentMode(_gpuDevice, _window, windowConfig.VSync);
        if (!SDL.SetGPUSwapchainParameters(
                _gpuDevice,
                _window,
                SDL.GPUSwapchainComposition.SDR,
                presentMode))
        {
            var error = SDL.GetError();
            LogCat.Error($"Failed to configure swapchain: {error}");
            SDL.ReleaseWindowFromGPUDevice(_gpuDevice, _window);
            SDL.DestroyGPUDevice(_gpuDevice);
            _gpuDevice = IntPtr.Zero;
            SDL.DestroyWindow(_window);
            _window = IntPtr.Zero;
            SDL.Quit();
            throw new InvalidOperationException($"Failed to configure swapchain: {error}");
        }

        Initialized = true;
    }

    /// <summary>
    /// <para>Select the appropriate presentation mode</para>
    /// <para>选择合适的呈现模式</para>
    /// </summary>
    /// <param name="device"></param>
    /// <param name="window"></param>
    /// <param name="vsync"></param>
    /// <returns></returns>
    private static SDL.GPUPresentMode SelectPresentMode(IntPtr device, IntPtr window, bool vsync)
    {
        if (vsync)
        {
            return SDL.GPUPresentMode.VSync;
        }

        if (SDL.WindowSupportsGPUPresentMode(device, window, SDL.GPUPresentMode.Immediate))
        {
            return SDL.GPUPresentMode.Immediate;
        }

        if (SDL.WindowSupportsGPUPresentMode(device, window, SDL.GPUPresentMode.Mailbox))
        {
            return SDL.GPUPresentMode.Mailbox;
        }

        return SDL.GPUPresentMode.VSync;
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (_disposed)
        {
            return;
        }

        // 这里的原生句柄需要显式释放，不依赖终结器，避免在非主线程调用 SDL。
        if (_gpuDevice != IntPtr.Zero)
        {
            SDL.WaitForGPUIdle(_gpuDevice);

            if (_window != IntPtr.Zero)
            {
                SDL.ReleaseWindowFromGPUDevice(_gpuDevice, _window);
            }

            SDL.DestroyGPUDevice(_gpuDevice);
            _gpuDevice = IntPtr.Zero;
        }

        if (_window != IntPtr.Zero)
        {
            SDL.DestroyWindow(_window);
            _window = IntPtr.Zero;
        }

        SDL.Quit();
        Initialized = false;
        _disposed = true;
    }
}