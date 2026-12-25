namespace Assembler.CharacterBuilder.CharacterDefinitions;

public enum ArmSide
{
    Left,
    Right
}

public sealed class ArmDefinition
{
    public float UpperArmLength { get; set; } = 0.255f;
    public float ForearmLength { get; set; } = 0.235f;
    public float HandLength { get; set; } = 0.155f;

    // Radii in meters (anime proportions: slender wrists, subtle forearm taper)
    public float ShoulderRadius { get; set; } = 0.046f;
    public float BicepRadius { get; set; } = 0.039f;
    public float ElbowRadius { get; set; } = 0.033f;
    public float ForearmRadius { get; set; } = 0.035f;
    public float WristRadius { get; set; } = 0.023f;

    // Hand proportions
    public float PalmWidth { get; set; } = 0.036f;
    public float PalmThickness { get; set; } = 0.014f;

    // Natural A-pose downward angle from horizontal (in radians, ~52 degrees)
    public float APoseAngleRadians { get; set; } = 0.90f;

    // Subtle natural forward elbow bend (in radians)
    public float ElbowForwardBendRadians { get; set; } = 0.14f;
}