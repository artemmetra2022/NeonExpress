#ifndef NX_STUDIO_SURFACES
#define NX_STUDIO_SURFACES
// Original, four-family tiling material atlas. Only the finishing response is shared;
// sampling uses explicit footprint gradients in the Unity and reference renderer wrappers.
float nxStudioClass(float3 p,float3 n,float4 col) {
 float id=floor(col.a*255.+.5);
 if(id==90. && n.y>.89 && abs(p.y)<.058 && abs(p.x)<3.42)return 0.;
 if(id==55.)return 5.;
 if(id==40. || id==41.)return 1.;
 if(id==42. || id==48.)return 2.;
 if(id==52. || id==53.)return 3.;
 if(id==43.)return 4.;
 if(id==44.)return 0.;
 if(n.y>.89 && abs(p.y)<.058 && abs(p.x)<3.42 && id<78. && max(col.r,max(col.g,col.b))<.64)return 0.;
 return -1.;
}
float2 nxStudioCoordinates(float3 p,float3 n,float cls){
 float2 m=abs(n.y)>.64?p.xz:abs(n.x)>.58?p.zy:p.xy;
 float scale=cls<.5?.55:cls<1.5?.425:cls<2.5?.53:.42;
 if(cls>1.5&&cls<2.5)m=float2(m.x*.86,m.y*.72);
 return m*scale;
}
float2 nxStudioAtlasUV(float2 q,float cls){
 // 8-pixel neutral guard at outer tile edge; explicit gradient avoids LOD seam at frac().
 float key=min(3.,cls);return (float2(frac(key*.5)*2.,floor(key*.5))+.0078+frac(q)*.9844)*.5;
}
// Leaves are drawn in world-space into porous clustered crowns rather than one flat colour per face.
float nxCanopyLeaf(float2 q){
 float2 cell=floor(q);float k=nxNoise(cell*7.31+float2(53.3,18.7));
 float a=k*4.8+.28;float2 v=frac(q)-.5;
 float2 off=float2(nxNoise(cell*9.41+4.8),nxNoise(cell*6.37+3.1))-.5;v-=off*.36;
 float sa=sin(a),ca=cos(a);float x=v.x*ca+v.y*sa,y=-v.x*sa+v.y*ca;
 float h=saturate(1.-abs(x)/(.22+k*.22));float width=(.07+k*.07)*h*(1.55-.55*h);
 return smoothstep(-.032,.023,width-abs(y))*(.67+.33*saturate(x*2.+.55));
}
float nxCanopyCover(float3 p){
 float2 q=float2(p.x*.89+p.z*.41+p.y*.16,p.y*.84+p.z*.54-p.x*.27);
 float shape=nxNoise(q*3.1+float2(9.,3.));
 float l0=nxCanopyLeaf(q*8.7+float2(6.7,1.3));
 float l1=nxCanopyLeaf(q*11.1+float2(.7,3.8));
 return saturate(.10+.58*shape+.37*l0+.29*l1);
}
float3 nxStudioFinish(float3 base,float4 col,float cls,float3 p,float3 n,float3 v,float3 albedo,float3 packed,float depth,float solar){
 n=normalize(n);v=normalize(v);
 float fade=1.-smoothstep(42.,139.,depth),close=1.-smoothstep(6.,48.,depth);
 if(cls<-.5||fade<.001)return base;
 float3 light=normalize(lerp(float3(-.57,.58,-.38),float3(-.64,.52,.56),solar));
 if(cls>4.5){
   float mass=nxNoise(p.xz*1.14+p.y*.53);
   float cover=nxCanopyCover(p),rim=pow(1.-saturate(dot(n,v)),2.);
   float3 lit=lerp(float3(.080,.145,.096),float3(.44,.55,.24),saturate(.17+.49*cover+.20*mass+.18*n.y+.12*saturate(dot(n,light))));
   lit*=.70+cover*.54;lit+=float3(.048,.059,.011)*rim;
   return lerp(base,lit,fade*.9);
 }
 if(cls>3.5){
   float edge=pow(1.-saturate(dot(n,v)),2.);
   float3 reflected=reflect(-v,n);
   float env=smoothstep(-.33,.68,reflected.y);
   float spec=pow(saturate(dot(n,normalize(v+light))),68.);
   return saturate(base+fade*((.035+.08*edge)*env*float3(.75,.85,.9)+spec*float3(.22,.192,.14)));
 }
 float3 tangent=abs(n.y)>.64?float3(1.,0.,0.):abs(n.x)>.58?float3(0.,0.,1.):float3(1.,0.,0.);
 float3 bitan=abs(n.y)>.64?float3(0.,0.,1.):float3(0.,1.,0.);
 float2 bump=(packed.rg*2.-1.)*(cls<.5?.74:cls<1.5?.52:cls<2.5?.72:.45);
 float3 m=normalize(n+(tangent*bump.x+bitan*bump.y)*close);
 float l0=saturate(dot(n,light)),l1=saturate(dot(m,light));
 float lum=dot(albedo,float3(.27,.63,.1));
 float neutral=cls<.5?.469:cls<1.5?.565:cls<2.5?.48:.45;
 float delta=clamp(lum/neutral-.99,-.48,.46);
 float k=cls<.5?.95:cls<1.5?.65:cls<2.5?.80:.78;
 float3 chrom=(albedo-lum)*.16;
 float3 shade=base*(1.+fade*delta*k)*(1.+close*(l1-l0)*.46)+fade*chrom;
 float f0=cls<.5?.027:cls<1.5?.032:cls<2.5?.047:.018;
 float3 H=normalize(v+light);float nv=saturate(dot(m,v)),vh=saturate(dot(v,H));
 float r=clamp(packed.b,.34,.94);float a=r*r,a2=a*a,nh=saturate(dot(m,H));
 float D=a2/(3.14159*max(.015,nxSq(nh*nh*(a2-1.)+1.)));
 float F=f0+(1.-f0)*pow(1.-vh,5.);
 float K=nxSq(r+1.)*.125;float geom=l1/(l1*(1.-K)+K);
 float refl=D*F*geom*.25/(nv*(1.-K)+K);
 shade+=close*min(.13,refl)*lerp(float3(.55,.73,.83),float3(.93,.84,.68),solar);
 if(cls<.5){
    float lane=(frac((p.x+1.125)/2.25)-.5)*2.25;
    float tracks=exp(-nxSq((abs(lane)-.55)*4.8));
    float patch=nxNoise(p.xz*float2(.45,.095))*.61+nxNoise(p.xz*.19)*.39;
    shade*=1.-fade*tracks*(.024+.040*patch);
    if(solar>.5)shade=lerp(shade,shade*float3(.87,.86,.85),fade*.66);
 }else if(cls>2.5){
    // Community garden has loam and turf, not luminous blocks of green.
    float variations=nxNoise(p.xz*.31)*.62+nxNoise(p.xz*1.12)*.38;
    shade*=1.+fade*(variations-.50)*.23;
 }
 return saturate(shade);
}
#endif

