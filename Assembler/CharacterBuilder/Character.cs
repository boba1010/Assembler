using Assembler.Common;

namespace Assembler.CharacterBuilder;

public sealed class Character
{
    public required MeshData Head { get; init; }

    public required MeshData Neck { get; init; }

    public required MeshData Torso { get; init; }

    public required MeshData LeftArm { get; init; }

    public required MeshData RightArm { get; init; }
}
