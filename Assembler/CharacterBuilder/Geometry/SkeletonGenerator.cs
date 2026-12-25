using System.Numerics;
using Assembler.CharacterBuilder.CharacterDefinitions;

namespace Assembler.CharacterBuilder.Geometry;

public static class SkeletonGenerator
{
    public static CharacterSkeleton Generate(CharacterDefinition definition, CharacterBoneMap map)
    {
        ArgumentNullException.ThrowIfNull(definition);

        HeadDefinition head = definition.Head;
        NeckDefinition neck = definition.Neck;
        TorsoDefinition torso = definition.Torso;
        ArmDefinition arm = definition.Arm;
        LegDefinition leg = definition.Leg;

        // 1. Head & Neck anchors (matches NeckGenerator & HeadGenerator)
        Vector3 headPos = Vector3.Zero;
        float neckTopY = -head.Height * 0.26f;
        float neckTopZ = -head.Depth * 0.16f;

        float neckBaseY = neckTopY - neck.Length;
        float neckBaseZ = neckTopZ - neck.ForwardLean;
        Vector3 neckPos = new(0f, neckBaseY, neckBaseZ);

        // 2. Torso anchors (matches TorsoGenerator)
        float torsoBottomY = neckBaseY - torso.Length;
        float pelvisZ = neckBaseZ + torso.HipBackOffset;

        Vector3 spinePos = new(0f, torsoBottomY + (torso.Length * 0.15f), pelvisZ);
        Vector3 chestPos = new(0f, float.Lerp(torsoBottomY, neckBaseY, 0.55f), neckBaseZ + (torso.ChestForwardOffset * 0.5f));

        // 3. Arm anchors (matches ArmGenerator)
        const float shoulderT = 0.86f;
        float shoulderFactor = 1f - MathF.Abs((shoulderT - 0.88f) / 0.12f);
        float shoulderY = float.Lerp(torsoBottomY, neckBaseY, shoulderT)
                          - (MathF.Max(0f, shoulderFactor) * (torso.ShoulderDrop * 0.35f));
        float shoulderZ = neckBaseZ + (torso.ChestForwardOffset * 0.6f);

        float aPose = arm.APoseAngleRadians + 0.15f;
        float cosA = MathF.Cos(aPose);
        float sinA = MathF.Sin(aPose);

        (Vector3 Shoulder, Vector3 Elbow, Vector3 Wrist) ComputeArm(float signX)
        {
            Vector3 shoulder = new(signX * torso.ShoulderWidth * 0.85f, shoulderY - 0.018f, shoulderZ);
            Vector3 upperDir = Vector3.Normalize(new Vector3(signX * cosA, -sinA, -0.05f));
            Vector3 elbow = shoulder + (upperDir * arm.UpperArmLength);

            Vector3 forearmDir = Vector3.Normalize(new Vector3(
                signX * MathF.Cos(aPose + 0.08f),
                -MathF.Sin(aPose + 0.08f),
                MathF.Sin(arm.ElbowForwardBendRadians)));

            Vector3 wrist = elbow + (forearmDir * arm.ForearmLength);
            return (shoulder, elbow, wrist);
        }

        var (lShoulder, lElbow, lWrist) = ComputeArm(1f);
        var (rShoulder, rElbow, rWrist) = ComputeArm(-1f);

        // 4. Leg anchors (matches LegGenerator)
        float sinStance = MathF.Sin(leg.StanceAngleRadians);
        float cosStance = MathF.Cos(leg.StanceAngleRadians);

        (Vector3 Hip, Vector3 Knee, Vector3 Ankle) ComputeLeg(float signX)
        {
            float hipX = signX * torso.HipWidth * leg.HipOffsetRatio;
            Vector3 hip = new(hipX, torsoBottomY + 0.005f, pelvisZ);

            Vector3 thighDir = Vector3.Normalize(new Vector3(signX * sinStance, -cosStance, 0.025f));
            Vector3 knee = hip + (thighDir * leg.ThighLength);

            Vector3 shinDir = Vector3.Normalize(new Vector3(signX * sinStance * 0.45f, -1f, -0.035f));
            Vector3 ankle = knee + (shinDir * leg.ShinLength);

            return (hip, knee, ankle);
        }

        var (lHip, lKnee, lAnkle) = ComputeLeg(1f);
        var (rHip, rKnee, rAnkle) = ComputeLeg(-1f);

        // Assemble sorted joint array
        var joints = new BoneJoint[CharacterBoneMap.BoneCount];
        var inverseBindMatrices = new Matrix4x4[CharacterBoneMap.BoneCount];

        void AddJoint(string name, int index, int parentIndex, Vector3 pos)
        {
            Matrix4x4 bindPose = Matrix4x4.CreateTranslation(pos);
            Matrix4x4.Invert(bindPose, out Matrix4x4 invBind);

            joints[index] = new BoneJoint(name, index, parentIndex, pos, bindPose, invBind);
            inverseBindMatrices[index] = invBind;
        }

        AddJoint("Spine", map.Spine, -1, spinePos);
        AddJoint("Chest", map.Chest, map.Spine, chestPos);
        AddJoint("Neck", map.Neck, map.Chest, neckPos);
        AddJoint("Head", map.Head, map.Neck, headPos);

        AddJoint("LeftUpperArm", map.LeftUpperArm, map.Chest, lShoulder);
        AddJoint("LeftForearm", map.LeftForearm, map.LeftUpperArm, lElbow);
        AddJoint("LeftHand", map.LeftHand, map.LeftForearm, lWrist);

        AddJoint("RightUpperArm", map.RightUpperArm, map.Chest, rShoulder);
        AddJoint("RightForearm", map.RightForearm, map.RightUpperArm, rElbow);
        AddJoint("RightHand", map.RightHand, map.RightForearm, rWrist);

        AddJoint("LeftThigh", map.LeftThigh, map.Spine, lHip);
        AddJoint("LeftShin", map.LeftShin, map.LeftThigh, lKnee);
        AddJoint("LeftFoot", map.LeftFoot, map.LeftShin, lAnkle);

        AddJoint("RightThigh", map.RightThigh, map.Spine, rHip);
        AddJoint("RightShin", map.RightShin, map.RightThigh, rKnee);
        AddJoint("RightFoot", map.RightFoot, map.RightShin, rAnkle);

        return new CharacterSkeleton
        {
            Joints = joints,
            InverseBindMatrices = inverseBindMatrices
        };
    }
}