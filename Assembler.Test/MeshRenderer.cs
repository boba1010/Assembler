using Assembler.Common;
using System.Numerics;
using System.Runtime.InteropServices;
using Vulcan;
using Vulcan.Graphics;

namespace Assembler.Test;

public sealed class MeshRenderer(IGraphicsDevice device, ICommandBuffer commandBuffer, RenderResources resources) : IDisposable
{
    private readonly Dictionary<MeshData, GPUMesh> _gpuMeshes = [];

    public void Draw(MeshData mesh, Matrix4x4 mvp)
    {
        var gpuMesh = GetOrCreateMesh(mesh);

        Span<byte> data = stackalloc byte[64];
        MemoryMarshal.Write(data, in mvp);

        resources.ConstantBuffer.Upload(data);

        commandBuffer.SetVertexBuffer(gpuMesh.VertexBuffer, 12);

        commandBuffer.SetIndexBuffer(gpuMesh.IndexBuffer);
        commandBuffer.SetUniformBuffer(resources.ConstantBuffer);
        commandBuffer.SetSampler(resources.Sampler);

        //if (mesh.Texture is { } texture)
        //{
        //    var material = NativeMaterialsManager.Get(texture);
        //    commandBuffer.SetTexture(material.Atlas.Resource);
        //}

        commandBuffer.DrawIndexed((uint)mesh.Indices.Length);
    }

    private GPUMesh GetOrCreateMesh(MeshData mesh)
    {
        if (_gpuMeshes.TryGetValue(mesh, out var gpuMesh))
            return gpuMesh;

        var vertexData = MemoryMarshal.AsBytes(mesh.Vertices.AsSpan());
        var indexData = MemoryMarshal.AsBytes(mesh.Indices.AsSpan());

        ulong vertexCapacity = GetBufferCapacity((ulong)vertexData.Length);
        ulong indexCapacity = GetBufferCapacity((ulong)indexData.Length);

        var vertexBuffer = CreateVertexBuffer(vertexCapacity);
        var indexBuffer = CreateIndexBuffer(indexCapacity);

        if (!vertexData.IsEmpty)
            vertexBuffer.Upload(vertexData);

        if (!indexData.IsEmpty)
            indexBuffer.Upload(indexData);

        gpuMesh = new GPUMesh(vertexBuffer, indexBuffer, vertexCapacity, indexCapacity);
        _gpuMeshes.Add(mesh, gpuMesh);

        return gpuMesh;
    }

    private static ulong GetBufferCapacity(ulong required)
    {
        ulong capacity = 4096;

        while (capacity < required)
            capacity = checked(capacity * 2);

        return capacity;
    }

    private IBuffer CreateVertexBuffer(ulong size)
    {
        return device.CreateBuffer(new()
        {
            Size = size,
            Usage = BufferUsage.Vertex,
            MemoryUsage = MemoryUsage.Upload
        });
    }

    private IBuffer CreateIndexBuffer(ulong size)
    {
        return device.CreateBuffer(new()
        {
            Size = size,
            Usage = BufferUsage.Index,
            MemoryUsage = MemoryUsage.Upload
        });
    }

    public void Dispose()
    {
        foreach (var gpuMesh in _gpuMeshes.Values)
            gpuMesh.Dispose();

        _gpuMeshes.Clear();
    }

    private sealed class GPUMesh(IBuffer vertexBuffer, IBuffer indexBuffer, ulong vertexCapacity, ulong indexCapacity) : IDisposable
    {
        public IBuffer VertexBuffer { get; private set; } = vertexBuffer;
        public IBuffer IndexBuffer { get; private set; } = indexBuffer;

        public ulong VertexCapacity { get; private set; } = vertexCapacity;
        public ulong IndexCapacity { get; private set; } = indexCapacity;

        public void ResizeVertexBuffer(IBuffer buffer, ulong capacity)
        {
            VertexBuffer.Dispose();

            VertexBuffer = buffer;
            VertexCapacity = capacity;
        }

        public void ResizeIndexBuffer(IBuffer buffer, ulong capacity)
        {
            IndexBuffer.Dispose();

            IndexBuffer = buffer;
            IndexCapacity = capacity;
        }

        public void Dispose()
        {
            VertexBuffer.Dispose();
            IndexBuffer.Dispose();
        }
    }
}
