# Assembler

**Assembler** is a deterministic, pure-math procedural asset synthesis library written in modern C#. Inspired by classic demoscene techniques, its goal is to generate every core asset a game engine requires—from rigged 3D anime characters and terrains to textures, sound effects, and synthesized voices—directly from code, eliminating heavy external asset pipelines and bloated storage footprints.

## Core Philosophy

* **Zero External Assets:** Meshes, skeletal weights, textures, audio waveforms, and vocal formants are synthesized mathematically at runtime or build time.

* **Modular Monolith Architecture:** Every domain lives inside a single cohesive library under clean namespace boundaries (`Assembler.*`), sharing common math primitives, noise kernels, and buffer structures with zero cross-project overhead.

* **Engine-Agnostic & Zero-Allocation Runtime:** Generators output raw, standardized data containers (`MeshData`, vertex/index arrays, 4-bone skinning attributes, and `Span<Matrix4x4>` skinning matrices) that plug directly into custom DirectX/Vulkan engines (`Vulcan`), Unity, Godot, or MonoGame with zero per-frame GC allocations.

* **Native AOT Ready:** Built strictly with `System.Numerics` SIMD math, `Span<T>`, and zero reflection or runtime code generation, compiling cleanly under `PublishAot=true`.

* **Parametric & Deterministic:** Every asset is driven by strongly typed definition classes (`CharacterDefinition`, `HeadDefinition`, `TorsoDefinition`, `ArmDefinition`, `LegDefinition`), making runtime customization, character creators, and seed-based variation effortless.

## Architecture (Modular Monolith)

```text
Assembler/
├── Common/                     # Core MeshData buffers, math helpers, and shared asset containers
├── CharacterBuilder/           # Parametric 3D anime character mesh & skeletal skinning pipeline
│   ├── CharacterDefinitions/   # Strongly typed proportion presets & parameter models
│   └── Geometry/               # Cross-section & spline-based anatomical mesh generators
├── Terrain/                    # [Planned] Noise kernels, erosion simulation, and chunked meshing
├── Textures/                   # [Planned] Procedural PBR maps, noise filters, and cel-shading ramps
├── Audio/                      # [Planned] Real-time DSP synthesis, procedural foley, and SFX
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
	
	* `LegGenerator` — Spline-based thigh, knee, calf, ankle, and flat-soled foot generator anchored into the pelvis base with 4-bone skinning (Spine, Thigh, Shin, Foot).
	
	* `SkeletonGenerator` & `CharacterBoneMap` — Automatic 16-joint skeletal hierarchy generation with world-space bind positions and InverseBindMatrices.
	
	* `CharacterPose` **& Forward Kinematics** — Zero-allocation EvaluateWorldTransforms and EvaluateSkinningMatrices (Span<Matrix4x4>) plus built-in poses (CreateNaturalIdle).
	
	* `MeshSkinning` & `CombineBodyMesh()` — Single-draw-call mesh batching and zero-allocation Span<float> CPU skinning fallback alongside GPU skinning output.
	
	* **Male & Female Presets** — Built-in `CharacterDefinition.CreateFemale()` and `CharacterDefinition.CreateMale()` factories with full slider overrides.
	
* Up Next:
	* **Facial Geometry** (`FaceGenerator`) — Stylized anime nose ridge, ears, eye sockets, and layered iris/highlight meshes.
	
	* **Procedural Hair** (`HairGenerator`) — Spline/ribbon-based bangs, side locks, and back hair volume.
	
	* **Procedural Clothing** (`OutfitGenerator`) — Body-conforming shirts, skirts, sleeves, and pants.

2. `Assembler.Terrain` *(Planned)*

* Multi-octave Simplex/Perlin/Worley noise fields and domain warping.
* Hydraulic and thermal erosion passes for natural ridges and valleys.
* Seamless LOD chunk meshing with vertex normals, splat weights, and collision heightmaps.

3. `Assembler.Textures` *(Planned)*

* Deterministic graph-based PBR texture synthesis (Albedo, Normal, Roughness, Ambient Occlusion).

* Anime cel-shading gradient ramps, stylized fabric weaves, and procedural surface grain.

4. `Assembler.Audio` *(Planned)*

* Pure C# DSP oscillators, filters, envelopes, and resonators.

* Procedural foley synthesis (footsteps, weapon swings, impacts, wind, and UI feedback) parameterized by physical material properties.

5. `Assembler.Voice` *(Planned)*

* Source-filter formant synthesis and physical-modeling vocal tract simulation.

* Expressive, seed-driven character voices, combat grunts, and phoneme-based speech without pre-recorded voice lines.

## Quick Start


### Generating & Posing a Character Mesh

```csharp
using System.Numerics;
using Assembler.CharacterBuilder;
using Assembler.CharacterBuilder.CharacterDefinitions;
using Assembler.Common;

// 1. Create a Male or Female preset (and customize individual proportions)
CharacterDefinition definition = CharacterDefinition.CreateFemale();
definition.Torso.BustVolume = 0.025f;
definition.Arm.APoseAngleRadians = 0.95f;

// 2. Generate rigged meshes + 16-bone skeleton
Character character = CharacterBuilder.Generate(definition);

// 3. Batch all 7 body parts into a single GPU-skinnable draw call
MeshData fullBodyMesh = character.CombineBodyMesh();

// 4. Evaluate Forward Kinematics (FK) skinning matrices with zero heap allocations
CharacterPose pose = CharacterPose.CreateNaturalIdle(character.BoneMap);
Span<Matrix4x4> skinningMatrices = stackalloc Matrix4x4[character.Skeleton.BoneCount];
character.Skeleton.EvaluateSkinningMatrices(pose, skinningMatrices);

// Option A: GPU Skinning (Recommended — upload matrices directly to your shader constant buffer)
renderer.SetBoneMatrices(skinningMatrices);
renderer.Draw(fullBodyMesh, model, projection);

// Option B: Zero-Allocation CPU Skinning Fallback (for renderers without skinning shaders)
Span<float> deformedVertices = stackalloc float[fullBodyMesh.Vertices.Length];
Span<float> deformedNormals = stackalloc float[fullBodyMesh.Normals!.Length];
MeshSkinning.ApplySkinning(fullBodyMesh, skinningMatrices, deformedVertices, deformedNormals);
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