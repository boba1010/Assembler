using Assembler.CharacterBuilder;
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

        var character = CharacterBuilder.CharacterBuilder.Generate(CharacterDefinition.CreateMale());

        var pose = CharacterPose.CreateNaturalIdle(character.BoneMap);

        Span<Matrix4x4> skinningMatrices = stackalloc Matrix4x4[character.Skeleton.BoneCount];
        character.Skeleton.EvaluateSkinningMatrices(pose, skinningMatrices);

        previewer.SetBoneMatrices(skinningMatrices);
        previewer.Draw(character.CombineBodyMesh(), model, projection);

        window.Run();
    }
}
