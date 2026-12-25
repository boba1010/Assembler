using System.Numerics;
using Assembler.Common;

namespace Assembler.CharacterBuilder;

public static class MeshSkinning
{
    /// <summary>
    /// Zero-allocation CPU skinning into pre-allocated destination spans.
    /// Ideal for per-frame updates without triggering garbage collection.
    /// </summary>
    public static void ApplySkinning(
        MeshData bindMesh,
        ReadOnlySpan<Matrix4x4> skinningMatrices,
        Span<float> destinationVertices,
        Span<float> destinationNormals = default)
    {
        ArgumentNullException.ThrowIfNull(bindMesh);

        if (bindMesh.BoneIndices is null || bindMesh.BoneWeights is null)
            throw new InvalidOperationException("MeshData does not contain bone skinning data.");

        ReadOnlySpan<float> srcVerts = bindMesh.Vertices;
        ReadOnlySpan<float> srcNormals = bindMesh.Normals;
        ReadOnlySpan<uint> boneIndices = bindMesh.BoneIndices;
        ReadOnlySpan<float> boneWeights = bindMesh.BoneWeights;

        if (destinationVertices.Length < srcVerts.Length)
            throw new ArgumentException("Destination vertex span is too small.", nameof(destinationVertices));

        bool writeNormals = !destinationNormals.IsEmpty && !srcNormals.IsEmpty;
        if (writeNormals && destinationNormals.Length < srcNormals.Length)
            throw new ArgumentException("Destination normal span is too small.", nameof(destinationNormals));

        int vertexCount = srcVerts.Length / 3;

        for (int i = 0; i < vertexCount; i++)
        {
            int vOff = i * 3;
            int bOff = i * 4;

            Vector3 pos = new(srcVerts[vOff], srcVerts[vOff + 1], srcVerts[vOff + 2]);
            Vector3 normal = writeNormals
                ? new Vector3(srcNormals[vOff], srcNormals[vOff + 1], srcNormals[vOff + 2])
                : Vector3.UnitY;

            Vector3 finalPos = Vector3.Zero;
            Vector3 finalNormal = Vector3.Zero;

            for (int j = 0; j < 4; j++)
            {
                float weight = boneWeights[bOff + j];
                if (weight <= 0f)
                    continue;

                Matrix4x4 mat = skinningMatrices[(int)boneIndices[bOff + j]];
                finalPos += Vector3.Transform(pos, mat) * weight;

                if (writeNormals)
                    finalNormal += Vector3.TransformNormal(normal, mat) * weight;
            }

            destinationVertices[vOff] = finalPos.X;
            destinationVertices[vOff + 1] = finalPos.Y;
            destinationVertices[vOff + 2] = finalPos.Z;

            if (writeNormals)
            {
                finalNormal = finalNormal.LengthSquared() > 1e-8f
                    ? Vector3.Normalize(finalNormal)
                    : Vector3.UnitY;

                destinationNormals[vOff] = finalNormal.X;
                destinationNormals[vOff + 1] = finalNormal.Y;
                destinationNormals[vOff + 2] = finalNormal.Z;
            }
        }
    }

    /// <summary>
    /// Convenience helper for one-off baked poses (allocates a new MeshData).
    /// </summary>
    public static MeshData BakePose(MeshData bindMesh, ReadOnlySpan<Matrix4x4> skinningMatrices)
    {
        ArgumentNullException.ThrowIfNull(bindMesh);

        var vertices = new float[bindMesh.Vertices.Length];
        float[]? normals = bindMesh.Normals is not null ? new float[bindMesh.Normals.Length] : null;

        ApplySkinning(bindMesh, skinningMatrices, vertices, normals);

        return new MeshData(vertices, bindMesh.Indices)
        {
            Normals = normals!,
            BoneIndices = bindMesh.BoneIndices,
            BoneWeights = bindMesh.BoneWeights
        };
    }
}