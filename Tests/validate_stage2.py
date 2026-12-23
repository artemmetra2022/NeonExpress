"""Additional stage-2 structural audit. This does not substitute for Unity Play Mode."""
from pathlib import Path
import re, json, subprocess, sys
p=Path(__file__).resolve().parents[1]
a=p/'Assets';scene=(a/'Scenes/NeonExpress.unity').read_text(encoding='utf-8')
checks=0
def check(flag,desc):
 global checks
 if not flag:raise AssertionError(desc)
 checks+=1
def field(d,name):
 m=re.search(r'^  '+re.escape(name)+r': \{fileID: (-?\d+)\}',d,re.M)
 check(m is not None,'missing field '+name);return m.group(1)
parts=re.split(r'^--- !u!(\d+) &(-?\d+)\n',scene,flags=re.M)
docs={idx:(int(typ),d) for typ,idx,d in zip(parts[1::3],parts[2::3],parts[3::3])}
meta={f.stem.split('.')[0]:re.search(r'^guid: ([0-9a-f]{32})$',f.read_text(),re.M).group(1) for f in (a/'Scripts').glob('*.cs.meta')}
mono={}
for idx,(typ,d) in docs.items():
 if typ!=114:continue
 guid=re.search(r'm_Script: \{fileID: 11500000, guid: ([0-9a-f]{32})',d).group(1)
 names=[n for n,g in meta.items() if guid==g]
 check(len(names)==1,'missing MonoBehaviour class');mono.setdefault(names[0],[]).append((idx,d))
for n in ('RunSession','StageDirector','RunnerMotor','RunnerInput','RunnerPose','FollowCamera','TransitHud'):
 check(len(mono.get(n,[]))==1,'one scene component '+n)
check(len(mono.get('CitySection',[]))==12,'12 city sections')
get=lambda n:mono[n][0]
root=field(get('RunSession')[1],'m_GameObject')
check(field(get('StageDirector')[1],'m_GameObject')==root,'session and stage director on common root')
check('m_IsActive: 1' in docs[root][1],'active run scene')
player=field(get('RunnerMotor')[1],'m_GameObject')
check(field(get('RunnerInput')[1],'m_GameObject')==player,'input attached to player')
controllers=[d for typ,d in docs.values() if typ==143 and field(d,'m_GameObject')==player]
check(len(controllers)==1,'player physics controller')
check('m_Height: 1.94' in controllers[0] and 'm_Radius: 0.32' in controllers[0],'tested capsule dimensions match scene')
runner_id=get('RunnerMotor')[0]
for n in ('StageDirector','TransitHud','RunnerPose','FollowCamera'):
 check(field(get(n)[1],'runner')==runner_id,'runner binding '+n)
for joint in ('leftHip','rightHip','leftKnee','rightKnee','leftArm','rightArm','leftElbow','rightElbow','body'):
 check(docs[field(get('RunnerPose')[1],joint)][0]==4,'assigned joint '+joint)
# Production lifecycle plumbing: declaration checks and ordered calls; not a runtime test.
def read(n):return (a/'Scripts'/(n+'.cs')).read_text(encoding='utf-8')
course=read('HazardCourse');motor=read('RunnerMotor');session=read('RunSession');director=read('StageDirector');hud=read('TransitHud');inp=read('RunnerInput')
for snippet in ('Capacity=6;','Lanes=3;','FirstPooledRow(runner.Distance)','LocalZ(int row,double worldOffset)','obj.AddComponent<BoxCollider>()','solid.isTrigger=false','obj.AddComponent<HazardMarker>()','runner.Rebased+=OnRebase','runner.Rebased-=OnRebase','HazardGeometry.ColliderCenter(k)','HazardGeometry.ColliderSize(k)','EncounterPlan.At(row,c-1,route)','row%Capacity','Physics.SyncTransforms()','runner.Distance-runner.transform.position.z'):
 check(snippet in course,'pool contract '+snippet)
for snippet in ('gameObject.AddComponent<HazardCourse>()','course.Initialize(runner','course.Refresh()'):
 check(snippet in director,'stage setup '+snippet)
for snippet in ('OnControllerColliderHit','hit.collider.GetComponentInParent<HazardMarker>()','!session.Live','ResetStance(model.Sliding)','session.EndRun(pendingHit.Kind,model.Distance)','Rebased?.Invoke(Cycle)','Physics.OverlapCapsuleNonAlloc(','session.EndRun(obstruction.Kind,model.Distance)'):
 check(snippet in motor,'motor wiring '+snippet)
check(motor.index('model.Contact((flags&CollisionFlags.Below)!=0,(flags&CollisionFlags.Above)!=0')<motor.index('session.EndRun(pendingHit.Kind,model.Distance)'), 'crash freezes actual traveled distance after move/contact')
for snippet in ('Time.timeScale=0','Time.timeScale=1','rules.Begin()','rules.Pause()','rules.Resume()','rules.Crash(kind,distance)','startNextScene=retry','SceneManager.LoadScene','input.Flush()'):
 check(snippet in session,'run lifecycle '+snippet)
for snippet in ('session.BeginRun()','session.PauseRun()','session.ResumeRun()','session.RestartRun()','GUI.Button(','RunPhase.Ready','RunPhase.Running','RunPhase.Paused','RunPhase.Crashed','Screen.safeArea'):
 check(snippet in hud,'UI command '+snippet)
for snippet in ('public void Flush()','suppressTouches=Input.touchCount>0','if(suppressTouches)return frame'):
 check(snippet in inp,'stale gesture rejection '+snippet)
# Manual build contract.
wf=(p/'.github/workflows/android.yml').read_text();ps=(p/'ProjectSettings/ProjectSettings.asset').read_text();ver=(p/'ProjectSettings/ProjectVersion.txt').read_text()
check(re.search(r'^on:\n  workflow_dispatch:\npermissions:',wf,re.M) is not None,'only manual dispatch')
check(not re.search(r'^\s+(push|pull_request|schedule):',wf,re.M),'no automatic charges from repo events')
check(all(re.fullmatch(r'[^@]+@[a-f0-9]{40}(?:\s+#.*)?',line.strip().removeprefix('uses: ')) for line in wf.splitlines() if line.strip().startswith('uses: ')),'actions pinned')
for s in ('unityVersion: 6000.3.29f1','customImage: unityci/editor:ubuntu-6000.3.29f1-android-4.0.0','targetPlatform: Android','androidExportType: androidPackage','lib/arm64-v8a/libil2cpp.so','if-no-files-found: error','name: NeonExpress-Android-ARM64'):
 check(s in wf,'Android build contract '+s)
for key in ('UNITY_LICENSE','UNITY_EMAIL','UNITY_PASSWORD'):
 check(key+': ${{ secrets.'+key+' }}' in wf,'secret references only '+key)
for s in ('bundleVersion: 0.4.3','AndroidBundleVersionCode: 13','AndroidTargetArchitectures: 2','activeInputHandler: 0','Android: 1','defaultScreenOrientation: 0'):
 check(s in ps,'Android settings '+s)
check('6000.3.29f1' in ver,'correct Unity revision')
for f in ('manifest.json','packages-lock.json'):
 check('com.unity.modules.imageconversion' in json.loads((p/'Packages'/f).read_text())['dependencies'],'real Linux PNG capture module')
gate=(a/'Editor'/'StageBuildGate.cs').read_text();check('GetComponentsInChildren<RunSession>' in gate and 'sessions!=1' in gate,'build gate catches missing session')
preview=(p/'.github/workflows/gameplay-preview.yml').read_text()
check(re.search(r'^on:\n  workflow_dispatch:\npermissions:',preview,re.M) is not None,'preview only manual dispatch')
check(not re.search(r'^\s+(push|pull_request|schedule):',preview,re.M),'no automatic preview run')
check(all(re.fullmatch(r'[^@]+@[a-f0-9]{40}(?:\s+#.*)?',line.strip().removeprefix('uses: ')) for line in preview.splitlines() if line.strip().startswith('uses: ')),'preview actions pinned')
for s in ('unityVersion: 6000.3.29f1','targetPlatform: StandaloneLinux64','xvfb-run','-force-glcore','--nx-proof','timeout 1200s','01-ready 02-first-barrier 03-pause 03-balanced-pause 04-result','NeonExpress-Unity-Screenshots'):
 check(s in preview,'real Linux proof contract '+s)
check(re.search(r'timeout (?:150|180|210|240|270|300|900|1200)s xvfb-run',preview) is not None,'bounded preview run')
proof=read('ProofCapture')
for s in ('#if UNITY_STANDALONE_LINUX && !UNITY_EDITOR','RuntimeInitializeOnLoadMethod','--nx-proof','WaitForEndOfFrame','image.ReadPixels','image.EncodeToPNG','session.BeginRun()','session.PauseRun()','session.ResumeRun()','session.RestartRun()','session.HitKind!=HazardKind.Barrier','Application.Quit(0)'):
 check(s in proof,'actual frame harness '+s)
check(not re.search(r'^\s+workflow_call:',wf+preview,re.M),'no implicit workflow chaining')
print('PASS: %d additional stage-2 checks (scene hierarchy, script integration, manual Android workflow); actual engine/UI behavior still requires Play Mode and phone.'%checks)
