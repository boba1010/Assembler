using Assembler.CharacterBuilder.CharacterDefinitions;
using Assembler.CharacterBuilder.Geometry;
using Assembler.Common;

namespace Assembler.CharacterBuilder;

public static class CharacterBuilder
{
    public static Character Generate(
        CharacterDefinition definition,
        int spineBoneIndex,
        int chestBoneIndex,
        int neckBoneIndex,
        int headBoneIndex,
        int leftUpperArmBoneIndex,
        int leftForearmBoneIndex,
        int leftHandBoneIndex,
        int rightUpperArmBoneIndex,
        int rightForearmBoneIndex,
        int rightHandBoneIndex)
    {
        ArgumentNullException.ThrowIfNull(definition);

        MeshData head = HeadGenerator.Generate(definition.Head, headBoneIndex);
        MeshData neck = NeckGenerator.Generate(definition.Neck, definition.Head, neckBoneIndex, headBoneIndex);
        MeshData torso = TorsoGenerator.Generate(
            definition.Torso, definition.Neck, definition.Head,
            spineBoneIndex, chestBoneIndex, neckBoneIndex);

        MeshData leftArm = ArmGenerator.Generate(
            definition.Arm, definition.Torso, definition.Neck, definition.Head,
            ArmSide.Left, chestBoneIndex, leftUpperArmBoneIndex, leftForearmBoneIndex, leftHandBoneIndex);

        MeshData rightArm = ArmGenerator.Generate(
            definition.Arm, definition.Torso, definition.Neck, definition.Head,
            ArmSide.Right, chestBoneIndex, rightUpperArmBoneIndex, rightForearmBoneIndex, rightHandBoneIndex);

        return new Character
        {
            Head = head,
            Neck = neck,
            Torso = torso,
            LeftArm = leftArm,
            RightArm = rightArm
        };
    }
}