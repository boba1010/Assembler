namespace Assembler.Common;

public sealed class MeshData(float[] vertices, uint[] indices)
{
    public float[] Vertices { get; init; } = vertices;
    public uint[] Indices { get; init; } = indices;

    // Three floats per vertex.
    public float[] Normals { get; init; } = [];

    // Four bone indices per vertex.
    public uint[] BoneIndices { get; init; } = [];

    // Four bone weights per vertex.
    public float[] BoneWeights { get; init; } = [];

    public int VertexCount => Vertices.Length / 3;

    public bool HasSkinning =>
        BoneIndices.Length == VertexCount * 4 &&
        BoneWeights.Length == VertexCount * 4;
}