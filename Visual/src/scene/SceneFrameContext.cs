using SDL3;

namespace GlimmerWorks.Visual.Scene;

public readonly record struct SceneFrameContext(
    IntPtr Device,
    IntPtr Window,
    IntPtr CommandBuffer,
    IntPtr SwapchainTexture,
    uint Width,
    uint Height,
    SDL.GPUTextureFormat SwapchainFormat,
    float InterpolationAlpha);