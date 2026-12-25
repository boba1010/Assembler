namespace Assembler.CharacterBuilder;

public readonly record struct CharacterBoneMap(
    int Spine,
    int Chest,
    int Neck,
    int Head,
    int LeftUpperArm,
    int LeftForearm,
    int LeftHand,
    int RightUpperArm,
    int RightForearm,
    int RightHand,
    int LeftThigh,
    int LeftShin,
    int LeftFoot,
    int RightThigh,
    int RightShin,
    int RightFoot)
{
    public const int BoneCount = 16;

    public static CharacterBoneMap Default => new(
        Spine: 0,
        Chest: 1,
        Neck: 2,
        Head: 3,
        LeftUpperArm: 4,
        LeftForearm: 5,
        LeftHand: 6,
        RightUpperArm: 7,
        RightForearm: 8,
        RightHand: 9,
        LeftThigh: 10,
        LeftShin: 11,
        LeftFoot: 12,
        RightThigh: 13,
        RightShin: 14,
        RightFoot: 15);
}