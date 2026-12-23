// Optional, uniform-selected Ultra material finish. Neither render textures nor camera mirroring:
// all extra reflections are coherent, world-space approximations with a distance-faded microstructure.
// Include both NightglassCore.cginc and SolarCore.cginc before this file.
float nxUltraClose(float depth){return 1.-smoothstep(8.,36.,depth);}
float nxUltraDetail(float2 p){return nxNoise(p*8.6)*.68+nxNoise(p*21.2)*.32;}
float3 nxUltraNightSky(float3 dd){
 float3 d=normalize(dd);
 float3 sky=nxSky(d);
 float elev=max(d.y,0.);
 float2 q=d.xz/max(.13,d.y+.13);
 float veil=nxNoise(q*float2(6.7,20.))*.65+nxNoise(q*float2(13.2,38.5))*.35;
 // Slight extra detail around low cloud banks, sparse; preserve the original moon and star exposure.
 float cloudEdge=smoothstep(.54,.77,veil)*(1.-smoothstep(.06,.38,elev));
 return saturate(sky+cloudEdge*float3(.018,.021,.036));
}
float3 nxUltraSolarSky(float3 dd){return nxSolarAtmosphere(dd,1.);}
float3 nxUltraNightSurface(float3 albedo,float alpha,float city,float finish,float3 p,float3 normal,float3 cameraPos,float3 runner,float depth,float phase){
 float3 base=nxSurface(albedo,alpha,city,finish,p,normal,cameraPos,runner,depth);
 float3 n=normalize(normal),v=normalize(cameraPos-p);
 float facing=saturate(dot(n,v)),fres=pow(1.-facing,2.4);
 float detailFade=nxUltraClose(depth);
 float mist=1.-smoothstep(27.,179.,depth)*.91;
 if(city>.5){
   float wet=(1.-smoothstep(.009,.051,abs(p.y)))*step(.92,n.y)*(1.-smoothstep(3.28,3.54,abs(p.x)));
   // Keep luminous markings crisp: apply puddle detail to asphalt, not white/teal lane edges.
   if(wet>.01 && alpha<.30 && max(albedo.r,max(albedo.g,albedo.b))<.43){
     float2 q=p.xz*float2(2.9,.78);
     float puddle=smoothstep(.38,.67,nxNoise(q)*.65+nxNoise(q*.52+float2(1.7,-2.1))*.35);
     float micro=nxUltraDetail(p.xz);
     float z0=frac((p.z-6.0)/32.+.5)*32.-16.;
     float z1=frac((p.z-22.0)/32.+.5)*32.-16.;
     float stripe0=exp(-nxSq((p.x+2.88)*1.6)-nxSq(z0*.20));
     float stripe1=exp(-nxSq((p.x-2.90)*1.9)-nxSq(z1*.19));
     float striations=.57+.43*nxNoise(float2(p.x*24.,p.z*.94));
     float puddleF=.32+.68*fres;
     base*=1.-wet*mist*puddle*.10;
     base+=wet*mist*puddle*striations*puddleF*(stripe0*float3(.044,.22,.29)+stripe1*float3(.30,.116,.048));
     base+=detailFade*wet*mist*(micro-.5)*.032;
     float runnerDist=nxSq((p.x-runner.x)/(.43+runner.y*.16))+nxSq((p.z-runner.z+.12)/(.72+runner.y*.22));
     base*=1.-wet*mist*.05*(1.-smoothstep(.10,.99,runnerDist))/(1.+max(0.,runner.y));
   }else if(alpha>.119&&alpha<.137&&abs(n.y)<.2){
     // An angular reflected skyline in the windows: grouped panes and softly glowing edges.
     float3 reflected=reflect(-v,n);
     float flank=abs(n.x)>.5?p.z:p.x;
     float bands=smoothstep(.61,.86,nxNoise(float2(flank*.31,reflected.y*8.4)));
     float frame=1.-smoothstep(.027,.090,abs(frac(p.y*.77+.22)-.42));
     base+=mist*fres*(bands*.053+frame*.023)*float3(.35,.68,.83);
   }else if(alpha<.045 && detailFade>.01){
     float2 uv=abs(n.y)>.65?p.xz:(abs(n.x)>.65?p.zy:p.xy);
     float micro=nxUltraDetail(uv);
     float glint=pow(saturate(dot(n,normalize(v+normalize(float3(-.64,.52,-.30))))),42.);
     base+=mist*detailFade*(micro-.5)*.022;
     base+=mist*glint*.025*float3(.56,.76,.92);
   }
 }else{
   float ceramic=1.-step(.45,abs(finish-2.)),visor=1.-step(.45,abs(finish-3.));
   float lamp=1.-step(.45,abs(finish-4.)),rubber=1.-step(.45,abs(finish-5.));
   float cloth=1.-saturate(ceramic+visor+lamp+rubber);
   float3 relative=p-runner;
   float2 uv=abs(n.y)>.65?relative.xz:(abs(n.x)>.65?relative.zy:relative.xy);
   float fabric=.52+.48*sin(uv.x*98.)*sin(uv.y*91.);
   float grain=nxUltraDetail(uv);
   float narrowSpec=pow(saturate(dot(n,normalize(v+normalize(float3(-.47,.66,-.41))))),74.);
   base+=mist*detailFade*(cloth*(fabric-.5)*.023+rubber*(grain-.5)*.025);
   base+=mist*narrowSpec*(ceramic*.13+visor*.20)*float3(.86,.95,1.);
   base+=mist*detailFade*ceramic*(grain-.5)*.010;
 }
 return saturate(base);
}
float3 nxUltraSolarSurface(float3 albedo,float alpha,float city,float finish,float3 p,float3 normal,float3 cameraPos,float3 runner,float depth,float phase){
 float3 n=normalize(normal),v=normalize(cameraPos-p),s=nxSolarSun();
 if(city>.5&&nxSolarIsWater(alpha,p,n)>.5)return nxSolarWater(p,cameraPos,depth,phase,1.);
 float3 base=nxSolarSurface(albedo,alpha,city,finish,p,normal,cameraPos,runner,depth);
 float facing=saturate(dot(n,v)),fres=pow(1.-facing,2.6);
 float detailFade=nxUltraClose(depth);
 float mist=1.-smoothstep(34.,218.,depth)*.88;
 if(city>.5){
   if(alpha>.119&&alpha<.137&&abs(n.y)<.2){
     float3 reflected=reflect(-v,n);float skyBand=smoothstep(-.16,.52,reflected.y);
     float flank=abs(n.x)>.5?p.z:p.x;
     float detail=nxNoise(float2(flank*.5,reflected.y*4.5));
     float3 sky=lerp(float3(.27,.53,.65),float3(.65,.82,.91),skyBand);
     base=lerp(base,sky,mist*(.12+fres*.20)*(.70+.30*detail));
   }else if(alpha<.10 && detailFade>.01){
     float road=(1.-smoothstep(.010,.060,abs(p.y)))*step(.88,n.y)*(1.-smoothstep(3.35,3.51,abs(p.x)));
     float2 uv=abs(n.y)>.65?p.xz:(abs(n.x)>.65?p.zy:p.xy);
     float micro=nxUltraDetail(uv);
     float fine=nxNoise(uv*38.0);
     float3 sunKey=float3(.99,.88,.66);
     float grain=(micro-.5)*.037+(fine-.5)*.022;
     base+=mist*detailFade*grain*(.90+.10*road);
     float narrowSpec=pow(saturate(dot(n,normalize(v+s))),62.);
     base+=mist*detailFade*narrowSpec*(road*.018+(1.-road)*.040)*sunKey;
   }
 }else{
   float ceramic=1.-step(.45,abs(finish-2.)),visor=1.-step(.45,abs(finish-3.));
   float lamp=1.-step(.45,abs(finish-4.)),rubber=1.-step(.45,abs(finish-5.));
   float cloth=1.-saturate(ceramic+visor+lamp+rubber);
   float3 relative=p-runner;
   float2 uv=abs(n.y)>.65?relative.xz:(abs(n.x)>.65?relative.zy:relative.xy);
   float fabric=.5+.5*sin(uv.x*97.)*sin(uv.y*103.);
   float grain=nxUltraDetail(uv);
   float spec=pow(saturate(dot(n,normalize(v+s))),88.);
   base+=mist*spec*(ceramic*.22+visor*.30)*float3(1.,.91,.73);
   base+=mist*detailFade*(cloth*(fabric-.5)*.024+ceramic*(grain-.5)*.011+rubber*(grain-.5)*.029);
 }
 return saturate(base);
}
