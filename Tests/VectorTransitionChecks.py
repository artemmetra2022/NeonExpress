"""Reproduce the reviewer's exact sprint-to-roll grid using actual runtime skin anchors."""
from pathlib import Path
src=Path(__file__).resolve().parents[1]/'ArtSource/make_vector_anchors.py'
env={'__file__':str(src)}
exec(src.read_text().split('# Source frames')[0],env)
np=env['np'];struct=env['struct'];root=env['root'];meshes=env['meshes'];clips=env['clips'];mix=env['mix'];matrices=env['matrices'];yy=env['yy']
f=open(root/'Assets/Resources/VectorCourierAnchors.bytes','rb')
assert struct.unpack('<ii',f.read(8))==(0x56434131,2)
adt=np.dtype([('pos','<f4',(3,)),('jb','u1',(4,)),('w','<f4',(4,))])
run,rb=clips['Sprint_Loop'];roll,ob=clips['Roll']
for l,v in enumerate(meshes):
 n,count=struct.unpack('<ii',f.read(8));assert n==len(v);anchors=np.frombuffer(f.read(count*adt.itemsize),adt)
 assert np.all(anchors['w'][:,:-1]>=anchors['w'][:,1:]);assert np.max(abs(anchors['w'].sum(1)-1))<2e-6
 # Every anchor is an exact original mesh vertex with the exact source bone/weight pair.
 raw={(x['pos'].tobytes(),x['jb'].tobytes(),x['w'].tobytes()) for x in v}
 assert all((a['pos'].tobytes(),a['jb'].tobytes(),a['w'].tobytes()) in raw for a in anchors)
 sink=0;air=0;cap=0;miss=0;cases=0
 for r in range(len(run)):
  for t in np.arange(0,.102,.0085):
   k=min(1.,t*12);p=(.27+.49*t/.72)*(len(roll)-1);j=int(p);frac=p-j
   dst=mix(roll[j],roll[j+1],frac);a=mix(run[r],dst,k);s=matrices(a)
   full=yy(s,v);actual=yy(s,anchors);lo=actual.min()-.002;hi=actual.max()+.002
   scale=min(1,.80/max(.20,hi-lo));yf=(full-lo)*scale+.006
   sink=min(sink,float(yf.min()));air=max(air,float(yf.min()));cap=max(cap,float(yf.max()-.82));miss=max(miss,float(actual.min()-full.min()),float(full.max()-actual.max()));cases+=1
 print('LOD',l,'anchors',count,'review-grid cases',cases,'max unrepresented extrema',miss,'floor sink m',sink,'float m',air,'capsule overrun m',cap)
 assert sink>=-.008 and air<=.011 and cap<=.005
assert not f.read()
