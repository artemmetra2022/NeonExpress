// Project-authored, texture-free lighting. Also compiled by the offline reference renderer.
// All coordinates are Unity world coordinates in metres (Y up), colours are display-referred.
float nxSq(float v){return v*v;}
float nxHash(float2 v){
 float3 p=frac(float3(v.x,v.y,v.x)*.1031);
 p+=dot(p,p.yzx+33.33);
 return frac((p.x+p.y)*p.z);
}
float nxNoise(float2 p){
 float2 i=floor(p),f=frac(p);f=f*f*(3.-2.*f);
 return lerp(lerp(nxHash(i),nxHash(i+float2(1.,0.)),f.x),
             lerp(nxHash(i+float2(0.,1.)),nxHash(i+float2(1.,1.)),f.x),f.y);
}
float3 nxSky(float3 dd){
 float3 d=normalize(dd);float elev=max(d.y,0.);
 float3 horizon=float3(.252,.251,.363), high=float3(.031,.054,.137);
 float3 sky=lerp(horizon,high,sqrt(saturate(elev*1.17)));
 float3 md=normalize(float3(-.25,.42,1.));float dist=length(d-md);
 sky+=float3(.136,.068,.071)*exp(-6.1*dist);
 float discs=1.-smoothstep(.056,.058,dist);
 float lunar=.81+.18*nxNoise(d.xy*78.);
 sky=lerp(sky,float3(.975,.768,.626)*lunar,discs*.97);
 // Low horizontal veils; stationary, sparse, and behind the skyline.
 float2 c=d.xz/max(.115,d.y+.13);
 float clouds=nxNoise(c*float2(1.75,8.0)+float2(2.2,-4.1))*.68+nxNoise(c*float2(4.,14.))*.32;
 float veil=smoothstep(.43,.80,clouds)*(1.-smoothstep(.14,.55,elev))*.31;
 sky=lerp(sky,float3(.089,.114,.211),veil);
 float2 uv=d.xy/max(.35,abs(d.z)+.01)*245.;float2 cell=floor(uv);
 float star=step(.994,nxHash(cell))*max(0.,1.-length(frac(uv)-.5)*3.)*smoothstep(.18,.50,elev)*(1.-discs);
 return sky+star*float3(.30,.34,.42);
}
float3 nxSurface(float3 albedo,float alpha,float city,float finish,float3 p,float3 normal,float3 cameraPos,float3 runner,float depth){
 float3 n=normalize(normal),v=normalize(cameraPos-p);
 float facing=saturate(dot(n,v));float edge=1.-facing;
 float left=saturate(dot(n,normalize(float3(-.63,.69,-.35))));
 float rim=nxSq(edge)*(.47+.53*saturate(n.y));
 float warm=saturate(dot(n,normalize(float3(.55,.41,-.43))));
 float3 hemi=lerp(float3(.43,.45,.58),float3(.72,.80,.99),saturate(n.y*.5+.5));
 float3 base=albedo*(hemi*.66+left*float3(.13,.21,.23)+warm*float3(.22,.140,.126));
 if(city>.5){
   float wet=(1.-smoothstep(.02,.07,abs(p.y)))*step(.86,n.y)*(1.-smoothstep(3.35,3.55,abs(p.x)));
   // Alpha=1 emissive sign; 0.25 damp reflected geometry; 0 architectural surface.
   float emit=smoothstep(.74,.98,alpha);
   base=lerp(base,albedo*(.75+.23*saturate(n.y*.32+.73)),emit);
   if(alpha>.119 && alpha<.136 && abs(n.y)<.2){
       float yy=frac(p.y*.77+.22);float lx=abs(n.x)>.5?p.z:p.x;float shade=.80+.20*smoothstep(.04,.44,yy);
       float warmPane=step(albedo.b,albedo.r+.015);
       float3 room=lerp(float3(.34,.55,.65),float3(.88,.59,.36),warmPane);
       float lamps=.23+.22*nxHash(floor(float2(lx*.24,p.y*.31)));
       base=lerp(base,room*shade,lamps);
   }
   if(wet>.01){
      float z=frac((p.z-6.)/32.+.5)*32.-16.;
      float zz=frac((p.z-22.)/32.+.5)*32.-16.;
      float grain=nxNoise(p.xz*float2(15.,3.8));
      float rip=(.64+.36*grain);
      float cyan=1./(1.+nxSq((p.x+2.60)*1.62)+nxSq(z*.14));
      float amber=1./(1.+nxSq((p.x-2.65)*1.84)+nxSq(zz*.18));
      // World-locked elongated highlights, no reflection camera/render texture.
      base+=wet*rip*((.038+edge*.18)*cyan*float3(.15,.83,1.)+(.034+edge*.17)*amber*float3(1.,.51,.28));
      base+=wet*(.012+.027*edge)*float3(.62,.67,.91);
      base+=wet*(grain-.5)*.032;
      float sec=1.-smoothstep(.18,.78,abs(alpha-.25)*3.);
      base=lerp(base,albedo*.74,sec*.42*wet);
      float d=(nxSq((p.x-runner.x)/(.43+runner.y*.16))+nxSq((p.z-runner.z+.12)/(.72+runner.y*.22)));
      float shading=(1.-smoothstep(.07,1.36,d))/(1.+max(0.,runner.y)*1.8);
      base*=1.-.49*shading;
   }
 }else{
   // Travel suit responds to street-side lamps and an opposite cool rim: ceramic, cloth, tinted visor, lamp, rubber.
   float ceramic=1.-step(.45,abs(finish-2.));float visor=1.-step(.45,abs(finish-3.));
   float lamp=1.-step(.45,abs(finish-4.));float rubber=1.-step(.45,abs(finish-5.));
   float cloth=1.-saturate(ceramic+visor+lamp+rubber);
   float spec=pow(saturate(dot(n,normalize(v+normalize(float3(-.47,.66,-.41))))),lerp(17.,48.,visor));
   float sheen=.72+.28*saturate(n.y);
   base=albedo*(.51+.29*left+.24*warm)*hemi*1.16;
   base+=float3(.44,.85,.96)*(rim*(.10+ceramic*.16+visor*.28+cloth*.09));
   base+=float3(.93,.77,.62)*spec*(.07+ceramic*.27+visor*.49);
   if(visor>.5){
     float3 refl=reflect(-v,n);
     float band=1.-smoothstep(.020,.093,abs(refl.y-.20));
     base+=float3(.52,.61,.70)*band*.40;
   }
   base=lerp(base,albedo*(.86+.14*sheen),lamp);
 }
 float mist=smoothstep(27.,179.,depth)*.91;
 float3 fog=lerp(float3(.208,.215,.324),float3(.258,.244,.335),saturate(p.y*.025));
 return saturate(lerp(base,fog,mist));
}

float2 nxPosterUV(float3 p,float tag){
 float right=step(0.,p.x);
 float panel=clamp(floor((tag-121.)/9.+.5),0.,3.);
 float2 loc=lerp(float2(-6.1,5.25),float2(7.10,5.50),right);
 float2 size=lerp(float2(2.85,5.7),float2(3.35,5.1),right);
 float2 u=saturate((p.xy-loc)/size+.5);
 return float2((panel+lerp(.015,.985,u.x))*.25,lerp(.008,.992,u.y));
}
float3 nxPosterFinish(float3 art,float depth){
 return lerp(art*(.80+.08*saturate(max(art.r,art.g))),float3(.208,.215,.324),smoothstep(27.,179.,depth)*.91);
}
