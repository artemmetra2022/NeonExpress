"""Verify the Android build/rate integration, not Android device performance."""
from pathlib import Path
import re
r=Path(__file__).resolve().parents[1]
def read(n):return (r/n).read_text()
def compact(n):return ''.join(read(n).split())
policy=compact('Assets/Scripts/FrameRatePolicy.cs')
assert 'Application.targetFrameRate=Target;' in policy and 'PlayerPrefs.Save();' in policy
assert 'Screen.currentResolution.refreshRateRatio' in policy and 'Hertz(r.numerator,r.denominator)' in policy
assert 'Application.targetFrameRate=60;' not in compact('Assets/Scripts/StageDirector.cs')
assert 'OnApplicationPause(boolpaused){if(!paused)FrameRatePolicy.Reapply();}' in compact('Assets/Scripts/StageDirector.cs')
assert '\n  androidUseSwappy: 1\n' in read('ProjectSettings/ProjectSettings.asset') and 'PlayerSettings.Android.optimizedFramePacing' in read('Assets/Editor/StageBuildGate.cs')
assert all(x not in policy for x in ('Time.timeScale=', 'Time.fixedDeltaTime=', 'QualitySettings.antiAliasing=','Screen.SetResolution('))
assert 'QualitySettings.antiAliasing=Ultra?4:2;' in compact('Assets/Scripts/VisualProfile.cs')
hud=compact('Assets/Scripts/TransitHud.cs')
assert 'FrameRatePolicy.Set(' in hud and 'FrameRatePolicy.ReadPanelHz()' in hud
assert 'frames.Fps.ToString(' in hud and 'frames.P95Milliseconds.ToString(' in hud
assert '30/60/120targetrequestsandpreferencereload' in compact('Assets/Scripts/ProofCapture.cs')
assert "grep -F '[NX proof] 30/60/120 target requests and preference reload'" in read('.github/workflows/gameplay-preview.yml')
print('PASS: target controls/Hz/real frame sample wiring, Android Swappy gate, no cap override/physics/MSAA change, and manual Player CI contract.')
