# Poly Haven props
Use the original inputs listed by URL + SHA256 in PolyHavenPropsSources.json.
For offline reproduction pick a scratch directory with inputs041/asset_name as
the source directory (use the 'input' paths, including textures/ below each asset).
The existing PolyHavenPropsSources.json supplies metadata and expected SHA-256.
The export creates prop041qa automatically. Run from that scratch directory, with
PROJECT set to the absolute path of this extracted Unity project (any folder name):

    blender -b -t 2 -P "$PROJECT"/ArtSource/PolyHavenPropsConvert.py
    python3 "$PROJECT"/ArtSource/PolyHavenPropsPack.py

The second command requires Pillow and numpy and rewrites
Assets/Scripts/PolyHavenPropsData.cs and this input manifest.
No importer or scripts from the GLTF package are run. Texture samples
are baked to per-vertex colours using original UVs after decimation.
Runtime floats are reconstructed from a 16-bit quantized mesh; the
geometry is appended once per tile generation and does not add a
separate draw call or physics object. Glass is intentionally opaque
and emissive under the batch shader rather than using alpha blending.

## Optional gameplay-distance image with the actual Vector courier
After running the original ExpandedWorldChecks export with final runtime,
compile ArtSource/ExportVectorRouteHazards.cs using the same Unity Mono
and CoreModule/NeonExpress.Runtime.dll references as Tests/run_csharp_checks.sh.
Run its resulting executable with the same mesh export directory, then run
`python3 ArtSource/render_vector_on_route.py <mesh-export-directory>`.
The script uses the actual binary VectorCourier.bytes skinned using
its Sprint_Loop frame 7, actual meshes/placed hazards (Training, then Safe branch),
the settled FollowCamera position, and translated SolarHero/Frontiers
shader cores. No gameplay HUD or postprocessing/dynamic shadow. It is an
OpenGL ES geometry preview, not a Unity or Android screenshot.

## 0.4.2 optional reference GPU shadow proof
Export meshes using the final Ultra runtime with ExpandedWorldChecks (same
directory as above), compile ArtSource/ExportVectorRouteHazards.cs against
that runtime and run the exporter with the mesh directory. Then run:

    python3 ArtSource/render_realtime_shadows.py <mesh-directory> <output-directory>

This draws exactly those exported meshes, including real planned hazards and
the real skinned courier. It renders a 1024² directional depth shadow map,
with receiver-plane bias and one 3×3 PCF filter using bilinear depth
comparisons. It shares the current UltraShadowCore light attenuation mixer,
material emission protection, direction and strength, and 48m distance
of the mobile profile. GLES uses its own orthographic projection and depth
encoding, so its geometric bias differs from Unity's engine-native Light
bias and it is not a shader compilation/benchmark test of Unity. The static
export does not include animated street NPC vertex deformation. The
additional move/light-angle masks are controlled external experiments,
not alleged gameplay frame captures. These tests are renderer-reference
proof of casting/receiving/occlusion geometry; no Android runtime or FPS claim.

## 0.4.3 lava distance audit
Compile ArtSource/ExportLavaVisual.cs against both retained 0.4.2 and new
0.4.3 official Unity runtime assemblies. Run each with a separate output
directory; this produces the authentic lava-first.bin. Export the
final 0.4.3 district meshes and Canyon hazard-2.bin as above.
Use the retained 0.4.2 CanyonLava.shader and its exported mesh as the
control, then use the new source's own shader and mesh:

    python3 ArtSource/render_lava_distance_comparison.py <mesh-dir> <out> <042-CanyonLava.shader> <042-lava-first.bin> <043-lava-first.bin> 720 1280
    python3 ArtSource/render_lava_distance_comparison.py <mesh-dir> <out> <042-CanyonLava.shader> <042-lava-first.bin> <043-lava-first.bin> 360 640
    python3 ArtSource/make_lava_comparison_sheets.py <out>

All comparisons retain the exact same 0.4.3 course and camera, and
render each no-lava control separately. At 30/24 metres sample three
fixed animation phases to avoid a favourable single snapshot. This
counts pixels of red/orange incandescent liquid differing materially
from the bare road, not dark rocks or basalt. Real beam placement is
added at the 30m right-lane bypass to assess obstruction. These are native
resolution OpenGL reference tests (not image resizing, Unity or FPS tests).

### Smoothed-camera extension
The ordinary render_lava_distance_comparison.py panels use the instantaneous
Desired camera target. The two supplemental Lava-Smoothed-* sheets use
actual game RunnerKinematics and Unity's Vector3.SmoothDamp method at 60Hz;
flat floor contacts are modeled, not queried from a CharacterController.
Use the same compile procedure as other ArtSource C# exporters and run
ExportCanyonCameraLane.exe <out>, which writes lava-camera-60hz.csv.
Set NX_CAMERA_CSV=<out>/lava-camera-60hz.csv for both 720 and 360 comparison
runs; run make_lava_camera_sheets.py <out>. This keeps actual ordinary
Right input at chainage 73, center return after 116, and the real beam
geometry. At 13 m/s, camera lags by 1.98m; at 30 m/s stress trace, by 4.56m.
At the 24m normal-speed sample, the beam fully occludes the pool (and the
runner) for both versions; this is intentionally shown as zero pixels.
This external test is not a native player, physics, or camera collision test.

### Passed-beam visibility regression
The latest camera exporter uses actual production
HazardCourse.PassedBeamOcclusion for the exact Beam geometry dimensions and
exports passed_beam_hide in the 60 Hz camera CSV. ExportVectorRouteHazards
also outputs hazard-2-beam-113.bin, identical to the exact subset of
hazard-2.bin. For the separate policy regression, set NX_BEAM_FIX=1 along
with NX_CAMERA_CSV; the old material/mesh retains normal beam rendering,
the new candidate removes only the exact beam subset when the C# test
returns true. The depth shadow pass is always unchanged. Without this
variable the material-only comparison remains valid and separately named.
