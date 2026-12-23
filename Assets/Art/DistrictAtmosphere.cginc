// Local chapter atmosphere, applied after the existing physically-inspired surfaces.
// Canonical Z is periodic in the same 384m loop as RouteRibbon and CitySection.
float3 nxDistrictWeights(float z){
 float q=frac(z/384.)*384.;
 float plaza=smoothstep(116.,140.,q)*(1.-smoothstep(244.,268.,q));
 float wrapped=q<12.?q+384.:q;
 float port=smoothstep(244.,268.,wrapped)*(1.-smoothstep(372.,396.,wrapped));
 return float3(saturate(1.-plaza-port),plaza,port);
}
float nxDistrictTag(float a,float code){return 1.-step(.5,abs(a*255.-code));}
float nxDistrictPeriodic(float x,float period){return (frac(x/period+.5)-.5)*period;}
float3 nxDistrictSurface(float3 base,float3 albedo,float alpha,float city,float3 p,float3 normal,float3 cameraPos,float depth,float solar,float ultra,float phase){
 if(city<.5)return base;
 float3 n=normalize(normal),v=normalize(cameraPos-p),w=nxDistrictWeights(p.z);
 float tag=floor(alpha*255.+.5),ax=abs(p.x);
 // Do not tint any physical hazard face, warning stripe, lane marking or emissive graphic.
 if(ax<3.42&&p.y>.023&&p.y<4.2)return base;
 if((tag>=121.&&tag<=149.) || alpha>.74)return base;
 float road=(1.-smoothstep(3.28,3.54,ax))*step(.90,n.y)*(1.-smoothstep(.007,.028,abs(p.y)));
 float darkRoad=road*(1.-smoothstep(.40,.54,max(albedo.r,max(albedo.g,albedo.b))))*(1.-step(.10,alpha));
 float fade=1.-smoothstep(25.,103.,depth);
 float fres=pow(1.-saturate(dot(n,v)),2.);
 if(solar>.5){
   // The glasshouses locally filter midday light onto actual leaf, grass and timber
   // surfaces, not onto the road, hazard paint or the entire camera image.
   float foliage=nxDistrictTag(alpha,54.)+nxDistrictTag(alpha,53.);
   float timber=nxDistrictTag(alpha,42.);
   float dapple=nxSeaNoise(p.x+phase*.023,p.z-phase*.018,.78,300.);
   float key=smoothstep(.35,.76,dapple)*(.4+.6*saturate(n.y));
   float garden=w.y*fade*(foliage*.075+timber*.043)*key*(1.-road);
   base+=garden*float3(.65,1.,.51);
   // Viaduct depth: pale maritime air across the exposed cliff/shore surfaces only.
   float cliff=nxDistrictTag(alpha,52.)+.63*nxDistrictTag(alpha,40.);
   float coast=(1.-smoothstep(5.,9.,p.x))*smoothstep(3.6,8.0,ax);
   float mist=w.z*cliff*coast*(1.-road)*smoothstep(25.,155.,depth)*.24;
   base=lerp(base,float3(.51,.68,.77),saturate(mist));
   // Ground projection of the two cloth spans: project sunward to canvas height and
   // use the actual masts' chainage. Never paint the hero, warning paint or hazards.
   if(n.y>.79 && p.y<.024 && ax<5.7){
      float z=frac(p.z/384.)*384., local=nxDistrictPeriodic(z-49.+6.*(.56/.52),64.);
      float shift=p.x-6.*(.64/.52);
      float cloth=(1.-smoothstep(4.31,5.15,abs(shift)))*(1.-smoothstep(3.30,4.12,abs(local)));
      float shade=cloth*(1.-smoothstep(122.,131.,z))*(1.-smoothstep(52.,110.,depth));
      base*=lerp(float3(1.,1.,1.),float3(.70,.77,.83),shade);
   }
   return saturate(base);
 }
 // Warm station pendants are physically at x +/-2.15, z 4/20 of each tile.
 float lampZ=nxDistrictPeriodic(p.z-4.,16.);
 float lampX=ax-2.15;
 float stationPool=exp(-lampX*lampX/1.65-lampZ*lampZ/9.1);
 float station=w.x*darkRoad*fade*stationPool*(.073+.057*fres);
 base+=station*float3(1.,.64,.32);
 // The three real plaza blades stand at local z 6, 16, 26. Their footprint is
 // strongest near the verge and attenuates independently of the hero lighting.
 float localZ=frac(p.z/32.)*32.;
 float dz=min(abs(localZ-6.),min(abs(localZ-16.),abs(localZ-26.)));
 float plazaPool=exp(-(ax-2.93)*(ax-2.93)/.58-dz*dz/8.);
 float3 signTint=p.x<0.?float3(.96,.30,.67):float3(.22,.82,.95);
 float plaza=w.y*darkRoad*fade*plazaPool*(.041+.078*fres);
 base+=signTint*plaza;
 // The two actual market awnings/pendant lamps per 32m block. This cheap localized
 // warm bounce is limited to the public sidewalk and its storefront, not the playable lanes.
 if(w.y>.001 && p.x>4.4 && p.x<12.5 && p.y<4.2 && depth<83.){
    float shopZ=min(abs(localZ-5.20),abs(localZ-26.65));
    float faceLight=(1.-smoothstep(2.7,4.1,shopZ))*(1.-smoothstep(1.0,3.8,abs(p.x-8.0)));
    float eligible=.28+.72*saturate(n.y*.8+max(-n.x,0.)*.65);
    float lampZ=min(abs(localZ-2.53),abs(localZ-23.98));
    float diffuse=1./(1.+nxSq((p.x-7.25)*.83)+nxSq((p.y-2.18)*.80)+nxSq(lampZ*.70));
    float3 addLight=(faceLight*.092+diffuse*.26)*eligible*float3(1.,.55,.29);
    base+=addLight*w.y*fade*(.72+.28*ultra);
 }
 // Sculpture light picks out masonry at its real location. Colors remain on separate
 // sides and diminish into the district: the road centre stays free of glowing paint.
 float sourceZ=nxDistrictPeriodic(p.z-24.2,64.)/9.,sourceY=(p.y-5.0)/5.8;
 float source=exp(-(sourceZ*sourceZ+sourceY*sourceY));
 float sideWall=smoothstep(3.95,6.15,ax)*(1.-smoothstep(9.,23.,ax));
 float surfaceFill=(.28+.72*saturate(n.x*-sign(p.x)+.36*n.y));
 base+=w.y*source*sideWall*surfaceFill*fade*signTint*(.053+.066*ultra);
 // Warm deck lighting on crane silhouettes and wet cold air separation are local.
 float gantry=smoothstep(9.,14.,-p.x)*(1.-smoothstep(25.,34.,-p.x))*smoothstep(3.7,11.,p.y);
 base+=w.z*gantry*(.12+.55*saturate(n.z*-.72+n.y*.36+n.x*.33))*
          float3(.19,.132,.075)*(1.-smoothstep(55.,143.,depth));
 // The port's evenly spaced quay lights are colder; thin highlights travel over
 // the actual open water, never across chests or traffic markings.
 float portZ=nxDistrictPeriodic(localZ-3.,6.2);
 float portPool=exp(-(ax-3.02)*(ax-3.02)/.72-portZ*portZ/4.5);
 base+=w.z*darkRoad*fade*portPool*(.047+.053*fres)*float3(.32,.68,.93);
 if(p.x<-5.05&&p.y<-2.55&&n.y>.9){
   float wetPort=(1.-smoothstep(.18,.34,max(albedo.r,max(albedo.g,albedo.b))));
   float ripple=sin(p.z*(165.*6.2831853/384.)+p.x*.71+phase*.6)*.5+.5;
   float strip=exp(-nxDistrictPeriodic(p.z-3.,6.2)*nxDistrictPeriodic(p.z-3.,6.2)/2.5);
   base+=w.z*wetPort*fade*(.010+.018*ultra)*strip*ripple*fres*float3(.2,.52,.86);
 }
 return saturate(base);
}
float3 nxDistrictSky(float3 base,float3 direction,float runnerZ,float solar){
 float3 d=normalize(direction),w=nxDistrictWeights(runnerZ);
 float horizon=(1.-smoothstep(.025,.25,abs(d.y)))*(.40+.60*abs(d.x));
 if(solar>.5){
   // Only the low marine horizon has extra viaduct haze; preserve cloud and sun detail.
   return saturate(lerp(base,float3(.62,.76,.82),w.z*horizon*.105));
 }
 float plazaGlow=w.y*horizon*smoothstep(.15,.80,abs(d.x))*.060;
 float portGlow=w.z*horizon*.18;
 return saturate(base+plazaGlow*float3(.49,.20,.53)+portGlow*float3(.13,.33,.52));
}
