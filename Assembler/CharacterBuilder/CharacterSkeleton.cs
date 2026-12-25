using System.Numerics;

namespace Assembler.CharacterBuilder;

public readonly record struct BoneJoint(
    string Name,
    int Index,
    int ParentIndex,
    Vector3 BindPosition,
    Matrix4x4 BindPose,
    Matrix4x4 InverseBindPose);

public sealed class CharacterSkeleton
{
    public required BoneJoint[] Joints { get; init; }
    public required Matrix4x4[] InverseBindMatrices { get; init; }

    public int BoneCount => Joints.Length;

    /// <summary>
    /// Evaluates Forward Kinematics (FK) to produce world-space joint transforms for a given pose.
    /// </summary>
    public void EvaluateWorldTransforms(CharacterPose pose, Span<Matrix4x4> worldTransforms)
    {
        ArgumentNullException.ThrowIfNull(pose);

        if (worldTransforms.Length < BoneCount)
            throw new ArgumentException("Destination span must be at least BoneCount.", nameof(worldTransforms));

        if (pose.LocalRotations.Length < BoneCount)
            throw new ArgumentException("Pose rotation array must be at least BoneCount.", nameof(pose));

        Span<bool> evaluated = stackalloc bool[BoneCount];

        for (int i = 0; i < BoneCount; i++)
        {
            EvaluateJointWorld(i, pose, worldTransforms, evaluated);
        }
    }

    private void EvaluateJointWorld(
        int index,
        CharacterPose pose,
        Span<Matrix4x4> worldTransforms,
        Span<bool> evaluated)
    {
        if (evaluated[index])
            return;

        BoneJoint joint = Joints[index];
        Quaternion localRot = pose.LocalRotations[index];

        if (joint.ParentIndex < 0)
        {
            Vector3 rootPos = joint.BindPosition + pose.RootOffset;
            worldTransforms[index] = Matrix4x4.CreateFromQuaternion(localRot)
                                     * Matrix4x4.CreateTranslation(rootPos);
        }
        else
        {
            EvaluateJointWorld(joint.ParentIndex, pose, worldTransforms, evaluated);

            Vector3 localBindOffset = joint.BindPosition - Joints[joint.ParentIndex].BindPosition;
            Matrix4x4 localTransform = Matrix4x4.CreateFromQuaternion(localRot)
                                       * Matrix4x4.CreateTranslation(localBindOffset);

            worldTransforms[index] = localTransform * worldTransforms[joint.ParentIndex];
        }

        evaluated[index] = true;
    }

    /// <summary>
    /// Evaluates FK world transforms and multiplies by InverseBindMatrices to produce GPU skinning matrices.
    /// </summary>
    public void EvaluateSkinningMatrices(CharacterPose pose, Span<Matrix4x4> skinningMatrices)
    {
        ArgumentNullException.ThrowIfNull(pose);

        if (skinningMatrices.Length < BoneCount)
            throw new ArgumentException("Destination span must be at least BoneCount.", nameof(skinningMatrices));

        Span<Matrix4x4> worldTransforms = stackalloc Matrix4x4[BoneCount];
        EvaluateWorldTransforms(pose, worldTransforms);

        for (int i = 0; i < BoneCount; i++)
        {
            skinningMatrices[i] = InverseBindMatrices[i] * worldTransforms[i];
        }
    }
}