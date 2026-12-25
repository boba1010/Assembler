using System.Numerics;
using Assembler.CharacterBuilder.CharacterDefinitions;
using Assembler.Common;

namespace Assembler.CharacterBuilder.Geometry;

public static class TorsoGenerator
{
    private const int Segments = 40;

    private readonly record struct TorsoRing(
        float T,
        float RadiusX,
        float RadiusZ,
        float ZOffset,
        float SpineWeight,
        float ChestWeight,
        float NeckWeight);

    public static MeshData Generate(
        TorsoDefinition definition,
        NeckDefinition neckDefinition,
        HeadDefinition headDefinition,
        int spineBoneIndex,
        int chestBoneIndex,
        int neckBoneIndex)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(neckDefinition);
        ArgumentNullException.ThrowIfNull(headDefinition);
        ArgumentOutOfRangeException.ThrowIfNegative(spineBoneIndex);
        ArgumentOutOfRangeException.ThrowIfNegative(chestBoneIndex);
        ArgumentOutOfRangeException.ThrowIfNegative(neckBoneIndex);

        if (definition.Length <= 0 ||
            definition.ShoulderWidth <= 0 ||
            definition.ChestWidth <= 0 ||
            definition.WaistWidth <= 0 ||
            definition.HipWidth <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(definition), "Torso dimensions must be positive.");
        }

        // Exact world-space anchor matching the bottom ring of NeckGenerator.
        float neckTopY = -headDefinition.Height * 0.26f;
        float neckTopZ = -headDefinition.Depth * 0.16f;

        float topY = neckTopY - neckDefinition.Length;
        float topZ = neckTopZ - neckDefinition.ForwardLean;
        float bottomY = topY - definition.Length;

        float neckCollarX = neckDefinition.BottomRadius * 1.08f;
        float neckCollarZ = neckCollarX * neckDefinition.DepthRatio;

        float chestZ = definition.ChestWidth * definition.ChestDepthRatio;
        float waistZ = definition.WaistWidth * definition.WaistDepthRatio;
        float hipZ = definition.HipWidth * definition.HipDepthRatio;

        // T = 0.0 (hip/pelvis base) up to T = 1.0 (neck collar seam)
        TorsoRing[] rings =
        [
            new(0.00f, definition.HipWidth * 0.98f, hipZ * 0.94f, definition.HipBackOffset * 0.95f,   1.00f, 0.00f, 0.00f), // Flush pelvis base
            new(0.07f, definition.HipWidth * 1.00f, hipZ * 0.98f, definition.HipBackOffset, 0.98f, 0.02f, 0.00f), // Lower hip curve
            new(0.15f, definition.HipWidth * 0.99f, hipZ, definition.HipBackOffset, 0.95f, 0.05f, 0.00f), // Hip widest point
            new(0.28f, float.Lerp(definition.HipWidth, definition.WaistWidth, 0.65f), float.Lerp(hipZ, waistZ, 0.65f), definition.HipBackOffset * 0.4f, 0.80f, 0.20f, 0.00f), // Lower abdomen
            new(0.44f, definition.WaistWidth,         waistZ,         0.002f,                            0.55f, 0.45f, 0.00f), // Narrow anime waist
            new(0.62f, definition.ChestWidth * 0.95f, chestZ * 0.95f, definition.ChestForwardOffset,     0.20f, 0.80f, 0.00f), // Lower ribcage
            new(0.76f, definition.ChestWidth,         chestZ,         definition.ChestForwardOffset,     0.05f, 0.95f, 0.00f), // Upper chest / pectorals
            new(0.86f, definition.ShoulderWidth,      chestZ * 0.88f, definition.ChestForwardOffset * 0.6f, 0.00f, 0.90f, 0.10f), // Deltoid / shoulder line
            new(0.92f, definition.ShoulderWidth * 0.88f, chestZ * 0.78f, 0.002f,                         0.00f, 0.70f, 0.30f), // Outer trapezius slope
            new(0.97f, float.Lerp(neckCollarX, definition.ShoulderWidth, 0.35f),
                       float.Lerp(neckCollarZ, chestZ * 0.72f, 0.35f),
                       0.00f,                                                                        0.00f, 0.35f, 0.65f), // Inner clavicle / trap
            new(1.00f, neckCollarX,                   neckCollarZ,    0.00f,                             0.00f, 0.00f, 1.00f)  // Exact neck base seam
        ];

        var positions = new List<Vector3>();
        var ringWeights = new List<(float Spine, float Chest, float Neck)>();
        var indices = new List<uint>();

        // Bottom pelvis cap center
        uint bottomCenter = (uint)positions.Count;
        positions.Add(new Vector3(0f, bottomY, topZ + definition.HipBackOffset));
        ringWeights.Add((1f, 0f, 0f));

        // Generate horizontal rings
        foreach (TorsoRing ring in rings)
        {
            // Adjust Y curve near the top so ShoulderDrop shapes the trapezius slope cleanly
            float y = float.Lerp(bottomY, topY, ring.T);
            if (ring.T is > 0.80f and < 1.00f)
            {
                float shoulderFactor = 1f - MathF.Abs((ring.T - 0.88f) / 0.12f);
                y -= MathF.Max(0f, shoulderFactor) * (definition.ShoulderDrop * 0.35f);
            }

            float zCenter = topZ + ring.ZOffset;

            float verticalDist = (ring.T - definition.BustHeightT) / 0.14f;
            float verticalProfile = MathF.Exp(-verticalDist * verticalDist);

            for (int i = 0; i < Segments; i++)
            {
                float angle = i * (MathF.Tau / Segments);
                float cos = MathF.Cos(angle);
                float sin = MathF.Sin(angle);

                // Slightly flatten the front chest/abs and back spine planes (superellipse)
                // while keeping the left/right shoulders and ribs rounded.
                float shapedSin = MathF.Sign(sin) * MathF.Pow(MathF.Abs(sin), 0.88f);

                float x = cos * ring.RadiusX;
                float z = (shapedSin * ring.RadiusZ) + zCenter;

                // Apply smooth bilateral chest/bust projection on the front (+Z) face
                if (sin > 0f && definition.BustVolume > 0f && verticalProfile > 0.001f)
                {
                    float lobeOffset = (MathF.Abs(cos) - 0.42f) / 0.36f;
                    float horizontalProfile = MathF.Exp(-lobeOffset * lobeOffset);

                    z += definition.BustVolume * verticalProfile * horizontalProfile * sin;
                }

                positions.Add(new Vector3(x, y, z));
                ringWeights.Add((ring.SpineWeight, ring.ChestWeight, ring.NeckWeight));
            }
        }

        // Top cap center (closes the top inside the neck seam so there's no hollow interior)
        uint topCenter = (uint)positions.Count;
        positions.Add(new Vector3(0f, topY, topZ));
        ringWeights.Add((0f, 0f, 1f));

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

        // Top cap (CCW outward-facing)
        uint lastRing = 1u + (uint)((rings.Length - 1) * Segments);
        for (int i = 0; i < Segments; i++)
        {
            uint current = lastRing + (uint)i;
            uint next = lastRing + (uint)((i + 1) % Segments);

            indices.Add(current);
            indices.Add(topCenter);
            indices.Add(next);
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

            var (spineW, chestW, neckW) = ringWeights[i];

            boneIndices[bOff] = (uint)spineBoneIndex;
            boneIndices[bOff + 1] = (uint)chestBoneIndex;
            boneIndices[bOff + 2] = (uint)neckBoneIndex;

            boneWeights[bOff] = spineW;
            boneWeights[bOff + 1] = chestW;
            boneWeights[bOff + 2] = neckW;
        }

        return new MeshData(vertices, [.. indices])
        {
            Normals = normalData,
            BoneIndices = boneIndices,
            BoneWeights = boneWeights
        };
    }
}