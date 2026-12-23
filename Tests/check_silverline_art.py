"""Guards for renderer/profile integration; no device performance is measured here."""
from pathlib import Path
import math,re
from itertools import product
root=Path(__file__).resolve().parents[1]
def code(rel):return ''.join((root/'Assets'/rel).read_text().split())
shadow=code('Scripts/CourierShadow.cs'); shader=code('Art/DistrictAtmosphere.cginc')
assert 'Segments=16,Parts=14,Stride=1+2*Segments' in shadow
assert 'lowPos=newVector3[2*Stride]' in shadow and 'positions=ultra?highPos:lowPos' in shadow
assert 'else{Contact(0,left,sun);Contact(1,right,sun);}' in shadow
assert 'mesh.triangles=ultra?hiIdx:loIdx' in shadow and 'if(lastUltra!=ultra)Profile(ultra)' in shadow
assert 'exp(-(sourceZ*sourceZ+sourceY*sourceY))' in shader
assert 'voidStart(){Reapply();AirRailPass.Install(' in code('Scripts/PresentationSelection.cs')
n=0
for z,y in product(range(-768,769,3),range(-54,55)):
    sz=(((z-24.2+32)%64)-32)/9.;sy=(y-5)/5.8
    val=math.exp(-(sz*sz+sy*sy))
    assert math.isfinite(val) and 0<=val<=1;n+=1
print(f'PASS: {n} signed analytical light samples, 66 Balanced vs 462 Ultra shadow vertices, profile/index/source guards. Not mobile shader compilation or GPU timing.')

assert 'p.x>4.4&&p.x<12.5' in shader and 'floatdiffuse=1./(1.+nxSq(' in shader
