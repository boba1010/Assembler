using Assembler.CharacterBuilder.CharacterDefinitions;
using Silk.NET.Windowing;
using System.Numerics;

namespace Assembler.Test;

public static class Program
{
    static void Main()
    {
        var options = WindowOptions.Default with { VSync = true };
        using var window = Window.Create(options);

        using var previewer = new AssemblerPreviewer(window);

        var model = Matrix4x4.Identity;

        var projection = Matrix4x4.CreatePerspectiveFieldOfView(MathF.PI / 3f, window.Size.X / (float)window.Size.Y, 0.1f, 100f);

        var character = CharacterBuilder.CharacterBuilder.Generate(
            CharacterDefinition.CreateMale(),
            spineBoneIndex: 0,
            chestBoneIndex: 1,
            neckBoneIndex: 2,
            headBoneIndex: 3,
            leftUpperArmBoneIndex: 4,
            leftForearmBoneIndex: 5,
            leftHandBoneIndex: 6,
            rightUpperArmBoneIndex: 7,
            rightForearmBoneIndex: 8,
            rightHandBoneIndex: 9);

        previewer.Draw(character.Head, model, projection);
        previewer.Draw(character.Neck, model, projection);
        previewer.Draw(character.Torso, model, projection);
        previewer.Draw(character.LeftArm, model, projection);
        previewer.Draw(character.RightArm, model, projection);

        window.Run();
    }
}
