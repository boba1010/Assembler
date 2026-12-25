using System.Numerics;
using Assembler.CharacterBuilder.CharacterDefinitions;
using Assembler.Common;

namespace Assembler.CharacterBuilder.Geometry;

public static class ArmGenerator
{
    private const int Segments = 24;

    private readonly record struct ArmStation(
        Vector3 Center,
        float RadiusWidth,   // Front-to-back / palm width axis
        float RadiusThick,   // Top-to-bottom / palm thickness axis
        float ChestWeight,
        float UpperArmWeight,
        float ForearmWeight,
        float HandWeight);

    public static MeshData Generate(
        ArmDefinition definition,
        TorsoDefinition torsoDefinition,
        NeckDefinition neckDefinition,
        HeadDefinition headDefinition,
        ArmSide side,
        int chestBoneIndex,
        int upperArmBoneIndex,
        int forearmBoneIndex,
        int handBoneIndex)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(torsoDefinition);
        ArgumentNullException.ThrowIfNull(neckDefinition);
        ArgumentNullException.ThrowIfNull(headDefinition);

        ArgumentOutOfRangeException.ThrowIfNegative(chestBoneIndex);
        ArgumentOutOfRangeException.ThrowIfNegative(upperArmBoneIndex);
        ArgumentOutOfRangeException.ThrowIfNegative(forearmBoneIndex);
        ArgumentOutOfRangeException.ThrowIfNegative(handBoneIndex);

        if (definition.UpperArmLength <= 0 ||
            definition.ForearmLength <= 0 ||
            definition.HandLength <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(definition), "Arm segment lengths must be positive.");
        }

        float signX = side == ArmSide.Left ? 1f : -1f;

        // Match exact shoulder socket height/depth from TorsoGenerator (T = 0.86f)
        float neckTopY = -headDefinition.Height * 0.26f;
        float neckTopZ = -headDefinition.Depth * 0.16f;
        float torsoTopY = neckTopY - neckDefinition.Length;
        float torsoTopZ = neckTopZ - neckDefinition.ForwardLean;
        float torsoBottomY = torsoTopY - torsoDefinition.Length;

        const float shoulderT = 0.86f;
        float shoulderFactor = 1f - MathF.Abs((shoulderT - 0.88f) / 0.12f);
        float shoulderY = float.Lerp(torsoBottomY, torsoTopY, shoulderT)
                          - (MathF.Max(0f, shoulderFactor) * (torsoDefinition.ShoulderDrop * 0.35f));

        float shoulderZ = torsoTopZ + (torsoDefinition.ChestForwardOffset * 0.6f);

        // Tuck shoulderPos slightly inward and lower so the trapezius flows smoothly into the deltoid
        Vector3 rootPos = new(signX * torsoDefinition.ShoulderWidth * 0.72f, shoulderY - 0.005f, shoulderZ);
        Vector3 shoulderPos = new(signX * torsoDefinition.ShoulderWidth * 0.85f, shoulderY - 0.018f, shoulderZ);

        float aPose = definition.APoseAngleRadians + 0.15f;
        float cosA = MathF.Cos(aPose);
        float sinA = MathF.Sin(aPose);

        Vector3 upperDir = Vector3.Normalize(new Vector3(signX * cosA, -sinA, -0.05f));
        Vector3 elbowPos = shoulderPos + (upperDir * definition.UpperArmLength);

        Vector3 forearmDir = Vector3.Normalize(new Vector3(
            signX * MathF.Cos(aPose + 0.08f),
            -MathF.Sin(aPose + 0.08f),
            MathF.Sin(definition.ElbowForwardBendRadians)));

        Vector3 wristPos = elbowPos + (forearmDir * definition.ForearmLength);

        float effectiveHandLength = definition.HandLength * 0.85f;
        Vector3 handDir = Vector3.Normalize(forearmDir + new Vector3(-signX * 0.06f, -0.04f, 0.02f));
        Vector3 palmMidPos = wristPos + (handDir * (effectiveHandLength * 0.42f));
        Vector3 knucklePos = wristPos + (handDir * (effectiveHandLength * 0.60f));
        Vector3 fingerTipPos = wristPos + (handDir * effectiveHandLength);

        // Keep palm width proportional to wrist so hands don't flare out like blades
        float palmBreadth = MathF.Min(definition.PalmWidth, definition.WristRadius * 1.15f);

        ArmStation[] stations =
        [
            new(rootPos,                                        definition.ShoulderRadius * 0.92f, definition.ShoulderRadius * 0.95f, 0.65f, 0.35f, 0.00f, 0.00f),
            new(shoulderPos,                                    definition.ShoulderRadius,         definition.ShoulderRadius * 1.04f, 0.25f, 0.75f, 0.00f, 0.00f),
            new(Vector3.Lerp(shoulderPos, elbowPos, 0.22f),     definition.BicepRadius * 1.04f,    definition.BicepRadius * 1.02f,    0.05f, 0.95f, 0.00f, 0.00f),
            new(Vector3.Lerp(shoulderPos, elbowPos, 0.55f),     definition.BicepRadius,            definition.BicepRadius * 0.96f,    0.00f, 0.98f, 0.02f, 0.00f),
            new(Vector3.Lerp(shoulderPos, elbowPos, 0.85f),     definition.ElbowRadius * 1.03f,    definition.ElbowRadius * 0.98f,    0.00f, 0.75f, 0.25f, 0.00f),
            new(elbowPos,                                       definition.ElbowRadius,            definition.ElbowRadius,            0.00f, 0.50f, 0.50f, 0.00f),
            new(Vector3.Lerp(elbowPos, wristPos, 0.25f),        definition.ForearmRadius,          definition.ForearmRadius * 0.96f,  0.00f, 0.15f, 0.85f, 0.00f),
            new(Vector3.Lerp(elbowPos, wristPos, 0.60f),        definition.ForearmRadius * 0.84f,  definition.ForearmRadius * 0.80f,  0.00f, 0.00f, 0.98f, 0.02f),
            new(Vector3.Lerp(elbowPos, wristPos, 0.88f),        definition.WristRadius * 1.08f,    definition.WristRadius * 0.95f,    0.00f, 0.00f, 0.85f, 0.15f),
            new(wristPos,                                       definition.WristRadius,            definition.WristRadius * 0.82f,    0.00f, 0.00f, 0.50f, 0.50f),
            // Hand stations (Width = palm breadth, Thick = palm thickness)
            new(palmMidPos,                                     palmBreadth,                       definition.PalmThickness,          0.00f, 0.00f, 0.05f, 0.95f),
            new(knucklePos,                                     palmBreadth * 0.96f,               definition.PalmThickness * 0.88f,  0.00f, 0.00f, 0.00f, 1.00f),
            new(Vector3.Lerp(knucklePos, fingerTipPos, 0.65f),  palmBreadth * 0.78f,               definition.PalmThickness * 0.68f,  0.00f, 0.00f, 0.00f, 1.00f),
            new(Vector3.Lerp(knucklePos, fingerTipPos, 0.95f),  palmBreadth * 0.45f,               definition.PalmThickness * 0.42f,  0.00f, 0.00f, 0.00f, 1.00f)
        ];

        // Compute smooth tangents and parallel-transport frames along the arm spline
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

        // Initial frame: normal points roughly forward (+Z, palm/elbow axis), binormal points roughly up (+Y)
        Vector3 forwardRef = Vector3.UnitZ;
        Vector3 binormal = Vector3.Normalize(Vector3.Cross(tangents[0], forwardRef));
        Vector3 normal = Vector3.Normalize(Vector3.Cross(binormal, tangents[0]));

        // Capture initial frame orientation before loop mutates normal/binormal
        bool flipWinding = Vector3.Dot(Vector3.Cross(normal, binormal), tangents[0]) > 0f;

        var positions = new List<Vector3>();
        var stationWeights = new List<(float Chest, float Upper, float Forearm, float Hand)>();
        var indices = new List<uint>();

        // Root cap center (inside torso)
        uint startCapCenter = (uint)positions.Count;
        positions.Add(stations[0].Center);
        stationWeights.Add((stations[0].ChestWeight, stations[0].UpperArmWeight, stations[0].ForearmWeight, stations[0].HandWeight));

        for (int s = 0; s < stations.Length; s++)
        {
            if (s > 0)
            {
                // Parallel transport rotation from tangents[s - 1] to tangents[s]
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

            Vector3 ringNormal = normal;
            Vector3 ringBinormal = binormal;

            if (s >= 9)
            {
                // Rotate palm inward toward the body (natural relaxed hand orientation)
                float palmTwist = signX * 1.25f * MathF.Min(1f, (s - 8) / 2f);
                var twistRot = Quaternion.CreateFromAxisAngle(tangents[s], palmTwist);
                ringNormal = Vector3.Transform(ringNormal, twistRot);
                ringBinormal = Vector3.Transform(ringBinormal, twistRot);
            }

            ArmStation st = stations[s];

            for (int i = 0; i < Segments; i++)
            {
                float angle = i * (MathF.Tau / Segments);
                float cos = MathF.Cos(angle);
                float sin = MathF.Sin(angle);

                // Slightly flatten the palm & back of hand (superellipse) when in the hand region
                float shapedSin = s >= 10
                    ? MathF.Sign(sin) * MathF.Pow(MathF.Abs(sin), 0.78f)
                    : sin;

                Vector3 offset = (ringNormal * (cos * st.RadiusWidth)) + (ringBinormal * (shapedSin * st.RadiusThick));
                positions.Add(st.Center + offset);
                stationWeights.Add((st.ChestWeight, st.UpperArmWeight, st.ForearmWeight, st.HandWeight));
            }
        }

        // Fingertip cap center
        uint endCapCenter = (uint)positions.Count;
        positions.Add(fingerTipPos);
        stationWeights.Add((0f, 0f, 0f, 1f));

        // Start cap (CCW outward-facing)
        uint firstRing = 1;
        for (int i = 0; i < Segments; i++)
        {
            uint current = firstRing + (uint)i;
            uint next = firstRing + (uint)((i + 1) % Segments);

            indices.Add(startCapCenter);
            if (flipWinding)
            {
                indices.Add(current);
                indices.Add(next);
            }
            else
            {
                indices.Add(next);
                indices.Add(current);
            }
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

                if (flipWinding)
                {
                    indices.Add(lowerCurrent);
                    indices.Add(upperNext);
                    indices.Add(upperCurrent);

                    indices.Add(lowerCurrent);
                    indices.Add(lowerNext);
                    indices.Add(upperNext);
                }
                else
                {
                    indices.Add(lowerCurrent);
                    indices.Add(upperCurrent);
                    indices.Add(upperNext);

                    indices.Add(lowerCurrent);
                    indices.Add(upperNext);
                    indices.Add(lowerNext);
                }
            }
        }

        // End cap (fingertips, CCW outward-facing)
        uint lastRing = 1u + (uint)((stations.Length - 1) * Segments);
        for (int i = 0; i < Segments; i++)
        {
            uint current = lastRing + (uint)i;
            uint next = lastRing + (uint)((i + 1) % Segments);

            indices.Add(endCapCenter);
            if (flipWinding)
            {
                indices.Add(next);
                indices.Add(current);
            }
            else
            {
                indices.Add(current);
                indices.Add(next);
            }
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

            var (chestW, upperW, forearmW, handW) = stationWeights[i];

            boneIndices[bOff] = (uint)chestBoneIndex;
            boneIndices[bOff + 1] = (uint)upperArmBoneIndex;
            boneIndices[bOff + 2] = (uint)forearmBoneIndex;
            boneIndices[bOff + 3] = (uint)handBoneIndex;

            boneWeights[bOff] = chestW;
            boneWeights[bOff + 1] = upperW;
            boneWeights[bOff + 2] = forearmW;
            boneWeights[bOff + 3] = handW;
        }

        return new MeshData(vertices, [.. indices])
        {
            Normals = normalData,
            BoneIndices = boneIndices,
            BoneWeights = boneWeights
        };
    }
}