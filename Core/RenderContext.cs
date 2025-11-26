using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.InteropServices;
using Veldrid;
using Veldrid.SPIRV;

namespace PalletViewer3D.Rendering.Core;

/// <summary>
/// Main rendering context that manages Veldrid graphics device and resources.
/// Supports Vulkan, Direct3D 11, and Metal backends.
/// </summary>
public class RenderContext : IDisposable
{
    private GraphicsDevice? _graphicsDevice;
    private CommandList? _commandList;
    private Framebuffer? _framebuffer;
    private Texture? _colorTarget;
    private Texture? _depthTarget;
    private Texture? _stagingTexture;

    private uint _width;
    private uint _height;
    private bool _isInitialized;
    private bool _disposed;

    public GraphicsDevice? GraphicsDevice => _graphicsDevice;
    public CommandList? CommandList => _commandList;
    public Framebuffer? Framebuffer => _framebuffer;
    public uint Width => _width;
    public uint Height => _height;
    public bool IsInitialized => _isInitialized;

    public GraphicsBackend Backend { get; private set; }

    /// <summary>
    /// Initialize the render context with the specified size.
    /// Attempts Vulkan first, falls back to D3D11, then OpenGL.
    /// </summary>
    public void Initialize(uint width, uint height, GraphicsBackend? preferredBackend = null)
    {
        if (_isInitialized)
            return;

        _width = Math.Max(1, width);
        _height = Math.Max(1, height);

        // Determine the best available backend
        Backend = preferredBackend ?? GetBestAvailableBackend();

        var options = new GraphicsDeviceOptions
        {
            PreferStandardClipSpaceYDirection = true,
            PreferDepthRangeZeroToOne = true,
            SyncToVerticalBlank = false,
            Debug = false
        };

        Exception? lastException = null;

        // Try preferred backend first
        var backendsToTry = new List<GraphicsBackend> { Backend };
        backendsToTry.AddRange(GetFallbackBackends(Backend));

        foreach (var backend in backendsToTry)
        {
            try
            {
                _graphicsDevice = CreateGraphicsDeviceForBackend(options, backend);
                Backend = backend;
                break;
            }
            catch (Exception ex)
            {
                lastException = ex;
                continue;
            }
        }

        if (_graphicsDevice == null)
        {
            throw new InvalidOperationException(
                $"Failed to create graphics device with any available backend. Last error: {lastException?.Message}",
                lastException);
        }

        _commandList = _graphicsDevice.ResourceFactory.CreateCommandList();

        CreateFramebuffer();
        _isInitialized = true;
    }

    private static GraphicsDevice CreateGraphicsDeviceForBackend(GraphicsDeviceOptions options, GraphicsBackend backend)
    {
        // For offscreen rendering, we create a graphics device without a swapchain
        return backend switch
        {
            GraphicsBackend.Vulkan => GraphicsDevice.CreateVulkan(options),
            GraphicsBackend.Direct3D11 => GraphicsDevice.CreateD3D11(options),
            GraphicsBackend.OpenGL => throw new NotSupportedException("OpenGL requires a window context"),
            // for metal, check if the operating system is macOS
            GraphicsBackend.Metal => OperatingSystem.IsMacOS() ? GraphicsDevice.CreateMetal(options) : throw new NotSupportedException("Metal is only supported on macOS/iOS"),
            _ => GraphicsDevice.CreateVulkan(options)
        };
    }

    private static GraphicsBackend GetBestAvailableBackend()
    {
        // Prefer Vulkan for best performance and compatibility
        if (GraphicsDevice.IsBackendSupported(GraphicsBackend.Vulkan))
            return GraphicsBackend.Vulkan;

        // Fallback to D3D11 on Windows
        if (OperatingSystem.IsWindows() && GraphicsDevice.IsBackendSupported(GraphicsBackend.Direct3D11))
            return GraphicsBackend.Direct3D11;

        // Metal on macOS
        if (OperatingSystem.IsMacOS() && GraphicsDevice.IsBackendSupported(GraphicsBackend.Metal))
            return GraphicsBackend.Metal;

        return GraphicsBackend.Vulkan;
    }

    private static IEnumerable<GraphicsBackend> GetFallbackBackends(GraphicsBackend primary)
    {
        var backends = new[] { GraphicsBackend.Vulkan, GraphicsBackend.Direct3D11 };
        return backends.Where(b => b != primary && GraphicsDevice.IsBackendSupported(b));
    }

    private void CreateFramebuffer()
    {
        if (_graphicsDevice == null) return;

        var factory = _graphicsDevice.ResourceFactory;

        // Dispose old resources
        _colorTarget?.Dispose();
        _depthTarget?.Dispose();
        _framebuffer?.Dispose();
        _stagingTexture?.Dispose();

        // Create color target
        _colorTarget = factory.CreateTexture(TextureDescription.Texture2D(
            _width, _height, 1, 1,
            PixelFormat.R8_G8_B8_A8_UNorm,
            TextureUsage.RenderTarget | TextureUsage.Sampled));

        // Create depth target - use D24_UNorm_S8_UInt which is widely supported
        _depthTarget = factory.CreateTexture(TextureDescription.Texture2D(
            _width, _height, 1, 1,
            PixelFormat.D24_UNorm_S8_UInt,
            TextureUsage.DepthStencil));

        // Create staging texture for CPU readback
        _stagingTexture = factory.CreateTexture(TextureDescription.Texture2D(
            _width, _height, 1, 1,
            PixelFormat.R8_G8_B8_A8_UNorm,
            TextureUsage.Staging));

        _framebuffer = factory.CreateFramebuffer(new FramebufferDescription(_depthTarget, _colorTarget));
    }

    /// <summary>
    /// Resize the render target.
    /// </summary>
    public void Resize(uint width, uint height)
    {
        if (!_isInitialized || _graphicsDevice == null)
            return;

        width = Math.Max(1, width);
        height = Math.Max(1, height);

        if (width == _width && height == _height)
            return;

        _width = width;
        _height = height;

        _graphicsDevice.WaitForIdle();
        CreateFramebuffer();
    }

    /// <summary>
    /// Begin a new frame.
    /// </summary>
    public void BeginFrame(Vector4 clearColor)
    {
        if (_commandList == null || _framebuffer == null)
            return;

        _commandList.Begin();
        _commandList.SetFramebuffer(_framebuffer);
        _commandList.ClearColorTarget(0, new RgbaFloat(clearColor.X, clearColor.Y, clearColor.Z, clearColor.W));
        _commandList.ClearDepthStencil(1.0f, 0);
        _commandList.SetViewport(0, new Viewport(0, 0, _width, _height, 0, 1));
        _commandList.SetScissorRect(0, 0, 0, _width, _height);
    }

    /// <summary>
    /// End the current frame and submit for rendering.
    /// </summary>
    public void EndFrame()
    {
        if (_commandList == null || _graphicsDevice == null)
            return;

        _commandList.End();
        _graphicsDevice.SubmitCommands(_commandList);
        _graphicsDevice.WaitForIdle(); // Wait for GPU to finish before reading pixels
    }

    /// <summary>
    /// Copy the rendered frame to a byte array for display.
    /// </summary>
    public byte[]? GetFramePixels()
    {
        if (_graphicsDevice == null || _commandList == null ||
            _colorTarget == null || _stagingTexture == null)
            return null;

        // Copy render target to staging texture
        var copyCommand = _graphicsDevice.ResourceFactory.CreateCommandList();
        copyCommand.Begin();
        copyCommand.CopyTexture(_colorTarget, _stagingTexture);
        copyCommand.End();
        _graphicsDevice.SubmitCommands(copyCommand);
        _graphicsDevice.WaitForIdle();
        copyCommand.Dispose();

        // Map and read pixels
        var map = _graphicsDevice.Map<byte>(_stagingTexture, MapMode.Read);
        var pixels = new byte[_width * _height * 4];

        // Copy row by row to handle potential row pitch differences
        var rowPitch = (int)map.MappedResource.RowPitch;
        for (int y = 0; y < _height; y++)
        {
            var srcOffset = y * rowPitch;
            var dstOffset = y * (int)_width * 4;
            for (int x = 0; x < (int)_width * 4; x++)
            {
                pixels[dstOffset + x] = map[srcOffset + x];
            }
        }

        _graphicsDevice.Unmap(_stagingTexture);

        return pixels;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        _graphicsDevice?.WaitForIdle();

        _stagingTexture?.Dispose();
        _framebuffer?.Dispose();
        _depthTarget?.Dispose();
        _colorTarget?.Dispose();
        _commandList?.Dispose();
        _graphicsDevice?.Dispose();
    }
}
