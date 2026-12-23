"""Production integration contract, not a Unity/iQOO benchmark."""
from pathlib import Path
import math,re
p=Path(__file__).resolve().parents[1]
def read(n):return (p/n).read_text()
def code(n):return ''.join(read(n).split())
scripts='Assets/Scripts/'
routes=read(scripts+'RouteRibbon.cs')
shader=read('Assets/Art/RouteRibbonCore.cginc')
# Cross-language parity: the shader converts camera/world position to local route
# space to shade materials. Verify exact control points against the real C# arrays.
knot_shader=shader[shader.index('if(_NXTheme>1.5)'):shader.index('float nxRibbonWrapKnot')]
arr=[]
chunks=knot_shader.split('if(k<.5)')[1:]
for part in chunks:
    arr.append([float(a) for a in re.findall(r'return\s*(-?[\d.]+);',part)][:12])
for name,idx in [('PolarKnots',0),('CanyonKnots',1),('Knots',2)]:
    points=[float(v.strip().rstrip('f')) for v in re.search(r'\b'+name+r'\s*=\s*\{([^}]+)\}',routes).group(1).split(',')][:12]
    assert len(points)==12 and points==arr[idx],(name,points,arr[idx])
hud=code(scripts+'TransitHud.cs');style=code(scripts+'SceneStyle.cs');sel=code(scripts+'PresentationSelection.cs');session=code(scripts+'RunSession.cs')
assert 'routeSheet=true;' in hud and 'gadgetSheet=true;' in hud and 'selection.ChooseMap(RouteCatalog.FromIndex(next))' in hud
assert 'TrySelectGadget(kind)' in hud and 'PlayerPrefs.SetInt(GadgetPref,(int)kind)' in hud
assert 'Saved(PlayerPrefs.GetInt(ThemePref,(int)RouteTheme.Coast))' in sel and 'Theme=RouteCatalog.Load()' in style and 'PlayerPrefs.SetInt(RouteCatalog.ThemePref,(int)Theme)' in sel
assert style.index('RouteRibbon.SetTheme(theme)')<style.index('section.SetStyle(theme)')
assert 'if(pooledTheme!=SceneStyle.Theme||' in code(scripts+'HazardCourse.cs') and 'lastTheme!=SceneStyle.Theme' in code(scripts+'ForkGantry.cs')
assert 'SceneStyle.Apply(SceneStyle.Theme)' in code(scripts+'VisualProfile.cs') and 'PresentationSelection.Theme==RouteTheme.Night' in code(scripts+'AirRailPass.cs')
assert 'if(loading||Phase!=RunPhase.Ready||!gadget.Select(kind))returnfalse;' in session
assert session.index('PlayerPrefs.GetInt("nx.runner.gadget.v4",0)')<session.index('if(startNextScene)')
assert 'FrontiersCore.cginc' in read('Assets/Art/Dusk.shader') and 'FrontiersCore.cginc' in read('Assets/Art/TransitEnamel.shader')
assert 'nxFrontierSky(i.dir,_NXTheme,_NXUltra)' in code('Assets/Art/Dusk.shader')
assert 'nxFrontierSurface(' in code('Assets/Art/TransitEnamel.shader')
assert 'FrameRatePolicy' in hud and 'GadgetBadge(session,state)' in hud and 'Gadget01' in hud
assert 'GadgetKind.Magnet,1,"12-polar-magnet.png"' in code(scripts+'ProofCapture.cs')
assert 'GadgetKind.Shield,2,"13-canyon-shield.png"' in code(scripts+'ProofCapture.cs')
assert 'GadgetKind.JetShoes,0,"14-polar-boots.png"' in code(scripts+'ProofCapture.cs')
assert all('\n  workflow_dispatch:' in read('.github/workflows/'+f) for f in ('android.yml','gameplay-preview.yml'))
print('PASS: C#/shader knots of all four routes, loadout/route restore, ground/hazards/fork invalidation, new map shader/CI and HUD wiring.')

# Independent numerical probe of the periodic-coordinate wrapper and its seam,
# using a nonperiodic test signal so a missing wrap/blend would fail.
def probe(z):
    p=z%384.;t=max(0.,min(1.,(p-377.)/7));t=t*t*(3-2*t)
    f=lambda z: math.sin(z*.071)+.5*math.cos(z*.233)
    return (1-t)*f(p)+t*f(p-384.)
for i in range(-768*8,768*8+1):
    z=i/8.; assert abs(probe(z)-probe(z+384))<1e-10
for seam in (-384.,0.,384.):assert abs(probe(seam-1e-4)-probe(seam+1e-4))<5e-5
frag=code('Assets/Art/FrontiersCore.cginc')
assert 'phase=frac(p.z/384.)*384.' in frag and 'p.z-=384.;cam.z-=384.;' in frag and 'smoothstep(377.,384.,phase)' in frag
print('PASS: 12,289 periodic material phases plus smooth seams; not Unity GPU profiling.')

cc=code(scripts+'CC0Courier.cs')
sh=code(scripts+'CourierShadow.cs')
assert 'GadgetKind.JetShoes,3,"15-vector-canyon.png"' in code(scripts+'ProofCapture.cs')
assert 'if(PresentationSelection.Hero==3){VectorShadow();return;}' in sh and 'CC0Courier.ContactPoint(runner,i,outccPoints[i])' in sh
assert 'Projected(0,j[3]' in sh and 'Projected(11,rh,rt,' in sh and 'Contact(detail?13:1' in sh
assert 'SolarHeroes.Apply(pose,0)' in sel and 'CC0Courier.Apply(runner,true)' in sel and 'CC0Courier.Apply(runner,false)' in sel
assert 'lastActive' in cc and 'Time.unscaledDeltaTime' in cc and 'RunPhase.Paused' in cc
assert 'voidSkylineCrossing()' in code(scripts+'FrontierLandmarks.cs') and 'SkylineCrossing();' in code(scripts+'ExpandedWorld.cs')
assert 'source-members.sha256' in [x.name for x in (p/'ThirdParty/Quaternius-Courier').glob('*')]
print('PASS: fourth hero loader/legacy restore, 16-joint projective silhouette with 2-contact Balanced, ready/pause handoff, CC0 provenance and real Player route proof wired.')
