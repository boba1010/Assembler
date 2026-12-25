using Assembler.Common;
using System.Numerics;
using System.Runtime.InteropServices;
using Vulcan;
using Vulcan.Graphics;

namespace Assembler.Test;

public sealed class MeshRenderer : IDisposable
{
    private const uint VertexStride = 56; // 3 floats Pos + 3 floats Norm + 4 floats BoneIdx + 4 floats BoneWeight

    private readonly IGraphicsDevice _device;
    private readonly ICommandBuffer _commandBuffer;
    private readonly RenderResources _resources;
    private readonly Dictionary<MeshData, GPUMesh> _gpuMeshes = [];

    private readonly Matrix4x4[] _bonePalette = new Matrix4x4[RenderResources.MaxBones];
    private readonly byte[] _constantStaging = new byte[64 + (RenderResources.MaxBones * 64)];

    public MeshRenderer(IGraphicsDevice device, ICommandBuffer commandBuffer, RenderResources resources)
    {
        _device = device;
        _commandBuffer = commandBuffer;
        _resources = resources;

        Array.Fill(_bonePalette, Matrix4x4.Identity);
    }

    public void SetBoneMatrices(ReadOnlySpan<Matrix4x4> matrices)
    {
        int count = Math.Min(matrices.Length, RenderResources.MaxBones);
        matrices[..count].CopyTo(_bonePalette);

        for (int i = count; i < RenderResources.MaxBones; i++)
            _bonePalette[i] = Matrix4x4.Identity;
    }

    public void Draw(MeshData mesh, Matrix4x4 mvp)
    {
        var gpuMesh = GetOrCreateMesh(mesh);

        // Write MVP (bytes 0..64) and BonePalette (bytes 64..4160) into staging buffer
        Span<byte> staging = _constantStaging;
        MemoryMarshal.Write(staging[..64], in mvp);
        MemoryMarshal.AsBytes(_bonePalette.AsSpan()).CopyTo(staging[64..]);

        _resources.ConstantBuffer.Upload(staging);

        _commandBuffer.SetVertexBuffer(gpuMesh.VertexBuffer, VertexStride);
        _commandBuffer.SetIndexBuffer(gpuMesh.IndexBuffer);
        _commandBuffer.SetUniformBuffer(_resources.ConstantBuffer);
        _commandBuffer.SetSampler(_resources.Sampler);

        _commandBuffer.DrawIndexed((uint)mesh.Indices.Length);
    }

    private GPUMesh GetOrCreateMesh(MeshData mesh)
    {
        if (_gpuMeshes.TryGetValue(mesh, out var gpuMesh))
            return gpuMesh;

        int vertexCount = mesh.Vertices.Length / 3;
        var packedVertices = new SkinnedVertex[vertexCount];

        bool hasNormals = mesh.Normals is { Length: > 0 };
        bool hasBones = mesh.BoneIndices is { Length: > 0 } && mesh.BoneWeights is { Length: > 0 };

        for (int i = 0; i < vertexCount; i++)
        {
            int vOff = i * 3;
            int bOff = i * 4;

            Vector3 pos = new(
                mesh.Vertices[vOff],
                mesh.Vertices[vOff + 1],
                mesh.Vertices[vOff + 2]);

            Vector3 normal = hasNormals
                ? new Vector3(mesh.Normals![vOff], mesh.Normals[vOff + 1], mesh.Normals[vOff + 2])
                : Vector3.UnitY;

            Vector4 boneIndices = hasBones
                ? new Vector4(
                    mesh.BoneIndices![bOff],
                    mesh.BoneIndices[bOff + 1],
                    mesh.BoneIndices[bOff + 2],
                    mesh.BoneIndices[bOff + 3])
                : Vector4.Zero;

            Vector4 boneWeights = hasBones
                ? new Vector4(
                    mesh.BoneWeights![bOff],
                    mesh.BoneWeights[bOff + 1],
                    mesh.BoneWeights[bOff + 2],
                    mesh.BoneWeights[bOff + 3])
                : Vector4.Zero;

            packedVertices[i] = new SkinnedVertex(pos, normal, boneIndices, boneWeights);
        }

        var vertexData = MemoryMarshal.AsBytes(packedVertices.AsSpan());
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
        return _device.CreateBuffer(new()
        {
            Size = size,
            Usage = BufferUsage.Vertex,
            MemoryUsage = MemoryUsage.Upload
        });
    }

    private IBuffer CreateIndexBuffer(ulong size)
    {
        return _device.CreateBuffer(new()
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

    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct SkinnedVertex(
        Vector3 Position,
        Vector3 Normal,
        Vector4 BoneIndices,
        Vector4 BoneWeights);

    private sealed class GPUMesh(IBuffer vertexBuffer, IBuffer indexBuffer, ulong vertexCapacity, ulong indexCapacity) : IDisposable
    {
        public IBuffer VertexBuffer { get; private set; } = vertexBuffer;
        public IBuffer IndexBuffer { get; private set; } = indexBuffer;

        public ulong VertexCapacity { get; private set; } = vertexCapacity;
        public ulong IndexCapacity { get; private set; } = indexCapacity;

        public void Dispose()
        {
            VertexBuffer.Dispose();
            IndexBuffer.Dispose();
        }
    }
}