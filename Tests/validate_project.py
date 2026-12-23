"""Offline source-integrity checks; run from the project root (stdlib Python 3)."""
import re,json,math,sys
from pathlib import Path
p=Path(__file__).resolve().parents[1]
a=p/'Assets';s=(a/'Scenes/NeonExpress.unity').read_text(encoding='utf-8')
def match(s,p):return re.search(p,s,re.M)
def check(v,m):
 if not v:raise AssertionError(m)
assets={}
for f in a.rglob('*'):
 if f.suffix=='.meta':continue
 meta=Path(str(f)+'.meta');check(meta.exists(),'no meta: '+str(f))
 gid=match(meta.read_text(),r'^guid: ([0-9a-f]{32})$').group(1)
 check(gid not in assets,'duplicate asset id');assets[gid]=f
entries={};parts=re.split(r'^--- !u!(\d+) &(-?\d+)\n',s,flags=re.M)
for k in range(1,len(parts),3):
 typ,idx,d=parts[k:k+3];check(idx not in entries,'duplicate scene id');entries[idx]=(int(typ),d)
for typ,d in entries.values():
 for token in re.findall(r'\{fileID: [^}]+\}',d):
  fid=match(token,r'fileID: (-?\d+)').group(1);gid=match(token,r'guid: ([0-9a-f]+)')
  if gid:check(gid.group(1) in assets or gid.group(1)=='0000000000000000e000000000000000','missing external reference '+token)
  else:check(fid=='0' or fid in entries,'missing scene reference '+token)
for idx,(typ,d) in entries.items():
 if typ==1:
  for cid in re.findall(r'- component: \{fileID: (\d+)\}',d):
   check(f'm_GameObject: {{fileID: {idx}}}' in entries[cid][1],'component ownership')
 if typ==4:
  for kid in re.findall(r'^  - \{fileID: (\d+)\}',d,re.M):
   check('m_Father: {fileID: '+idx+'}' in entries[kid][1],'transform parent')
scripts={p.name:g for g,p in assets.items() if p.suffix=='.cs'}
bindings={'RunnerMotor.cs':1,'RunnerInput.cs':1,'RunnerPose.cs':1,'FollowCamera.cs':1,'StageDirector.cs':1,'TransitHud.cs':1,'CitySection.cs':12}
for f,count in bindings.items():check(s.count('m_Script: {fileID: 11500000, guid: '+scripts[f])==count,'binding '+f)
getfield=lambda d,name: match(d,r'^  '+name+r': \{fileID: (\d+)\}').group(1)
for idx,(typ,d) in entries.items():
 if typ!=114:continue
 if '  runner: ' in d:check(scripts['RunnerMotor.cs'] in entries[getfield(d,'runner')][1],'motor binding')
 if scripts['RunnerPose.cs'] in d:
  for field in ('leftHip','rightHip','leftArm','rightArm','body'):check(entries[getfield(d,field)][0]==4,'limb binding')
b=(p/'ProjectSettings/EditorBuildSettings.asset').read_text();check('enabled: 1' in b and 'Assets/Scenes/NeonExpress.unity' in b and next(g for g,f in assets.items() if f.name=='NeonExpress.unity') in b,'start scene')
ps=(p/'ProjectSettings/ProjectSettings.asset').read_text()
for field in ('AndroidTargetArchitectures: 2','activeInputHandler: 0','Android: 1','defaultScreenOrientation: 0'):check(field in ps,field)
for f in a.rglob('*.mat'):
 for g in re.findall(r'guid: (\w+)',f.read_text()):check(g in assets,'material shader')
for f in ['manifest.json','packages-lock.json']:
 check('com.unity.modules.physics' in json.loads((p/'Packages'/f).read_text())['dependencies'],'physics package')
wf=(p/'.github/workflows/android.yml').read_text()
check(re.search(r'^on:\n  workflow_dispatch:\npermissions:',wf,re.M),'manual-only workflow')
check(all(x in wf for x in ('androidPackage','if-no-files-found: error','arm64-v8a/libil2cpp.so','UNITY_LICENSE','NeonExpress-Android-ARM64')),'Android workflow')
check('push:' not in wf and 'pull_request:' not in wf,'unexpected automatic trigger')
print('PASS: %d scene documents, %d unique asset/folder GUIDs, all graph/component/material/build links resolved.'%(len(entries),len(assets)))

