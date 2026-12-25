using System.Numerics;
using Assembler.CharacterBuilder.CharacterDefinitions;
using Assembler.Common;

namespace Assembler.CharacterBuilder.Geometry;

public static class NeckGenerator
{
    private const int Segments = 24;

    // T = 0 (base/collar) to 1 (tucked into skull), RadiusScale = subtle anatomical curve
    private readonly record struct NeckRing(float T, float RadiusScale, float HeadWeight);

    public static MeshData Generate(
        NeckDefinition definition,
        HeadDefinition headDefinition,
        int neckBoneIndex,
        int headBoneIndex)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(headDefinition);
        ArgumentOutOfRangeException.ThrowIfNegative(neckBoneIndex);
        ArgumentOutOfRangeException.ThrowIfNegative(headBoneIndex);

        if (definition.Length <= 0 ||
            definition.TopRadius <= 0 ||
            definition.BottomRadius <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(definition), "Neck dimensions must be positive.");
        }

        // Anchor the top of the neck inside the rear-underside of the head mesh
        // so head rotation never creates a gap behind the jaw.
        float topY = -headDefinition.Height * 0.26f;
        float topZ = -headDefinition.Depth * 0.16f;

        float bottomY = topY - definition.Length;
        float bottomZ = topZ - definition.ForwardLean;

        NeckRing[] rings =
        [
            new(0.00f, 1.08f, 0.00f), // Collar flare at base
            new(0.18f, 1.00f, 0.05f), // Lower neck
            new(0.45f, 0.94f, 0.25f), // Mid-neck subtle taper (sternocleidomastoid curve)
            new(0.72f, 0.96f, 0.65f), // Upper neck under jawline
            new(0.90f, 1.00f, 0.90f), // Entering skull base
            new(1.00f, 0.95f, 1.00f)  // Anchored inside cranium
        ];

        var positions = new List<Vector3>();
        var weights = new List<float>();
        var indices = new List<uint>();

        // Bottom cap center
        uint bottomCenter = (uint)positions.Count;
        positions.Add(new Vector3(0f, bottomY, bottomZ));
        weights.Add(0f);

        // Generate horizontal rings
        foreach (NeckRing ring in rings)
        {
            float baseRadius = float.Lerp(definition.BottomRadius, definition.TopRadius, ring.T) * ring.RadiusScale;
            float radiusX = baseRadius;
            float radiusZ = baseRadius * definition.DepthRatio;

            float y = float.Lerp(bottomY, topY, ring.T);
            float zCenter = float.Lerp(bottomZ, topZ, ring.T);

            for (int i = 0; i < Segments; i++)
            {
                float angle = i * (MathF.Tau / Segments);
                float x = MathF.Cos(angle) * radiusX;
                float z = (MathF.Sin(angle) * radiusZ) + zCenter;

                positions.Add(new Vector3(x, y, z));
                weights.Add(ring.HeadWeight);
            }
        }

        // Bottom cap (CCW outward-facing when viewed from below)
        uint firstRing = 1;
        for (int i = 0; i < Segments; i++)
        {
            uint current = firstRing + (uint)i;
            uint next = firstRing + (uint)((i + 1) % Segments);

            indices.Add(bottomCenter);
            indices.Add(next);
            indices.Add(current);
        }

        // Connect consecutive rings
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

        // Smooth area-weighted normals
        var normals = new Vector3[positions.Count];
        for (int i = 0; i < indices.Count; i += 3)
        {
            int a = (int)indices[i];
            int b = (int)indices[i + 1];
            int c = (int)indices[i + 2];

            Vector3 normal = Vector3.Cross(positions[b] - positions[a], positions[c] - positions[a]);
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
            int vOff = i * 3;
            int bOff = i * 4;

            vertices[vOff] = positions[i].X;
            vertices[vOff + 1] = positions[i].Y;
            vertices[vOff + 2] = positions[i].Z;

            Vector3 n = normals[i].LengthSquared() > 1e-8f
                ? Vector3.Normalize(normals[i])
                : Vector3.UnitY;

            normalData[vOff] = n.X;
            normalData[vOff + 1] = n.Y;
            normalData[vOff + 2] = n.Z;

            float headW = weights[i];
            float neckW = 1f - headW;

            boneIndices[bOff] = (uint)neckBoneIndex;
            boneIndices[bOff + 1] = (uint)headBoneIndex;

            boneWeights[bOff] = neckW;
            boneWeights[bOff + 1] = headW;
        }

        return new MeshData(vertices, [.. indices])
        {
            Normals = normalData,
            BoneIndices = boneIndices,
            BoneWeights = boneWeights
        };
    }
}