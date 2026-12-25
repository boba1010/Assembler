using Assembler.Common;

namespace Assembler.CharacterBuilder;

public sealed class Character
{
    public required CharacterSkeleton Skeleton { get; init; }
    public required CharacterBoneMap BoneMap { get; init; }

    public required MeshData Head { get; init; }
    public required MeshData Neck { get; init; }
    public required MeshData Torso { get; init; }
    public required MeshData LeftArm { get; init; }
    public required MeshData RightArm { get; init; }
    public required MeshData LeftLeg { get; init; }
    public required MeshData RightLeg { get; init; }

    public MeshData CombineBodyMesh()
    {
        MeshData[] parts = [Head, Neck, Torso, LeftArm, RightArm, LeftLeg, RightLeg];

        int totalVertFloats = 0;
        int totalBoneFloats = 0;
        int totalIndices = 0;

        foreach (MeshData part in parts)
        {
            totalVertFloats += part.Vertices.Length;
            totalBoneFloats += (part.Vertices.Length / 3) * 4;
            totalIndices += part.Indices.Length;
        }

        var vertices = new float[totalVertFloats];
        var normals = new float[totalVertFloats];
        var boneIndices = new uint[totalBoneFloats];
        var boneWeights = new float[totalBoneFloats];
        var indices = new uint[totalIndices];

        int vCursor = 0;
        int bCursor = 0;
        int iCursor = 0;
        uint vertexOffset = 0;

        foreach (MeshData part in parts)
        {
            part.Vertices.CopyTo(vertices, vCursor);
            part.Normals?.CopyTo(normals, vCursor);
            part.BoneIndices?.CopyTo(boneIndices, bCursor);
            part.BoneWeights?.CopyTo(boneWeights, bCursor);

            for (int i = 0; i < part.Indices.Length; i++)
            {
                indices[iCursor + i] = part.Indices[i] + vertexOffset;
            }

            uint partVertexCount = (uint)(part.Vertices.Length / 3);
            vertexOffset += partVertexCount;
            vCursor += part.Vertices.Length;
            bCursor += (int)(partVertexCount * 4);
            iCursor += part.Indices.Length;
        }

        return new MeshData(vertices, indices)
        {
            Normals = normals,
            BoneIndices = boneIndices,
            BoneWeights = boneWeights
        };
    }
}