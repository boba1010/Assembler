using Assembler.Common;
using Silk.NET.Input;
using Silk.NET.Windowing;
using System.Numerics;
using Vulcan;
using Vulcan.DirectX;
using Vulcan.Graphics;
using Vulcan.Graphics.Descriptions;

namespace Assembler.Test;

public sealed unsafe class AssemblerPreviewer : IDisposable
{
    private const float MinCameraDistance = 0.1f;
    private const float MaxCameraDistance = 100f;
    private const float ZoomSensitivity = 0.0015f;

    private Vector3 _cameraTarget = new(0, 0.85f, 0);
    private float _cameraDistance = 2f;
    private float _yaw = 0f;
    private float _pitch = 0.075f;
    private Vector2 _lastMousePosition;
    private bool _mouseInitialized;
    private readonly IWindow _window;
    private ICommandBuffer _commandBuffer = null!;
    private ISwapchain _swapchain = null!;
    private ICommandQueue _queue = null!;
    private ITexture _depthTexture = null!;
    private RenderResources _resources = null!;
    private MeshRenderer _meshRenderer = null!;

    private readonly Queue<(MeshData Mesh, Matrix4x4 Model, Matrix4x4 Projection)> drawQueue = [];
    private readonly Matrix4x4[] _boneMatrices = new Matrix4x4[RenderResources.MaxBones];

    public IInputContext Input { get; private set; } = null!;

    public IGraphicsDevice Device { get; private set; } = null!;

    public AssemblerPreviewer(IWindow window)
    {
        Array.Fill(_boneMatrices, Matrix4x4.Identity);
        _window = window;
        _window.Load += Window_Load;
        _window.Render += Window_Render;
    }

    public void SetBoneMatrices(ReadOnlySpan<Matrix4x4> matrices)
    {
        int count = Math.Min(matrices.Length, RenderResources.MaxBones);
        matrices[..count].CopyTo(_boneMatrices);
    }

    public void Draw(MeshData mesh, Matrix4x4 model, Matrix4x4 projection)
    {
        drawQueue.Enqueue((mesh, model, projection));
    }

    private void Window_Render(double dt)
    {
        _commandBuffer.Begin();

        var size = _window.Size;

        _commandBuffer.SetViewport(new Viewport
        {
            X = 0,
            Y = 0,
            Width = size.X,
            Height = size.Y,
            MinDepth = 0,
            MaxDepth = 1
        });

        _commandBuffer.SetScissor(new Scissor
        {
            X = 0,
            Y = 0,
            Width = (uint)size.X,
            Height = (uint)size.Y
        });

        _commandBuffer.ClearColor(1f, 1f, 1f, 1f);
        _commandBuffer.ClearDepth(1f);

        _commandBuffer.SetPipeline(_resources.OpaquePipeline);

        _meshRenderer.SetBoneMatrices(_boneMatrices);

        foreach (var (Mesh, Model, Projection) in drawQueue)
        {
            var mvp = Model * GetViewMatrix() * Projection;
            _meshRenderer.Draw(Mesh, mvp);
        }

        _commandBuffer.End();
        _swapchain.Present();
    }

    private void Window_Load()
    {
        Input = _window.CreateInput();
        InitScenePanning();

        Device = Vulcan.Vulcan.CreateDevice(_window);
        Device.Initialize();

        CreateSwapchain(false);

        _resources = new(Device);

        _queue = Device.CreateCommandQueue();
        _commandBuffer = _queue.CreateCommandBuffer();

        ((D3D11CommandBuffer)_commandBuffer).RenderTargetView = ((D3D11Swapchain)_swapchain).RenderTargetView;
        ((D3D11CommandBuffer)_commandBuffer).DepthStencilView = ((D3D11Texture)_depthTexture).DepthStencilView;

        _meshRenderer = new(Device, _commandBuffer, _resources);

        _window.FramebufferResize += newSize =>
        {
            if (newSize.X <= 0 || newSize.Y <= 0)
                return;
            CreateSwapchain(true);
        };

        void CreateSwapchain(bool updateViews)
        {
            _swapchain?.Dispose();
            _depthTexture?.Dispose();

            _swapchain = Device.CreateSwapchain(new SwapchainDescription
            {
                WindowHandle = _window.Native!.Win32!.Value.Hwnd,
                Width = (uint)_window.Size.X,
                Height = (uint)_window.Size.Y,
                Format = TextureFormat.R8G8B8A8Unorm,
                BufferCount = 2
            });

            _depthTexture = Device.CreateTexture(new TextureDescription
            {
                Width = (uint)_window.Size.X,
                Height = (uint)_window.Size.Y,
                Depth = 1,
                MipLevels = 1,
                ArrayLayers = 1,
                Format = TextureFormat.D32Float,
                Usage = TextureUsage.DepthStencil,
                Type = TextureType.Texture2D,
                Samples = SampleCount.X1
            });

            if (updateViews)
            {
                ((D3D11CommandBuffer)_commandBuffer).RenderTargetView = ((D3D11Swapchain)_swapchain).RenderTargetView;
                ((D3D11CommandBuffer)_commandBuffer).DepthStencilView = ((D3D11Texture)_depthTexture).DepthStencilView;
            }
        }
    }

    private void InitScenePanning()
    {
        var mouse = Input.Mice.Count > 0 ? Input.Mice[0] : null;

        if (mouse is null)
            return;

        _lastMousePosition = mouse.Position;
        mouse.MouseMove += Mouse_MouseMove;
        mouse.Scroll += Mouse_Scroll; ;
    }

    private void Mouse_Scroll(IMouse sender, ScrollWheel wheel)
    {
        float zoom = MathF.Exp(-wheel.Y * ZoomSensitivity * 100f);
        _cameraDistance = Math.Clamp(_cameraDistance * zoom, MinCameraDistance, MaxCameraDistance);
    }

    private void Mouse_MouseMove(IMouse sender, Vector2 point)
    {
        if (!_mouseInitialized)
        {
            _lastMousePosition = point;
            _mouseInitialized = true;
            return;
        }

        Vector2 delta = point - _lastMousePosition;
        _lastMousePosition = point;

        if (!sender.IsButtonPressed(MouseButton.Left))
            return;

        bool ctrlPressed = Input.Keyboards.Any(keyboard =>
            keyboard.IsKeyPressed(Key.ControlLeft) ||
            keyboard.IsKeyPressed(Key.ControlRight));

        if (ctrlPressed)
        {
            float sensitivity = _cameraDistance * 0.002f;

            var right = Vector3.Normalize(Vector3.Cross(GetCameraDirection(), Vector3.UnitY));

            var up = Vector3.Normalize(Vector3.Cross(right, GetCameraDirection()));

            _cameraTarget += right * (-delta.X * sensitivity);
            _cameraTarget += up * (delta.Y * sensitivity);

            return;
        }

        _yaw -= delta.X * 0.01f;
        _pitch -= delta.Y * 0.01f;

        _pitch = Math.Clamp(_pitch, -MathF.PI * 0.49f, MathF.PI * 0.49f);
    }

    private Vector3 GetCameraDirection()
    {
        float cosPitch = MathF.Cos(_pitch);

        return Vector3.Normalize(new Vector3(
            MathF.Sin(_yaw) * cosPitch,
            MathF.Sin(_pitch),
            MathF.Cos(_yaw) * cosPitch));
    }

    private Matrix4x4 GetViewMatrix()
    {
        Vector3 direction = GetCameraDirection();
        Vector3 cameraPosition = _cameraTarget + direction * _cameraDistance;
        return Matrix4x4.CreateLookAt(cameraPosition, _cameraTarget, Vector3.UnitY);
    }

    public void Dispose()
    {
        _meshRenderer?.Dispose();
        _resources?.Dispose();

        _depthTexture?.Dispose();
        _swapchain?.Dispose();

        _commandBuffer?.Dispose();
        _queue?.Dispose();

        Device?.Dispose();
        Input?.Dispose();
    }
}
