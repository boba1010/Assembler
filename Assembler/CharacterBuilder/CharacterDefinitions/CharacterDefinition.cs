namespace Assembler.CharacterBuilder.CharacterDefinitions;

public enum BodyGender
{
    Female,
    Male
}

public sealed class CharacterDefinition
{
    public BodyGender Gender { get; set; } = BodyGender.Female;

    public float Height { get; set; } = 1.7f;

    public HeadDefinition Head { get; set; } = new();

    public NeckDefinition Neck { get; set; } = new();

    public TorsoDefinition Torso { get; set; } = new();

    public ArmDefinition Arm { get; set; } = new();

    public LegDefinition Leg { get; set; } = new();

    public static CharacterDefinition CreateFemale() => new()
    {
        Gender = BodyGender.Female,
        Height = 1.62f,
        Head = new HeadDefinition
        {
            Height = 0.255f,
            Width = 0.215f,
            Depth = 0.195f,
            ForeheadWidth = 0.92f,
            CheekWidth = 0.96f,
            JawWidth = 0.70f,
            ChinWidth = 0.44f
        },
        Neck = new NeckDefinition
        {
            Length = 0.105f,
            TopRadius = 0.041f,
            BottomRadius = 0.048f,
            DepthRatio = 0.92f,
            ForwardLean = 0.014f
        },
        Torso = new TorsoDefinition
        {
            Length = 0.44f,
            ShoulderWidth = 0.155f,
            ChestWidth = 0.125f,
            WaistWidth = 0.095f,
            HipWidth = 0.142f,
            ChestDepthRatio = 0.70f,
            WaistDepthRatio = 0.64f,
            HipDepthRatio = 0.74f,
            ShoulderDrop = 0.048f,
            BustVolume = 0.022f,
            BustHeightT = 0.72f
        },
        Arm = new ArmDefinition
        {
            UpperArmLength = 0.245f,
            ForearmLength = 0.225f,
            HandLength = 0.148f,
            ShoulderRadius = 0.043f,
            BicepRadius = 0.036f,
            ElbowRadius = 0.031f,
            ForearmRadius = 0.033f,
            WristRadius = 0.021f,
            PalmWidth = 0.033f,
            PalmThickness = 0.013f
        },
        Leg = new LegDefinition
        {
            ThighLength = 0.40f,
            ShinLength = 0.39f,
            FootLength = 0.20f,
            AnkleHeight = 0.064f,
            UpperThighRadius = 0.072f,
            MidThighRadius = 0.062f,
            KneeRadius = 0.041f,
            CalfRadius = 0.045f,
            AnkleRadius = 0.027f,
            FootWidth = 0.035f,
            FootHeight = 0.022f,
            HipOffsetRatio = 0.53f,
            StanceAngleRadians = 0.03f
        }
    };

    public static CharacterDefinition CreateMale() => new()
    {
        Gender = BodyGender.Male,
        Height = 1.78f,
        Head = new HeadDefinition
        {
            Height = 0.275f,
            Width = 0.225f,
            Depth = 0.210f,
            ForeheadWidth = 0.94f,
            CheekWidth = 0.94f,
            JawWidth = 0.78f,   // Slightly squarer anime male jawline
            ChinWidth = 0.54f
        },
        Neck = new NeckDefinition
        {
            Length = 0.115f,
            TopRadius = 0.052f,
            BottomRadius = 0.062f,
            DepthRatio = 0.94f,
            ForwardLean = 0.016f
        },
        Torso = new TorsoDefinition
        {
            Length = 0.50f,
            ShoulderWidth = 0.195f, // Broader V-taper shoulders
            ChestWidth = 0.155f,
            WaistWidth = 0.122f,
            HipWidth = 0.132f,
            ChestDepthRatio = 0.72f,
            WaistDepthRatio = 0.68f,
            HipDepthRatio = 0.70f,
            ShoulderDrop = 0.036f,  // Flatter, squarer shoulder slope
            BustVolume = 0.006f,    // Subtle pectoral definition
            BustHeightT = 0.74f
        },
        Arm = new ArmDefinition
        {
            UpperArmLength = 0.285f,
            ForearmLength = 0.260f,
            HandLength = 0.172f,
            ShoulderRadius = 0.056f,
            BicepRadius = 0.048f,
            ElbowRadius = 0.039f,
            ForearmRadius = 0.043f,
            WristRadius = 0.027f,
            PalmWidth = 0.041f,
            PalmThickness = 0.016f
        },
        Leg = new LegDefinition
        {
            ThighLength = 0.44f,
            ShinLength = 0.43f,
            FootLength = 0.235f,
            AnkleHeight = 0.075f,
            UpperThighRadius = 0.082f,
            MidThighRadius = 0.072f,
            KneeRadius = 0.050f,
            CalfRadius = 0.055f,
            AnkleRadius = 0.034f,
            FootWidth = 0.043f,
            FootHeight = 0.027f,
            HipOffsetRatio = 0.56f,
            StanceAngleRadians = 0.045f
        }

    };
}