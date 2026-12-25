namespace Assembler.CharacterBuilder.CharacterDefinitions;

public sealed class TorsoDefinition
{
    public float Length { get; set; } = 0.44f;

    // Half-widths (radii) in meters
    public float ShoulderWidth { get; set; } = 0.155f;
    public float ChestWidth { get; set; } = 0.125f;
    public float WaistWidth { get; set; } = 0.095f;
    public float HipWidth { get; set; } = 0.142f;

    // Front-to-back depth ratios relative to width
    public float ChestDepthRatio { get; set; } = 0.70f;
    public float WaistDepthRatio { get; set; } = 0.64f;
    public float HipDepthRatio { get; set; } = 0.74f;

    // Trapezius slope from neck base to shoulders
    public float ShoulderDrop { get; set; } = 0.048f;

    // Subtle S-curve posture
    public float ChestForwardOffset { get; set; } = 0.012f;
    public float HipBackOffset { get; set; } = -0.010f;

    // Forward chest/bust contour (in meters) and vertical placement along torso (0..1)
    public float BustVolume { get; set; } = 0.022f;
    public float BustHeightT { get; set; } = 0.72f;
}