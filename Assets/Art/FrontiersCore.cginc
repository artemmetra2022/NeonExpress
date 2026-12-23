#ifndef NX_FRONTIERS
#define NX_FRONTIERS
// No transparencies or per-pixel loops: art-directed atmosphere for the two new routes.
// Route coordinate attenuation prevents UV/rebase seams; terrain colour comes from authored vertices.
float3 nxFrontierKey(float route){return normalize(route<2.5?float3(-.47,.72,-.38):float3(.63,.66,-.41));}
// A seamless distant vista, not a row of cloned meshes. Two coarsely eroded
// escarpments use harmonics of the horizontal unit direction: no texture,
// raymarch, extra draw call or dependence on the 384 m floating origin.
// Distances here are angular. Actual nearby silhouettes retain full parallax.
float3 nxRedMesaHorizon(float3 sky,float3 d,float ultra){
 if(d.y>.34 || d.y<-.24) return sky;
 float2 h=d.xz/sqrt(max(.00001,d.x*d.x+d.z*d.z));
 float2 h2=float2(2.*h.x*h.y,h.y*h.y-h.x*h.x);
 float2 h4=float2(2.*h2.x*h2.y,h2.y*h2.y-h2.x*h2.x);
 float2 h8=float2(2.*h4.x*h4.y,h4.y*h4.y-h4.x*h4.x);
 float2 h3=float2(h2.x*h.y+h2.y*h.x,h2.y*h.y-h2.x*h.x);
 float behind=.103+.031*h3.x+.024*h4.y+.013*h8.x;
 float facing=smoothstep(.22,.62,h.y);
 // Focal forms are shaped shoulders, not repeated waves across the centre.
 float cap=smoothstep(-.57,-.41,h.x)*(1.-smoothstep(-.21,-.12,h.x));
 float saddle=smoothstep(-.36,-.335,h.x)*(1.-smoothstep(-.305,-.26,h.x));
 float paired=1.-smoothstep(.012,.036,abs(h.x-.205));
 float tooth=1.-smoothstep(.010,.026,abs(h.x-.282));
 float upriver=1.-smoothstep(.10,.23,abs(h.x+.08));
 float face=.045+.016*h2.x+.009*h8.y + facing*(.105*cap-.020*saddle+.060*paired+.042*tooth+.017*upriver);
 float edge=.0018;float band=smoothstep(-.24,-.16,d.y);
 float farMask=1.-smoothstep(behind-edge,behind+edge,d.y);
 float frontMask=1.-smoothstep(face-edge,face+edge,d.y);
 float rise=saturate(d.y*4.+.27);
 // Thin dusty air separates the blue far range from the warm stepped ridge.
 float3 farTone=lerp(float3(.82,.66,.54),float3(.64,.58,.57),rise);
 float3 nearTone=lerp(float3(.79,.57,.45),float3(.67,.46,.39),rise);
 if(ultra>.5){
   float terrace=1.-smoothstep(.003,.010,abs(d.y-(face*.42+.002*h8.x)));
   float sunFace=saturate(.55+.35*h3.y+.16*h8.x);
   nearTone+=float3(.059,.049,.036)*sunFace-terrace*float3(.027,.024,.021);
 }
 sky=lerp(sky,farTone,farMask*.89*band);
 sky=lerp(sky,nearTone,frontMask*.97*band);
 return sky;
}
float3 nxFrontierSky(float3 direction,float route,float ultra){
 float3 d=normalize(direction);float e=saturate(d.y);
 if(route<2.5){
   float3 sky=lerp(float3(.29,.40,.48),float3(.025,.055,.13),sqrt(e));
   float az=atan2(d.x,d.z);
   float ribbon=.28+.09*sin(2.*az+.43)+.055*sin(5.*az-.2);
   float a=abs(d.y-ribbon);float glow=exp(-a*(15.+8.*e))*(.5+.5*cos(az-1.1));
   float stria=ultra>.5?(.60+.40*nxNoise(float2(sin(az)*31.,cos(az)*31.))):.72;
   sky+=glow*stria*lerp(float3(.10,.36,.25),float3(.20,.13,.31),smoothstep(.15,.55,e));
   float disc=length(d-nxFrontierKey(route));
   sky+=float3(.47,.53,.53)*(1.-smoothstep(.020,.025,disc))+float3(.034,.051,.056)*exp(-9.*disc);
   return saturate(sky);
 }
 float3 sky=lerp(float3(.94,.73,.53),float3(.22,.54,.73),sqrt(e));
 float disc=length(d-nxFrontierKey(route));
 sky+=float3(.44,.33,.18)*(1.-smoothstep(.026,.030,disc))+float3(.16,.10,.045)*exp(-8.*disc);
 if(ultra>.5){
   float2 q=d.xz/max(.17,d.y+.17);
   float wisps=nxNoise(q*float2(1.3,9.)+2.17);
   sky=lerp(sky,float3(.96,.82,.67),.26*smoothstep(.57,.84,wisps)*(1.-smoothstep(.33,.68,e)));
 }
 return saturate(nxRedMesaHorizon(sky,d,ultra));
}
float3 nxFrontierShade(float3 albedo,float tag,float city,float3 p,float3 normal,float3 cameraPos,float depth,float route,float ultra){
 float3 n=normalize(normal);float3 v=normalize(cameraPos-p);float up=saturate(n.y);
 float3 L=nxFrontierKey(route);
 float diff=saturate(dot(L,n));float hemi=saturate(n.y*.5+.5);
 float3 sun=route<2.5?float3(.44,.55,.65):float3(.75,.61,.45);
 float3 fill=route<2.5?float3(.40,.47,.56):float3(.51,.49,.49);
 float3 color=albedo*(fill*(.72+.34*hemi)+sun*diff);
 float emit=smoothstep(.79,.98,tag);float dist=1.-smoothstep(27.,95.,depth);
 if(ultra>.5 && dist>.001 && city>.5 && tag<.78){
   // Directional wind scours on snow; fine bedding seams on canyon walls.
   float2 uv=abs(n.y)>.57?p.xz:(abs(n.x)>.52?p.zy:p.xy);
   float grain=nxNoise(uv*1.35)*.58+nxNoise(uv*4.83)*.42;
   if(route<2.5){
     float frost=up*smoothstep(.38,.82,min(albedo.r,albedo.g))*dist;
     color+=float3(.036,.054,.062)*frost*(.36+.64*nxNoise(uv*float2(.33,2.4)));
     color*=1.+(grain-.5)*.084*dist;
   }else{
     float rock=(1.-up)*smoothstep(.05,.29,albedo.r-albedo.b)*dist;
     float bedding=sin((p.y+.15*sin(p.x*.27)+.14*sin(p.z*.22))*12.);
     color*=1.+(grain-.5)*.14*dist-.063*rock*smoothstep(.56,.98,bedding);
   }
 }
 // The carriageway still reads clearly as three lanes. Directional weathering and
 // verge deposits are made in track space, without extra mobile texture fetches.
 if(city>.5 && dist>.001 && up>.87 && abs(p.y)<.022 && tag<.08 && abs(p.x)<3.39){
   float lane=frac((p.x+1.125)/2.25)*2.25-1.125;
   float wheel=exp(-nxSq((abs(lane)-.62)*5.));
   float patch=nxNoise(float2(p.x*1.35,p.z*.145));
   float edge=smoothstep(2.42,3.35,abs(p.x));
   if(route<2.5){
     float frost=saturate((.09+.39*edge+.09*smoothstep(.57,.82,patch))*(.36+.65*patch)*(1.-.84*wheel));
     color=lerp(color,float3(.57,.69,.78),dist*frost);
     if(ultra>.5){float rut=1.-smoothstep(.012,.036,abs(abs(lane)-.62));
        color=lerp(color,float3(.23,.33,.41),dist*rut*(.21+.32*patch));}
   }else{
     float drift=(.08+.31*edge)*(.28+.72*patch)*(1.-.79*wheel);
     color=lerp(color,float3(.77,.58,.39),dist*drift);
     if(ultra>.5){float crack=abs(frac(p.z*.071+nxNoise(float2(p.x*2.7,floor(p.z*.071)))*.13)-.52);
       color*=1.-dist*.10*(1.-smoothstep(.0008,.0032,crack))*smoothstep(.42,.79,patch);}
   }
 }
 // Named overhead structures at 81.5 m and 340 m. Their restrained
 // directional shadows anchor the crossings without another rendering pass.
 if(city>.5 && dist>.001 && up>.85 && abs(p.y)<.045 && abs(p.x)<4.0){
    float zc=route<2.5?81.5:340., projected=p.z-zc-(route<2.5?3.4:4.7);
    float across=1.-smoothstep(3.65,4.35,abs(p.x));
    if(route<2.5){
        float strip=1.-smoothstep(1.25,2.15,abs(projected));
        color=lerp(color,color*float3(.72,.79,.87),strip*across*dist);
    }else{
        float strip=1.-smoothstep(.97,1.63,abs(projected+.11*p.x));
        float strut=1.-smoothstep(.03,.16,abs(frac((p.x+.66*projected)*.52)-.5));
        color*=1.-strip*(.13+.14*strut)*across*dist;
    }
 }
 float glass=step(.117,tag)*(1.-step(.137,tag))*(1.-up);
 color+=glass*float3(.07,.10,.13)*(0.35+.65*pow(1.-saturate(dot(n,v)),3.));
 color=lerp(color,albedo*(.92+.08*diff),emit);
 float3 haze=route<2.5?float3(.28,.37,.45):float3(.82,.65,.51);
 return saturate(lerp(color,haze,.76*smoothstep(42.,242.,depth)));
}
// The original rigid courier uses TransitEnamel rather than SolarHeroCore.
// Preserve its finish families but use the snow/canyon key and fill rather
// than calling the old coast shader on canyon sand.
float3 nxFrontierRigidHero(float3 albedo,float finish,float3 worldPos,float3 normal,float3 cameraPos,float3 detailPos,float depth,float route,float ultra,float3 key){
 float3 n=normalize(normal),v=normalize(cameraPos-worldPos),L=normalize(key);
 float NoL=saturate(dot(n,L)),facing=saturate(dot(n,v)),rim=(1.-facing)*(1.-facing);
 float ceramic=1.-step(.45,abs(finish-2.)),visor=1.-step(.45,abs(finish-3.));
 float lamp=1.-step(.45,abs(finish-4.)),rubber=1.-step(.45,abs(finish-5.));
 float cloth=1.-saturate(ceramic+visor+lamp+rubber);
 float hemi=saturate(n.y*.5+.5);
 float3 sky=route<2.5?float3(.47,.60,.77):float3(.76,.80,.83);
 float3 bounce=route<2.5?float3(.31,.38,.48):float3(.65,.48,.33);
 float3 fill=lerp(bounce,sky,hemi);
 float3 keyT=route<2.5?float3(.54,.65,.85):float3(.98,.79,.53);
 float3 color=albedo*(fill*.81+keyT*(.18+.46*NoL))*(1.-rubber*.11);
 float spec=pow(saturate(dot(n,normalize(v+L))),lerp(26.,70.,visor));
 color+=keyT*spec*(.055+.30*ceramic+.47*visor);
 color+=sky*rim*(.045+.09*ceramic+.15*visor+.025*cloth);
 if(visor>.5){
   float band=1.-smoothstep(.06,.32,abs(reflect(-v,n).y-.18));
   color=lerp(color,sky*.75,.13+.14*band);
 }
 if(ultra>.5){
   float2 uv=abs(n.y)>.65?detailPos.xz:(abs(n.x)>.65?detailPos.zy:detailPos.xy);
   float fabric=.5+.5*sin(uv.x*97.)*sin(uv.y*103.);
   float grain=nxNoise(uv*40.);
   float fade=1.-smoothstep(8.,45.,depth);
   color+=fade*(cloth*(fabric-.5)*.032+ceramic*(grain-.5)*.011+rubber*(grain-.5)*.028);
   color+=keyT*pow(saturate(dot(n,normalize(v+L))),90.)*(ceramic*.10+visor*.16)*fade;
 }
 color=lerp(color,albedo*(.94+.06*NoL),lamp);
 float3 fog=route<2.5?float3(.28,.37,.45):float3(.82,.65,.51);
 return saturate(lerp(color,fog,.76*smoothstep(42.,242.,depth)));
}
// Position is rebased every 384 m with the visible city. Make all surface
// channels periodic before sampling. Blend only the last 7 m of the tile; camera
// z receives the same offset so the view vector and specular do not jump.
float3 nxFrontierSurface(float3 albedo,float tag,float city,float3 p,float3 n,float3 cam,float depth,float route,float ultra){
 float phase=frac(p.z/384.)*384., shift=phase-p.z;p.z=phase;cam.z+=shift;
 float3 outColor=nxFrontierShade(albedo,tag,city,p,n,cam,depth,route,ultra);
 if(phase<=377.)return outColor;
 p.z-=384.;cam.z-=384.;
 return lerp(outColor,nxFrontierShade(albedo,tag,city,p,n,cam,depth,route,ultra),smoothstep(377.,384.,phase));
}
#endif
