using System.Numerics;
using Assembler.CharacterBuilder.CharacterDefinitions;
using Assembler.Common;

namespace Assembler.CharacterBuilder.Geometry;

public static class LegGenerator
{
    private const int Segments = 28;

    private readonly record struct LegStation(
        Vector3 Center,
        float RadiusX,      // Lateral width (side-to-side)
        float RadiusZ,      // Sagittal depth (front-to-back)
        float SpineWeight,
        float ThighWeight,
        float ShinWeight,
        float FootWeight,
        bool IsFoot = false);

    public static MeshData Generate(
        LegDefinition definition,
        TorsoDefinition torsoDefinition,
        NeckDefinition neckDefinition,
        HeadDefinition headDefinition,
        LegSide side,
        int spineBoneIndex,
        int thighBoneIndex,
        int shinBoneIndex,
        int footBoneIndex)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(torsoDefinition);
        ArgumentNullException.ThrowIfNull(neckDefinition);
        ArgumentNullException.ThrowIfNull(headDefinition);

        ArgumentOutOfRangeException.ThrowIfNegative(spineBoneIndex);
        ArgumentOutOfRangeException.ThrowIfNegative(thighBoneIndex);
        ArgumentOutOfRangeException.ThrowIfNegative(shinBoneIndex);
        ArgumentOutOfRangeException.ThrowIfNegative(footBoneIndex);

        if (definition.ThighLength <= 0 ||
            definition.ShinLength <= 0 ||
            definition.FootLength <= 0 ||
            definition.AnkleHeight <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(definition), "Leg dimensions must be positive.");
        }

        float signX = side == LegSide.Left ? 1f : -1f;

        // Match exact pelvis bottom coordinates from TorsoGenerator
        float neckTopY = -headDefinition.Height * 0.26f;
        float neckTopZ = -headDefinition.Depth * 0.16f;
        float torsoTopY = neckTopY - neckDefinition.Length;
        float torsoTopZ = neckTopZ - neckDefinition.ForwardLean;
        float torsoBottomY = torsoTopY - torsoDefinition.Length;
        float pelvisZ = torsoTopZ + torsoDefinition.HipBackOffset;

        float hipX = signX * torsoDefinition.HipWidth * (definition.HipOffsetRatio * 0.88f);

        // Embed thigh root deeper inside the pelvis so the top cap never pokes out through the hip walls
        Vector3 rootPos = new(hipX * 0.75f, torsoBottomY + 0.035f, pelvisZ);
        Vector3 hipPos = new(hipX, torsoBottomY + 0.005f, pelvisZ);

        float sinStance = MathF.Sin(definition.StanceAngleRadians);
        float cosStance = MathF.Cos(definition.StanceAngleRadians);

        // Thigh descends slightly outward (stance) and subtly forward at the knee
        Vector3 thighDir = Vector3.Normalize(new Vector3(signX * sinStance, -cosStance, 0.025f));
        Vector3 kneePos = hipPos + (thighDir * definition.ThighLength);

        // Shin descends vertically with a subtle natural backward ankle alignment
        Vector3 shinDir = Vector3.Normalize(new Vector3(signX * sinStance * 0.45f, -1f, -0.035f));
        Vector3 anklePos = kneePos + (shinDir * definition.ShinLength);

        // Foot stations (heel at -Z, ball & toe extending forward along +Z, flat sole at groundY)
        float groundY = anklePos.Y - definition.AnkleHeight;
        float soleMidY = groundY + (definition.FootHeight * 0.55f);

        float heelLength = definition.FootLength * 0.26f;
        float foreFootLength = definition.FootLength * 0.74f;

        // Slight natural outward toe-out (~5 degrees)
        float toeOutX = signX * 0.085f;
        Vector3 footForward = Vector3.Normalize(new Vector3(toeOutX, 0f, 1f));

        Vector3 heelPos = new Vector3(anklePos.X, groundY + (definition.FootHeight * 0.65f), anklePos.Z) - (footForward * heelLength);
        Vector3 midFootPos = new Vector3(anklePos.X, soleMidY + 0.004f, anklePos.Z) + (footForward * (foreFootLength * 0.32f));
        Vector3 ballPos = new Vector3(anklePos.X, groundY + (definition.FootHeight * 0.45f), anklePos.Z) + (footForward * (foreFootLength * 0.70f));
        Vector3 toePos = new Vector3(anklePos.X, groundY + (definition.FootHeight * 0.30f), anklePos.Z) + (footForward * foreFootLength);

        LegStation[] stations =
        [
            new(rootPos,                                        definition.UpperThighRadius * 0.45f, definition.UpperThighRadius * 0.50f, 0.75f, 0.25f, 0.00f, 0.00f),
            new(hipPos,                                         definition.UpperThighRadius * 0.78f, definition.UpperThighRadius * 0.84f, 0.35f, 0.65f, 0.00f, 0.00f),
            new(Vector3.Lerp(hipPos, kneePos, 0.16f),           definition.UpperThighRadius * 0.96f, definition.UpperThighRadius * 1.02f, 0.10f, 0.90f, 0.00f, 0.00f),
            new(Vector3.Lerp(hipPos, kneePos, 0.34f),           definition.UpperThighRadius,         definition.UpperThighRadius * 1.05f, 0.00f, 0.98f, 0.02f, 0.00f),
            new(Vector3.Lerp(hipPos, kneePos, 0.60f),           definition.MidThighRadius,           definition.MidThighRadius * 1.04f,   0.00f, 0.98f, 0.02f, 0.00f),
            new(Vector3.Lerp(hipPos, kneePos, 0.85f),           definition.KneeRadius * 1.08f,       definition.KneeRadius * 1.10f,       0.00f, 0.75f, 0.25f, 0.00f),
            new(kneePos,                                        definition.KneeRadius,               definition.KneeRadius * 1.05f,       0.00f, 0.50f, 0.50f, 0.00f),
            // Calf curve (widest around 30% down the shin, shifted slightly back -Z)
            new(Vector3.Lerp(kneePos, anklePos, 0.16f),         definition.CalfRadius * 0.96f,       definition.CalfRadius * 1.02f,       0.00f, 0.15f, 0.85f, 0.00f),
            new(Vector3.Lerp(kneePos, anklePos, 0.34f) + new Vector3(0f, 0f, -0.006f),
                                                                definition.CalfRadius,               definition.CalfRadius * 1.12f,       0.00f, 0.00f, 0.98f, 0.02f),
            new(Vector3.Lerp(kneePos, anklePos, 0.68f),         definition.AnkleRadius * 1.18f,      definition.AnkleRadius * 1.24f,      0.00f, 0.00f, 0.92f, 0.08f),
            new(anklePos,                                       definition.AnkleRadius,              definition.AnkleRadius * 1.10f,      0.00f, 0.00f, 0.55f, 0.45f),
            // Foot sweep: Heel -> Instep/Midfoot -> Ball -> Toe
            new(heelPos,                                        definition.FootWidth * 0.82f,        definition.FootHeight * 0.72f,       0.00f, 0.00f, 0.10f, 0.90f, IsFoot: true),
            new(midFootPos,                                     definition.FootWidth * 0.94f,        definition.FootHeight * 0.85f,       0.00f, 0.00f, 0.05f, 0.95f, IsFoot: true),
            new(ballPos,                                        definition.FootWidth,                definition.FootHeight * 0.58f,       0.00f, 0.00f, 0.00f, 1.00f, IsFoot: true),
            new(toePos,                                         definition.FootWidth * 0.62f,        definition.FootHeight * 0.36f,       0.00f, 0.00f, 0.00f, 1.00f, IsFoot: true)
        ];

        // Compute tangents along the leg-to-foot spline
        var tangents = new Vector3[stations.Length];
        for (int s = 0; s < stations.Length; s++)
        {
            Vector3 dir = s == 0
                ? stations[1].Center - stations[0].Center
                : s == stations.Length - 1
                    ? stations[s].Center - stations[s - 1].Center
                    : stations[s + 1].Center - stations[s - 1].Center;

            tangents[s] = Vector3.Normalize(dir);
        }

        // Initial frame: normal points +X (lateral width), binormal points +Z (sagittal depth)
        Vector3 lateralRef = Vector3.UnitX;
        Vector3 binormal = Vector3.Normalize(Vector3.Cross(tangents[0], lateralRef));
        Vector3 normal = Vector3.Normalize(Vector3.Cross(binormal, tangents[0]));

        var positions = new List<Vector3>();
        var stationWeights = new List<(float Spine, float Thigh, float Shin, float Foot)>();
        var indices = new List<uint>();

        // Root cap center (inside pelvis)
        uint startCapCenter = (uint)positions.Count;
        positions.Add(stations[0].Center);
        stationWeights.Add((stations[0].SpineWeight, stations[0].ThighWeight, stations[0].ShinWeight, stations[0].FootWeight));

        for (int s = 0; s < stations.Length; s++)
        {
            LegStation st = stations[s];

            if (!st.IsFoot)
            {
                if (s > 0)
                {
                    Vector3 axis = Vector3.Cross(tangents[s - 1], tangents[s]);
                    if (axis.LengthSquared() > 1e-8f)
                    {
                        axis = Vector3.Normalize(axis);
                        float dot = Math.Clamp(Vector3.Dot(tangents[s - 1], tangents[s]), -1f, 1f);
                        float angle = MathF.Acos(dot);
                        var rot = Quaternion.CreateFromAxisAngle(axis, angle);
                        normal = Vector3.Normalize(Vector3.Transform(normal, rot));
                        binormal = Vector3.Normalize(Vector3.Cross(tangents[s], normal));
                    }
                }

                for (int i = 0; i < Segments; i++)
                {
                    float angle = i * (MathF.Tau / Segments);
                    float cos = MathF.Cos(angle);
                    float sin = MathF.Sin(angle);

                    Vector3 offset = (normal * (cos * st.RadiusX)) + (binormal * (sin * st.RadiusZ));
                    positions.Add(st.Center + offset);
                    stationWeights.Add((st.SpineWeight, st.ThighWeight, st.ShinWeight, st.FootWeight));
                }
            }
            else
            {
                // For foot stations, align cross-section horizontally (footRight) and vertically (UnitY)
                // so the sole sits completely flat on groundY.
                Vector3 footRight = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, footForward));
                Vector3 footUp = Vector3.UnitY;

                for (int i = 0; i < Segments; i++)
                {
                    float angle = i * (MathF.Tau / Segments);
                    // Phase-align angle so ring vertices match the ankle ring cleanly without twisting
                    float cos = MathF.Cos(angle);
                    float sin = MathF.Sin(angle);

                    // Flatten the bottom sole (sin < 0) while keeping the top arch rounded
                    float shapedSin = sin < 0f
                        ? -MathF.Pow(-sin, 0.55f)
                        : MathF.Pow(sin, 0.85f);

                    // Superellipse width so the forefoot looks like a clean anime shoe/foot silhouette
                    float shapedCos = MathF.Sign(cos) * MathF.Pow(MathF.Abs(cos), 0.82f);

                    Vector3 offset = (footRight * (shapedCos * st.RadiusX)) + (footUp * (shapedSin * st.RadiusZ));
                    Vector3 pos = st.Center + offset;

                    // Clamp sole vertices cleanly to groundY
                    if (pos.Y < groundY)
                        pos.Y = groundY;

                    positions.Add(pos);
                    stationWeights.Add((st.SpineWeight, st.ThighWeight, st.ShinWeight, st.FootWeight));
                }
            }
        }

        // Toe cap center
        uint endCapCenter = (uint)positions.Count;
        positions.Add(toePos);
        stationWeights.Add((0f, 0f, 0f, 1f));

        // Start cap (CCW outward-facing)
        uint firstRing = 1;
        for (int i = 0; i < Segments; i++)
        {
            uint current = firstRing + (uint)i;
            uint next = firstRing + (uint)((i + 1) % Segments);

            indices.Add(startCapCenter);
            indices.Add(current);
            indices.Add(next);
        }

        // Connect consecutive rings (CCW outward-facing)
        for (int s = 0; s < stations.Length - 1; s++)
        {
            uint lowerStart = 1u + (uint)(s * Segments);
            uint upperStart = lowerStart + Segments;

            for (int i = 0; i < Segments; i++)
            {
                uint next = (uint)((i + 1) % Segments);

                uint lowerCurrent = lowerStart + (uint)i;
                uint lowerNext = lowerStart + next;

                uint upperCurrent = upperStart + (uint)i;
                uint upperNext = upperStart + next;

                indices.Add(lowerCurrent);
                indices.Add(upperNext);
                indices.Add(upperCurrent);

                indices.Add(lowerCurrent);
                indices.Add(lowerNext);
                indices.Add(upperNext);
            }
        }

        // End cap (toes, CCW outward-facing)
        uint lastRing = 1u + (uint)((stations.Length - 1) * Segments);
        for (int i = 0; i < Segments; i++)
        {
            uint current = lastRing + (uint)i;
            uint next = lastRing + (uint)((i + 1) % Segments);

            indices.Add(current);
            indices.Add(next);
            indices.Add(endCapCenter);
        }

        // Smooth area-weighted outward normals
        var normals = new Vector3[positions.Count];
        for (int i = 0; i < indices.Count; i += 3)
        {
            int a = (int)indices[i];
            int b = (int)indices[i + 1];
            int c = (int)indices[i + 2];

            Vector3 n = Vector3.Cross(positions[b] - positions[a], positions[c] - positions[a]);
            normals[a] += n;
            normals[b] += n;
            normals[c] += n;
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

            var (spineW, thighW, shinW, footW) = stationWeights[i];

            boneIndices[bOff] = (uint)spineBoneIndex;
            boneIndices[bOff + 1] = (uint)thighBoneIndex;
            boneIndices[bOff + 2] = (uint)shinBoneIndex;
            boneIndices[bOff + 3] = (uint)footBoneIndex;

            boneWeights[bOff] = spineW;
            boneWeights[bOff + 1] = thighW;
            boneWeights[bOff + 2] = shinW;
            boneWeights[bOff + 3] = footW;
        }

        return new MeshData(vertices, [.. indices])
        {
            Normals = normalData,
            BoneIndices = boneIndices,
            BoneWeights = boneWeights
        };
    }
}