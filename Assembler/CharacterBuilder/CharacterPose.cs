using System.Numerics;

namespace Assembler.CharacterBuilder;

public sealed class CharacterPose
{
    public Vector3 RootOffset { get; set; } = Vector3.Zero;
    public Quaternion[] LocalRotations { get; }

    public CharacterPose(int boneCount = CharacterBoneMap.BoneCount)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(boneCount, 1);

        LocalRotations = new Quaternion[boneCount];
        Reset();
    }

    public void Reset()
    {
        RootOffset = Vector3.Zero;
        Array.Fill(LocalRotations, Quaternion.Identity);
    }

    public void SetRotation(int boneIndex, Quaternion rotation)
    {
        LocalRotations[boneIndex] = Quaternion.Normalize(rotation);
    }

    /// <summary>
    /// Sets local joint rotation using pitch (X), yaw (Y), and roll (Z) in radians.
    /// </summary>
    public void SetEuler(int boneIndex, float pitchX, float yawY, float rollZ)
    {
        LocalRotations[boneIndex] = Quaternion.CreateFromYawPitchRoll(yawY, pitchX, rollZ);
    }

    /// <summary>
    /// Creates a relaxed anime standing idle pose to test multi-bone skinning across limbs, torso, and head.
    /// </summary>
    public static CharacterPose CreateNaturalIdle(CharacterBoneMap map)
    {
        var pose = new CharacterPose();

        // Subtle head tilt & turn
        pose.SetEuler(map.Neck, pitchX: 0.04f, yawY: 0.06f, rollZ: 0.02f);
        pose.SetEuler(map.Head, pitchX: -0.03f, yawY: 0.08f, rollZ: 0.05f);

        // Relaxed arms lowered closer to the sides with slight elbow bend
        pose.SetEuler(map.LeftUpperArm, pitchX: 0.08f, yawY: 0.00f, rollZ: -0.35f);
        pose.SetEuler(map.LeftForearm, pitchX: -0.22f, yawY: 0.15f, rollZ: 0.00f);

        pose.SetEuler(map.RightUpperArm, pitchX: 0.08f, yawY: 0.00f, rollZ: 0.35f);
        pose.SetEuler(map.RightForearm, pitchX: -0.22f, yawY: -0.15f, rollZ: 0.00f);

        // Subtle contrapposto / knee relaxation
        pose.SetEuler(map.LeftThigh, pitchX: -0.06f, yawY: 0.04f, rollZ: 0.02f);
        pose.SetEuler(map.LeftShin, pitchX: 0.10f, yawY: 0.00f, rollZ: 0.00f);

        pose.SetEuler(map.RightThigh, pitchX: 0.04f, yawY: -0.04f, rollZ: -0.02f);
        pose.SetEuler(map.RightShin, pitchX: 0.05f, yawY: 0.00f, rollZ: 0.00f);

        return pose;
    }
}