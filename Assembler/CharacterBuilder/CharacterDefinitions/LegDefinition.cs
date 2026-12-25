namespace Assembler.CharacterBuilder.CharacterDefinitions;

public enum LegSide
{
    Left,
    Right
}

public sealed class LegDefinition
{
    public float ThighLength { get; set; } = 0.41f;
    public float ShinLength { get; set; } = 0.40f;
    public float FootLength { get; set; } = 0.21f;
    public float AnkleHeight { get; set; } = 0.068f;

    // Radii in meters (anime proportions: shapely thighs, slim knees/ankles)
    public float UpperThighRadius { get; set; } = 0.074f;
    public float MidThighRadius { get; set; } = 0.064f;
    public float KneeRadius { get; set; } = 0.044f;
    public float CalfRadius { get; set; } = 0.048f;
    public float AnkleRadius { get; set; } = 0.029f;

    // Foot proportions
    public float FootWidth { get; set; } = 0.038f;
    public float FootHeight { get; set; } = 0.024f;

    // Hip socket lateral placement relative to Torso.HipWidth (0..1)
    public float HipOffsetRatio { get; set; } = 0.54f;

    // Subtle natural A-stance outward splay (in radians)
    public float StanceAngleRadians { get; set; } = 0.035f;
}