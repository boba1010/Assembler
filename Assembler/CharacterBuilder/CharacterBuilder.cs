using Assembler.CharacterBuilder.CharacterDefinitions;
using Assembler.CharacterBuilder.Geometry;
using Assembler.Common;

namespace Assembler.CharacterBuilder;

public static class CharacterBuilder
{
    public static Character Generate(CharacterDefinition definition, CharacterBoneMap? boneMap = null)
    {
        ArgumentNullException.ThrowIfNull(definition);

        CharacterBoneMap map = boneMap ?? CharacterBoneMap.Default;

        CharacterSkeleton skeleton = SkeletonGenerator.Generate(definition, map);

        MeshData head = HeadGenerator.Generate(definition.Head, map.Head);

        MeshData neck = NeckGenerator.Generate(
            definition.Neck,
            definition.Head,
            map.Neck,
            map.Head);

        MeshData torso = TorsoGenerator.Generate(
            definition.Torso,
            definition.Neck,
            definition.Head,
            map.Spine,
            map.Chest,
            map.Neck);

        MeshData leftArm = ArmGenerator.Generate(
            definition.Arm,
            definition.Torso,
            definition.Neck,
            definition.Head,
            ArmSide.Left,
            map.Chest,
            map.LeftUpperArm,
            map.LeftForearm,
            map.LeftHand);

        MeshData rightArm = ArmGenerator.Generate(
            definition.Arm,
            definition.Torso,
            definition.Neck,
            definition.Head,
            ArmSide.Right,
            map.Chest,
            map.RightUpperArm,
            map.RightForearm,
            map.RightHand);

        MeshData leftLeg = LegGenerator.Generate(
            definition.Leg,
            definition.Torso,
            definition.Neck,
            definition.Head,
            LegSide.Left,
            map.Spine,
            map.LeftThigh,
            map.LeftShin,
            map.LeftFoot);

        MeshData rightLeg = LegGenerator.Generate(
            definition.Leg,
            definition.Torso,
            definition.Neck,
            definition.Head,
            LegSide.Right,
            map.Spine,
            map.RightThigh,
            map.RightShin,
            map.RightFoot);

        return new Character
        {
            Skeleton = skeleton,
            BoneMap = map,
            Head = head,
            Neck = neck,
            Torso = torso,
            LeftArm = leftArm,
            RightArm = rightArm,
            LeftLeg = leftLeg,
            RightLeg = rightLeg
        };
    }
}