namespace Assembler.CharacterBuilder.CharacterDefinitions;

public sealed class NeckDefinition
{
    public float Length { get; set; } = 0.11f;
    public float TopRadius { get; set; } = 0.044f;
    public float BottomRadius { get; set; } = 0.052f;

    // Anime necks are slightly wider side-to-side (X) than front-to-back (Z)
    public float DepthRatio { get; set; } = 0.92f;

    // Slight forward angle from base of neck up into the skull (in meters)
    public float ForwardLean { get; set; } = 0.015f;
}