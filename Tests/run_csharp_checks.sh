#!/usr/bin/env bash
# Optional Linux CLI QA on the real project. Usage: UNITY_EDITOR_ROOT=/path/to/Editor bash Tests/run_csharp_checks.sh
set -euo pipefail
cd "$(dirname "$(readlink -f "$0")")/.."
P="$PWD"; O="$(mktemp -d)"; U="${UNITY_EDITOR_ROOT:?Set UNITY_EDITOR_ROOT to a Unity 6000.3.29f1 Linux Editor directory}/Data"; M="$U/MonoBleedingEdge"
mono="$M/bin-linux64/mono"; mcs="$M/lib/mono/4.5/mcs.exe"; nm="$U/Managed/UnityEngine/UnityEngine"
aa=(-langversion:latest -r:"$M/lib/mono/4.8-api/Facades/netstandard.dll")
for m in CoreModule IMGUIModule InputLegacyModule PhysicsModule TextRenderingModule ParticleSystemModule; do aa+=(-r:"$nm.$m.dll"); done
"$mono" "$mcs" "${aa[@]}" -target:library -out:$O/NeonExpress.Runtime.dll "$P"/Assets/Scripts/*.cs
"$mono" "$mcs" "${aa[@]}" -r:"$nm.ImageConversionModule.dll" -define:UNITY_STANDALONE_LINUX -target:library -out:$O/NeonExpress.Linux.Runtime.dll "$P"/Assets/Scripts/*.cs
"$mono" "$mcs" "${aa[@]}" -r:"$U/Managed/UnityEngine/UnityEditor.CoreModule.dll" -r:$O/NeonExpress.Runtime.dll -target:library -out:$O/NeonExpress.Editor.dll "$P"/Assets/Editor/*.cs
printf 'PASS: editor, common runtime and Linux capture compile against official Unity DLLs.\n'
for t in StreetLifeChecks FrameDiagnosticsChecks SilverlineChecks GaitVisualChecks RibbonChecks ChapterGeometryChecks NightChapterChecks MotionChecks DistrictChecks HazardChecks HazardPoolChecks EncounterChecks Stage3Checks ForkGantryChecks SolarDistrictChecks SolarBalanceChecks HudLayoutChecks SolarHeroChecks; do
 if [ -f "$P/Tests/$t.cs" ]; then
 "$mono" "$mcs" -langversion:latest -r:"$M/lib/mono/4.8-api/Facades/netstandard.dll" -r:"$nm.CoreModule.dll" -r:$O/NeonExpress.Runtime.dll -out:$O/$t.exe "$P"/Tests/$t.cs
 (cd "$P"; MONO_PATH="$U/Managed/UnityEngine:$O" "$mono" "$O/$t.exe")
 fi
done
# The proof route selector only exists in the conditional Linux player assembly.
# Test that actual selector and curved-world movement without placing proof code in Android.
"$mono" "$mcs" -langversion:latest -r:"$M/lib/mono/4.8-api/Facades/netstandard.dll" -r:"$nm.CoreModule.dll" -r:"$O/NeonExpress.Linux.Runtime.dll" -out:"$O/ProofTourChecks.exe" "$P/Tests/ProofTourChecks.cs"
(cd "$P"; MONO_PATH="$U/Managed/UnityEngine:$O" "$mono" "$O/ProofTourChecks.exe")
python3 "$P"/Tests/validate_project.py
python3 "$P"/Tests/validate_stage2.py
python3 "$P"/Tests/validate_stage3.py
python3 "$P"/Tests/check_silverline_art.py
python3 "$P"/Tests/ManifestChecks.py


printf "Temporary test assemblies: %s\n" "$O"
