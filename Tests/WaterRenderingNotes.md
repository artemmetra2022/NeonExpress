# Solar Coast Studio — water and atmosphere QA

The new water is evaluated by the same game `TransitEnamel.shader` on the **actual water mesh** (`alpha` tag 103, upward faces, coastal elevation −2.61 m). It is an opaque analytic approximation of optical transmission, not a second camera or screen-space refraction pass. No external texture, fake ocean overlay, or extra geometry is needed for water.

- Continuous bathymetry from the actual interpolated beach edge. Beer–Lambert attenuation of three wavelengths with Snell's transmission-angle correction produces visible sand in shallow water and a continuous deeper blue/green body. The previous discrete polygon palette is not the final water color.
- Schlick Fresnel for water F0=0.02037 (IOR 1.333); GGX distribution with geometry terms produces a directional warm sunlight trail aligned to the common Solar sun vector and dynamic shadow direction. There is no uniform glitter overlay.
- Three large crossing, bent swells with analytically differentiated normals, stochastic wind-ripple derivatives, near-shore breakers/swash, shallow caustics and foam. Small normal detail is faded by fragment footprint and distance; integer harmonics and periodic value noise repeat across the 384 m floating-origin cycle.
- New atmospheric gradient, low grouped cumulus with displaced density light/shade, high thin cirrus, soft distant headlands and reduced horizon contrast. Ultra adds fine detail and animated water; Balanced keeps cheaper wave/sky branches and static phase. Its optimized profile avoids fine stochastic normal gradients, one coarse wave, an extra seabed sample and several cloud/sky density evaluations. Two Ultra EGL reference frames before and after this Balanced-only optimization were compared byte-for-byte, with identical JPEG SHA-256 values (shore `bde17193b4989685ad0303aa0da85a692a9a56a60eba2047270efd7a6887d523`, panorama `7372e1681bc82f0beeefd8980b8738b21f9c56da98b63e6fbb3a9891a844e222`).

## Optional standalone diagnostic

Run `python3 Tests/WaterShaderChecks.py` if NumPy and ModernGL with EGL are available. It executes the actual `NightglassCore.cginc` and `SolarWaterCore.cginc` math via HLSL-to-GLSL scalar/vector aliases; this is **not the Unity renderer, Android profiling, or a measured frame rate**.

Verified on the cloud software EGL device:

- Fresnel response monotonic to grazing and the authored shoreline repeats within 0.000002 m over a 384 m origin shift.
- GGX response in mirrored sun direction ~0.83654 versus opposite geometry ~0.0000467.
- Same water shading after a 384 m rebase: mean absolute channel difference ~0.00000188, worst ~0.0000547 (normalized color space).
- Temporal change over 1/60 s: close region mean ~0.000885, distant region ~0.000105 (about 8.4 times less); over 0.5 s, the close region varies by ~0.024. Thus visible movement without an abrupt far-water shimmer target. These are deterministic shader sample measurements, not display refresh measurements.
- Balanced and Ultra ocean, both sky variants: finite color values in the display gamut.

The game HLSL core was additionally compiled to Vulkan 1.1 SPIR-V with the `libdxcompiler` supplied by official Unity Editor 6000.3.29f1; water, sky, Balanced and integrated Ultra/material test entry points passed with warnings treated as errors. ShaderLab import and real GPU/device behavior still require a licensed Unity build.

The full release with the additional daylight canopy shader was separately recompiled with Unity-bundled DXC (Vulkan 1.1); the large byte counts above reflect particular standalone shader harnesses, not a Unity driver instruction count or benchmark.
