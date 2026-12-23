// Sunlit coastal art, shared by Unity shaders and the project-authored reference renderer.
// Include NightglassCore.cginc first for nxNoise and nxSq. Same world coordinates, display-referred.
#include "SolarWaterCore.cginc"
float3 nxSolarSky(float3 dd){return nxSolarAtmosphere(dd,0.);}
float3 nxSolarSurface(float3 albedo,float alpha,float city,float finish,float3 p,float3 normal,float3 cameraPos,float3 runner,float depth){
 float3 n=normalize(normal),v=normalize(cameraPos-p),s=nxSolarSun();
 float facing=saturate(dot(n,v));float edge=1.-facing;
 float sun=saturate(dot(n,s));
 float hemi=saturate(n.y*.5+.5);
 float3 fill=lerp(float3(.65,.70,.78),float3(.87,.93,1.00),hemi);
 float3 base=albedo*(fill*.70+sun*float3(.63,.56,.45));
 if(city>.5){
   if(nxSolarIsWater(alpha,p,n)>.5){return nxSolarWater(p,cameraPos,depth,0.,0.);
   }else{
      float paint=step(.74,alpha);
      base=lerp(base,albedo*.91+float3(.04,.04,.027),paint);
      // Large sky reflected in the blue hotel glazing, warm slatted overhangs.
      if(alpha>.119&&alpha<.137&&abs(n.y)<.2){
         float stripe=sin(p.y*.82+.32);float3 glass=lerp(float3(.37,.58,.67),float3(.67,.84,.91),smoothstep(-.40,.75,stripe));
         base=lerp(base,glass,saturate(.40+.21*edge));
      }
      float road=(1.-smoothstep(.015,.07,abs(p.y)))*step(.86,n.y)*(1.-smoothstep(3.35,3.55,abs(p.x)));
      if(road>.01){
         float grain=nxNoise(p.xz*18.0)*.62+nxNoise(p.xz*7.4)*.38;
         base+=road*(grain-.5)*.043;
         // Rail-edge and deck contact shading.
         base*=1.-road*.14*smoothstep(2.84,3.39,abs(p.x));
         float d=nxSq((p.x-runner.x-.17)/(.48+runner.y*.32))+nxSq((p.z-runner.z-.23)/(.77+runner.y*.29));
         float shade=(1.-smoothstep(.16,1.65,d))/(1.+max(0.,runner.y)*1.5);
         base*=1.-road*.11*shade;
      }
   }
 }else{
   float ceramic=1.-step(.45,abs(finish-2.));float visor=1.-step(.45,abs(finish-3.));
   float lamp=1.-step(.45,abs(finish-4.));float rubber=1.-step(.45,abs(finish-5.));
   float spec=pow(saturate(dot(n,normalize(v+s))),lerp(32.,70.,visor));
   base=albedo*(.72+.35*sun)*(fill*.78+float3(.12,.096,.06));
   base+=float3(.94,.88,.70)*spec*(.06+ceramic*.30+visor*.60);
   base+=float3(.42,.65,.76)*edge*edge*(.06+ceramic*.13+visor*.24);
   if(visor>.5){
     float3 reflected=reflect(-v,n);
     float band=1.-smoothstep(.07,.22,abs(reflected.y-.18));
     base=lerp(base,float3(.31,.53,.65),.23+band*.21);
   }
   base=lerp(base,albedo*.90+float3(.06,.06,.036),lamp);
   base*=1.-rubber*.12;
 }
 float mist=smoothstep(34.,218.,depth)*.88;
 float3 fog=lerp(float3(.68,.81,.88),float3(.80,.89,.92),saturate(p.y*.035));
 return saturate(lerp(base,fog,mist));
}
