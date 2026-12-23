# Vector courier (Neon Express 0.4.1): precise asset provenance

**Original models by Quaternius; CC0 1.0 Universal.** The official author pack
pages explicitly identify both packs as CC0, with free Standard editions:
- Universal Base Characters: https://quaternius.com/packs/universalbasecharacters.html
- Universal Animation Library: https://quaternius.com/packs/universalanimationlibrary.html
- Author's itch.io pages: https://quaternius.itch.io/universal-base-characters and https://quaternius.itch.io/universal-animation-library
- License: https://creativecommons.org/publicdomain/zero/1.0/

The direct free download flow returned the project page again. The **unaltered original
Standard ZIPs** were then retrieved from the explicitly CC0 archive WaviestSun/atelier-packs.
Its immutable README revision states the zip files were unchanged from the official
download. Source data was rebuilt from the two ZIPs below, **not** from an optimized
character from any other project. Both ZIPs' original license/readme are retained here.
We checked the downloaded SHA-256 against the mirror's pinned README and the GitHub
release asset digest. No external scripts, executable, Unity project or paid Source/Pro
pack from those archives is included or executed.

Pinned mirror manifest:
https://github.com/WaviestSun/atelier-packs/blob/d48d10b1d1cd3dbfdbec0acd790cd72ebb1d9154/README.md
(local verbatim in Mirror-README-pinned.md).

| Used archive | Download | Pinned release asset + SHA-256 |
| --- | --- | --- |
| Universal Base Characters[Standard].zip | https://github.com/WaviestSun/atelier-packs/releases/download/packs-2/Universal-Base-Characters-Standard.zip | https://api.github.com/repos/WaviestSun/atelier-packs/releases/assets/694817468 ; fdbf1804c90dfc1ea03e992bff7da2dfd1a79318e13270a660180f9308455f40 |
| Universal Animation Library[Standard].zip | https://github.com/WaviestSun/atelier-packs/releases/download/characters-1/Universal-Animation-Library-Standard.zip | https://api.github.com/repos/WaviestSun/atelier-packs/releases/assets/688020598 ; cc73fc4e495b82958207316596317a3f40b9fa38065bde1027937452da537724 |

Exact archive member paths used:
- Universal Base Characters[Standard]/Base Characters/Godot - UE/Superhero_Male_FullBody.gltf
- Universal Base Characters[Standard]/Base Characters/Godot - UE/Superhero_Male_FullBody.bin
- Same directory: T_Hair_1_BaseColor.png, T_Eye_Brown.png, T_Superhero_Male_Dark.png
- Universal Animation Library[Standard]/Unreal-Godot/UAL1_Standard.glb
  (no-root-motion, **not** UAL1_Standard_RM). Seven clip identities were initially inspected;
  exactly six are actually packed and used, listed below.

Exact member SHA-256: source-members.sha256. The GLTF source names match the
author's original topology/material names Face, Face.001, Sphere.005_Retopology.004;
MI_Hair_1, MI_Eyes, MI_Superhero_Male; source and animation share all 65 names and
their parent ordering. Original ZIP's license texts can be read in Base-License_Standard.txt
and Animation-License.txt; author package readmes in Base-Unreal-Engine-README.txt and
Animation-README.txt. Attribution is voluntary under CC0, preserved here.

## Conversion authored specifically for this project

| Runtime model | Vertices | Triangles | Bones | Source |
|---|---:|---:|---:|---|
| Vector, Ultra | 9,155 | 15,122 | 65 | Original CC0 Superhero_Male_FullBody + our original sport suit paint, shoes, pack and badges |
| Vector, Balanced | 4,829 | 9,635 | 65 | Spatial clustering (0.014m), preserving dominant bone/material classes, duplicate/collapsed triangles removed |

All previous courier models are untouched by this asset. Unity uses one SkinnedMeshRenderer
for Vector. Four sorted skin weights per vertex, one material, mesh bind matrices preserved
through handedness conversion. No root-motion displacement is applied to gameplay. Original
CC0 animated source rotations are retargeted as target-rest × source-rest-inverse ×
animated rotation, keeping original model segment lengths; pelvis delta is retained.
Clip samples at approximately 30 Hz are interpolated in Unity. Real motion is still controlled
by RunnerMotor and collision capsule. Ground visual bounds are precomputed from the actual
posed skin; roll representation is vertically capped to fit the 0.82m gameplay capsule.

| Runtime state | Actual CC0 animation name | Duration, samples |
|---|---|---|
| Depot idle | Idle_Loop | 2.5 s, 76 |
| Sprint | Sprint_Loop | 0.667 s, 22 |
| Takeoff | Jump_Start | 1.333 s, 42 |
| Airborne loop | Jump_Loop | 2.5 s, 76 |
| Landing | Jump_Land | 1.267 s, 39 |
| Slide / tucked roll | Roll | 1.467 s, 46 |

Binary resource VectorCourier.bytes: 1,526,683 bytes; SHA-256
77d57ba1a7fab34e7eaf354ab97acbcd3d52e275c9c66c61e6666a63b4a86e77.

Reproducibility: the original authored script ArtSource/make_vector.py reads **only**
the listed data members. Extract them into source/raw with their original file names,
install NumPy, Pillow and SciPy, then run that script from project root. It regenerates
the Unity resource and CPU-skinned PLY frame previews. ArtSource/render_vector.py is the
original independent Blender preview script. Those images are offline renders of the actual
runtime mesh/animation samples, **not Unity PlayMode screenshots or Android benchmarks**.
The standalone Tests/VectorCourierChecks.py validates binary structure, original bind matrices,
non-degenerate geometry, stable sorted bone weights, clip names, all driven frame samples,
and bounds from CPU skinning. The runtime has been compiled against official Unity 6000.3.29f1
assemblies; actual editor gameplay and real iQOO performance must be independently measured.

## Transition grounding refinement

VectorCourierAnchors.bytes: 6,648 bytes; SHA-256
2158f8a3d1e8d87ce23662836da83d83f36540bf89a2f5ad1076051f488559a5.
It stores 108 Ultra and 99 Balanced exact weighted mesh vertices, selected as extremes
by the project's original ArtSource/make_vector_anchors.py from real source poses and
crossfades. The runtime calculates bone-global matrices in rig-local coordinates only
during the short blend and roll, and computes those vertices' actual weighted height.
No per-frame BakeMesh, full vertex deformation on CPU, hierarchy traversal, or allocations.
An exact independent 264-pose sprint-to-roll review grid per LOD
(Tests/VectorTransitionChecks.py) found largest unrepresented extreme 0.00003942 m,
no sinking, at most 0.008 m visible floating (including intentional clearance),
and no 0.82m capsule height overrun. 1,716 additional held-out transitions per LOD
had largest unrepresented extreme 0.001858 m, no sinking, ≤0.008 m clearance,
and no capsule overrun. These are CPU numerical checks, not Android FPS measurements.

The depot idle uses unscaled time (the game is paused there); gameplay Paused/Crashed
freeze the actual pose and only permit LOD updates. Ground shoe heel, ball and all 16
requested shadow contact points come directly from the animated rig. The front and rear
PNG previews show real asset mesh and animation samples in the external Blender renderer;
the final project still requires a genuine licensed Unity/phone test for PlayMode evidence.
