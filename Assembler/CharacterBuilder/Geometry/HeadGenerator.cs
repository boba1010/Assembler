using System.Numerics;
using Assembler.CharacterBuilder.CharacterDefinitions;
using Assembler.Common;

namespace Assembler.CharacterBuilder.Geometry;

public static class HeadGenerator
{
    private const int Segments = 32;

    private readonly record struct HeadRing(float Y, float Width, float Depth, float ZOffset, float FrontFlatness);

    public static MeshData Generate(HeadDefinition definition, int headBoneIndex)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentOutOfRangeException.ThrowIfNegative(headBoneIndex);

        if (definition.Height <= 0 ||
            definition.Width <= 0 ||
            definition.Depth <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(definition), "Head dimensions must be positive.");
        }

        float halfHeight = definition.Height * 0.5f;
        float halfWidth = definition.Width * 0.5f;
        float halfDepth = definition.Depth * 0.5f;

        // Y spans -0.98f to +0.99f so bottomCenter (-1.0f) closes smoothly without a spike.
        // Assuming +Z is the front of the face and -Z is the back of the skull.
        HeadRing[] rings =
        [
            new(-0.98f, definition.ChinWidth * 0.14f, 0.12f,  0.22f, 0.20f), // Chin tip (narrow & forward)
            new(-0.86f, definition.ChinWidth * 0.55f, 0.42f,  0.14f, 0.35f), // Under-chin / lower jaw
            new(-0.68f, definition.JawWidth * 0.80f,  0.68f,  0.05f, 0.45f), // Mid jawline
            new(-0.44f, definition.JawWidth,          0.86f, -0.02f, 0.50f), // Jaw angle (below ears)
            new(-0.18f, definition.CheekWidth,        0.96f, -0.05f, 0.55f), // Soft anime cheeks (widest)
            new( 0.08f, definition.CheekWidth * 0.98f,1.00f, -0.06f, 0.60f), // Eye line (flat front plane)
            new( 0.34f, definition.ForeheadWidth,     0.98f, -0.06f, 0.45f), // Brow / lower forehead
            new( 0.58f, definition.ForeheadWidth * 0.92f, 0.94f, -0.05f, 0.25f), // Upper forehead
            new( 0.78f, 0.76f,                        0.80f, -0.04f, 0.05f), // Upper cranium
            new( 0.92f, 0.48f,                        0.52f, -0.02f, 0.00f), // Top cranium
            new( 0.99f, 0.16f,                        0.18f, -0.01f, 0.00f)  // Crown cap ring
        ];

        var positions = new List<Vector3>();
        var indices = new List<uint>();

        // Bottom cap center aligned with the chin's Z offset.
        uint bottomCenter = (uint)positions.Count;
        positions.Add(new Vector3(0, -halfHeight, 0.22f * halfDepth));

        // Generate horizontal rings.
        foreach (HeadRing ring in rings)
        {
            float y = ring.Y * halfHeight;
            float radiusX = ring.Width * halfWidth;
            float radiusZ = ring.Depth * halfDepth;
            float zCenter = ring.ZOffset * halfDepth;

            for (int i = 0; i < Segments; i++)
            {
                float angle = i * (MathF.Tau / Segments);

                float cos = MathF.Cos(angle);
                float sin = MathF.Sin(angle);

                // Flatten the front face (+Z) so it forms an anime face plane instead of a round cylinder.
                if (sin > 0f && ring.FrontFlatness > 0f)
                {
                    sin = MathF.Pow(sin, 1f - (ring.FrontFlatness * 0.45f));
                }

                float x = cos * radiusX;
                float z = (sin * radiusZ) + zCenter;

                positions.Add(new Vector3(x, y, z));
            }
        }

        // Top cap center.
        uint topCenter = (uint)positions.Count;
        positions.Add(new Vector3(0, halfHeight, -0.01f * halfDepth));

        // Bottom cap (CCW outward-facing).
        uint firstRing = 1;
        for (int i = 0; i < Segments; i++)
        {
            uint current = firstRing + (uint)i;
            uint next = firstRing + (uint)((i + 1) % Segments);

            indices.Add(bottomCenter);
            indices.Add(next);
            indices.Add(current);
        }

        // Connect consecutive rings.
        for (int ring = 0; ring < rings.Length - 1; ring++)
        {
            uint lowerStart = 1u + (uint)(ring * Segments);
            uint upperStart = lowerStart + Segments;

            for (int i = 0; i < Segments; i++)
            {
                uint next = (uint)((i + 1) % Segments);

                uint lowerCurrent = lowerStart + (uint)i;
                uint lowerNext = lowerStart + next;

                uint upperCurrent = upperStart + (uint)i;
                uint upperNext = upperStart + next;

                indices.Add(lowerCurrent);
                indices.Add(upperCurrent);
                indices.Add(upperNext);

                indices.Add(lowerCurrent);
                indices.Add(upperNext);
                indices.Add(lowerNext);
            }
        }

        // Top cap (CCW outward-facing).
        uint lastRing = 1u + (uint)((rings.Length - 1) * Segments);
        for (int i = 0; i < Segments; i++)
        {
            uint current = lastRing + (uint)i;
            uint next = lastRing + (uint)((i + 1) % Segments);

            indices.Add(current);
            indices.Add(topCenter);
            indices.Add(next);
        }

        // Smooth area-weighted vertex normals.
        var normals = new Vector3[positions.Count];
        for (int i = 0; i < indices.Count; i += 3)
        {
            int a = (int)indices[i];
            int b = (int)indices[i + 1];
            int c = (int)indices[i + 2];

            Vector3 edgeA = positions[b] - positions[a];
            Vector3 edgeB = positions[c] - positions[a];
            Vector3 normal = Vector3.Cross(edgeA, edgeB);

            normals[a] += normal;
            normals[b] += normal;
            normals[c] += normal;
        }

        var vertices = new float[positions.Count * 3];
        var normalData = new float[positions.Count * 3];
        var boneIndices = new uint[positions.Count * 4];
        var boneWeights = new float[positions.Count * 4];

        for (int i = 0; i < positions.Count; i++)
        {
            Vector3 position = positions[i];

            int vertexOffset = i * 3;
            int boneOffset = i * 4;

            vertices[vertexOffset] = position.X;
            vertices[vertexOffset + 1] = position.Y;
            vertices[vertexOffset + 2] = position.Z;

            Vector3 normal = normals[i].LengthSquared() > 1e-8f
                ? Vector3.Normalize(normals[i])
                : Vector3.UnitY;

            normalData[vertexOffset] = normal.X;
            normalData[vertexOffset + 1] = normal.Y;
            normalData[vertexOffset + 2] = normal.Z;

            boneIndices[boneOffset] = (uint)headBoneIndex;
            boneWeights[boneOffset] = 1f;
        }

        return new MeshData(vertices, [.. indices])
        {
            Normals = normalData,
            BoneIndices = boneIndices,
            BoneWeights = boneWeights
        };
    }
}