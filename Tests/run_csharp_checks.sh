#!/usr/bin/env bash
# Optional Linux CLI QA on the real project. Usage: UNITY_EDITOR_ROOT=/path/to/Editor bash Tests/run_csharp_checks.sh
set -euo pipefail
cd "$(dirname "$(readlink -f "$0")")/.."
P="$PWD"; O="$(mktemp -d)"; U="${UNITY_EDITOR_ROOT:?Set UNITY_EDITOR_ROOT to a Unity 6000.3.29f1 Linux Editor directory}/Data"; M="$U/MonoBleedingEdge"
mono="$M/bin-linux64/mono"; mcs="$M/lib/mono/4.5/mcs.exe"; nm="$U/Managed/UnityEngine/UnityEngine"
aa=(-langversion:latest -r:"$M/lib/mono/4.8-api/Facades/netstandard.dll")
for m in CoreModule IMGUIModule InputLegacyModule PhysicsModule TextRenderingModule ParticleSystemModule; do aa+=(-r:"$nm.$m.dll"); done
"$mono" "$mcs" "${aa[@]}" -target:library -out:$O/NeonExpress.Runtime.dll "$P"/Assets/Scripts/*.cs
"$mono" "$mcs" "${aa[@]}" -r:"$nm.ImageConversionModule.dll" -define:UNITY_STANDALONE_LINUX,UNITY_STANDALONE -target:library -out:$O/NeonExpress.Linux.Runtime.dll "$P"/Assets/Scripts/*.cs
"$mono" "$mcs" "${aa[@]}" -r:"$U/Managed/UnityEngine/UnityEditor.CoreModule.dll" -r:$O/NeonExpress.Runtime.dll -target:library -out:$O/NeonExpress.Editor.dll "$P"/Assets/Editor/*.cs
"$mono" "$mcs" "${aa[@]}" -define:UNITY_ANDROID -target:library -out:$O/NeonExpress.Android.Runtime.dll "$P"/Assets/Scripts/*.cs
printf 'PASS: editor, common/Android runtime and Linux capture compile against official Unity DLLs.\n'
for t in PassedOccluderChecks CanyonSilhouetteChecks LavaVisualChecks LavaChecks StreetMotionChecks RealtimeShadowChecks RegionalLodChecks RailAssetChecks PolyHavenPropsChecks ExpandedWorldChecks FrontiersChecks GadgetChecks FrameRatePolicyChecks StreetLifeChecks StreetStoryChecks FrameDiagnosticsChecks SilverlineChecks GaitVisualChecks RibbonChecks ChapterGeometryChecks NightChapterChecks MotionChecks DistrictChecks HazardChecks HazardPoolChecks EncounterChecks Stage3Checks ForkGantryChecks SolarDistrictChecks SolarBalanceChecks HudLayoutChecks SolarHeroChecks; do
 if [ -f "$P/Tests/$t.cs" ]; then
 "$mono" "$mcs" -langversion:latest -r:"$M/lib/mono/4.8-api/Facades/netstandard.dll" -r:"$nm.CoreModule.dll" -r:$O/NeonExpress.Runtime.dll -out:$O/$t.exe "$P"/Tests/$t.cs
 (cd "$P"; MONO_PATH="$U/Managed/UnityEngine:$O" "$mono" "$O/$t.exe")
 fi
done
# The proof route selector only exists in the conditional Linux player assembly.
# Test that actual selector and curved-world movement without placing proof code in Android.
for proof in ProofTourChecks LavaFarProofChecks; do
 "$mono" "$mcs" -langversion:latest -r:"$M/lib/mono/4.8-api/Facades/netstandard.dll" -r:"$nm.CoreModule.dll" -r:"$O/NeonExpress.Linux.Runtime.dll" -out:"$O/$proof.exe" "$P/Tests/$proof.cs"
 (cd "$P"; MONO_PATH="$U/Managed/UnityEngine:$O" "$mono" "$O/$proof.exe")
done
python3 "$P"/Tests/validate_project.py
python3 "$P"/Tests/validate_stage2.py
python3 "$P"/Tests/validate_stage3.py
python3 "$P"/Tests/check_silverline_art.py
python3 "$P"/Tests/ManifestChecks.py
python3 "$P"/Tests/check_frame_rate.py


printf "Temporary test assemblies: %s\n" "$O"
python3 "$P"/Tests/check_frontiers_integration.py

if python3 -c "import numpy,scipy" 2>/dev/null; then python3 "$P/Tests/VectorCourierChecks.py"; python3 "$P/Tests/VectorTransitionChecks.py"; else printf "SKIP: optional detailed binary skin audit requires numpy and scipy.\n"; fi

if [[ "${NX_CHECK_GLES:-0}" = 1 ]]; then LIBGL_ALWAYS_SOFTWARE=1 python3 "$P/Tests/CanyonSkyChecks.py"; fi
