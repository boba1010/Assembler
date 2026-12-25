# Assembler

**Assembler** is a deterministic, pure-math procedural asset synthesis library written in modern C#. Inspired by classic demoscene techniques, its goal is to generate every core asset a game engine requires—from rigged 3D anime characters and terrains to textures, sound effects, and synthesized voices—directly from code, eliminating heavy external asset pipelines and bloated storage footprints.

## Core Philosophy

* **Zero External Assets:** Meshes, skeletal weights, textures, audio waveforms, and vocal formants are synthesized mathematically at runtime or build time.

* **Modular Monolith Architecture:** Every domain lives inside a single cohesive library under clean namespace boundaries (Assembler.*), sharing common math primitives, noise kernels, and buffer structures with zero cross-project overhead.

* **Engine-Agnostic Output:** Generators output raw, standardized data containers (MeshData, vertex/index arrays, 4-bone skinning attributes, and PCM audio buffers) that plug directly into custom DirectX/Vulkan engines, Silk.NET, MonoGame, Unity, or Godot.

* **Parametric & Deterministic:** Every asset is driven by strongly typed definition classes (CharacterDefinition, HeadDefinition, TorsoDefinition, etc.), making runtime customization, character creators, and seed-based variation effortless.

## Architecture (Modular Monolith)


```
text

Assembler/
├── Common/                     # Core MeshData buffers, math helpers, and shared asset containers
├── CharacterBuilder/           # Parametric 3D anime character mesh & skeletal skinning pipeline
│   ├── CharacterDefinitions/   # Strongly typed proportion presets & parameter models
│   └── Geometry/               # Cross-section & spline-based anatomical mesh generators
├── Terrain/                    # [Planned] Noise kernels, erosion simulation, and chunked meshing
├── Textures/                   # [Planned] Procedural PBR maps, noise filters, and cel-shading ramps
├── Audio/                      # [Planned] Real-time DSP synthesis,   procedural foley, and SFX
└── Voice/                      # [Planned] Formant & physical-modeling vocal tract synthesis

Assembler.Test/                 # Standalone Silk.NET + DirectX 11 real-time inspection viewport
```

## Modules & Roadmap


1. `Assembler.CharacterBuilder` *(In Progress)*

Generates full-body, anime-proportioned 3D character meshes complete with area-weighted vertex normals and smooth multi-bone skinning weights.

* Completed:
	* `HeadGenerator` — Asymmetric anime head sculpting with flattened front face planes, tapered chin/jawline, and rounded cranium.
	
	* `NeckGenerator` — Tapered neck geometry anchored inside the skull base with smooth neck-to-head bone weight blending.
	
	* `TorsoGenerator` — Superellipse cross-section torso featuring trapezius shoulder slopes, narrow anime waist, S-curve spine posture, bilateral chest/bust projection, and 3-bone skinning (Spine, Chest, Neck).
	
	* `ArmGenerator` — Parallel-transport (Bishop frame) spline limb generator with deltoid socket embedding, natural A-pose angles, inward-rotated palms, and 4-bone skinning (Chest, UpperArm, Forearm, Hand).
	
	* Male & Female Presets — Built-in `CharacterDefinition.CreateFemale()` and `CharacterDefinition.CreateMale()` factories with full slider overrides.
	
* Up Next:
	* `LegGenerator` — Thigh, knee, calf, and foot generation anchored to the pelvis base.
	* **Facial Geometry** — Stylized anime nose ridge, ears, eye sockets, and irises.
	* **Procedural Hair** — Spline/ribbon-based bangs, side locks, and back hair volume.

2. `Assembler.Terrain` *(Planned)*

* Multi-octave Simplex/Perlin/Worley noise fields and domain warping.
* Hydraulic and thermal erosion passes for natural ridges and valleys.
* Seamless LOD chunk meshing with vertex normals, splat weights, and collision heightmaps.

3. `Assembler.Textures` *(Planned)*

* Deterministic graph-based PBR texture synthesis (Albedo, Normal, Roughness, Ambient Occlusion).

* Anime cel-shading gradient ramps, stylized fabric weaves, and procedural surface grain.

4. `Assembler.Audio` (Planned)

* Pure C# DSP oscillators, filters, envelopes, and resonators.

* Procedural foley synthesis (footsteps, weapon swings, impacts, wind, and UI feedback) parameterized by physical material properties.

5. `Assembler.Voice` *(Planned)*

* Source-filter formant synthesis and physical-modeling vocal tract simulation.

* Expressive, seed-driven character voices, combat grunts, and phoneme-based speech without pre-recorded voice lines.

## Quick Start


### Generating a Character Mesh

```csharp
using Assembler.CharacterBuilder;
using Assembler.CharacterBuilder.CharacterDefinitions;

// Create a preset (or customize individual proportions)
CharacterDefinition definition = CharacterDefinition.CreateFemale();
definition.Torso.BustVolume = 0.025f;
definition.Arm.APoseAngleRadians = 0.95f;

// Generate rigged meshes with bone palette indices
Character character = CharacterBuilder.Generate(
    definition,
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

// Access raw vertex, normal, index, and skinning buffers
float[] headVertices = character.Head.Vertices;
uint[] headIndices = character.Head.Indices;
```

## Running the DirectX 11 Previewer

`Assembler.Test` includes a custom DirectX 11 renderer built on Silk.NET for inspecting generated meshes in real time with camera orbit/pan controls:
```bash
dotnet run --project Assembler.Test
```

## Tech Stack

* **Language:** C# / .NET 10+ (System.Numerics SIMD-accelerated vector/quaternion math)
* **Preview Renderer:** Vulcan (`Assembler.Test`)
* **Dependencies:** Zero third-party runtime dependencies in the core `Assembler` library