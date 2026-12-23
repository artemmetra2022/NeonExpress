#ifndef NX_SOLARHERO_CORE
#define NX_SOLARHERO_CORE
// Original physically inspired material response. Vertex alpha selects a real material family:
// skin 32; hair 60; cloth 90; rubber 115; paint/ceramic 150; glass 185; metallic 215; reflective 245.
float nxStudioWeave(float3 p,float3 n,float frequency) {
    float3 visibility=1.-smoothstep(.15,.55,fwidth(p)*frequency);
    float3 waves=sin(p*(frequency*6.2831853))*visibility;
    float3 q=float3(waves.y*waves.z,waves.x*waves.z,waves.x*waves.y);
    float3 w=abs(normalize(n));return dot(q,w)/max(.001,w.x+w.y+w.z);
}
float nxStudioGauss(float x,float s){return exp(-x*x/(s*s));}
float3 nxHeroSurfaceKey(float3 albedo,float finish,float3 worldPos,float3 normal,float3 cameraPos,
                     float3 localPos,float3 localNormal,float solar,float ultra,float3 key) {
    const float pi=3.14159265;
    float3 n=normalize(normal),v=normalize(cameraPos-worldPos);
    // The engine passes the same normalized directional key that owns the shadow map.
    float3 l=normalize(key);
    float3 h=normalize(l+v);float NoV=max(.015,saturate(dot(n,v)));
    float NoL=saturate(dot(n,l));float NoH=saturate(dot(n,h));float VoH=saturate(dot(v,h));
    float tag=finish*255.;
    float skin=1.-step(13.,abs(tag-32.));
    float hair=1.-step(12.,abs(tag-60.));
    float cloth=1.-step(12.,abs(tag-90.));
    float rubber=1.-step(12.,abs(tag-115.));
    float coat=1.-step(16.,abs(tag-150.));
    float glass=1.-step(14.,abs(tag-185.));
    float metal=1.-step(13.,abs(tag-215.));
    float lamp=step(232.,tag);
    float rough=.64-.10*skin-.18*hair+.21*cloth+.16*rubber-.35*coat-.49*glass-.30*metal;
    float3 base=pow(max(albedo,float3(.0001,.0001,.0001)),float3(2.2,2.2,2.2));
    if(ultra>.5){
        float fine=nxStudioWeave(localPos,localNormal,125.);
        float broad=nxStudioWeave(localPos,localNormal,23.);
        base*=1.+cloth*(.055*fine+.035*broad)+rubber*(.035*broad)+coat*.012*broad;
        rough+=cloth*.05*broad+coat*.025*broad;
    }
    rough=clamp(rough,.09,.96);
    float a=rough*rough,a2=a*a;
    float denom=NoH*NoH*(a2-1.)+1.;
    float D=a2/max(.0001,pi*denom*denom);
    float k=(rough+1.)*(rough+1.)*.125;
    float gv=NoV/(NoV*(1.-k)+k),gl=NoL/(NoL*(1.-k)+k);
    float3 F0=lerp(float3(.04,.04,.04),base,metal*.58);
    F0=lerp(F0,float3(.026,.023,.020),hair);
    F0=lerp(F0,float3(.115,.13,.14),glass*.86);
    float3 F=F0+(1.-F0)*pow(1.-VoH,5.);
    float3 spec=D*gv*gl*F/max(.015,4.*NoV*max(.015,NoL));
    float3 diffuse=base*(1.-metal*.65)*(1.-F)/pi;
    float3 daylight=float3(1.,.88,.70)*2.12;
    float3 evening=float3(.53,.64,.87)*1.20;
    float3 direct=(diffuse+spec)*NoL*lerp(evening,daylight,solar);
    // Hemispherical skylight and weak warm bounce, physically plausible material contrast.
    float hemi=saturate(n.y*.5+.5);
    float3 sky=lerp(float3(.29,.37,.45),float3(.58,.68,.77),solar);
    float3 bounce=lerp(float3(.15,.12,.17),float3(.40,.35,.27),solar);
    float3 ambient=base*lerp(bounce,sky,hemi)*(1.-metal*.35);
    // Warm skin wrap gives subtle subsurface response, not a plastic gloss.
    float wrap=saturate((dot(n,l)+.19)/1.19)-NoL;
    ambient+=skin*base*max(0.,wrap)*float3(.27,.12,.065)*solar;
    float3 reflection=reflect(-v,n);
    float envBand=1.-smoothstep(.06,.32,abs(reflection.y-.19));
    float3 reflectedSky=lerp(float3(.22,.37,.55),float3(.52,.72,.92),solar);
    float fres=pow(1.-NoV,5.);
    ambient+=glass*(.055+.16*fres+.11*envBand)*reflectedSky;
    ambient+=coat*(.018+.035*fres)*reflectedSky;
    if(ultra>.5 && hair>.5){
        // Hair highlights follow long sculpted strands and have a broad satin lobe.
        float strand=abs(dot(normalize(localNormal),float3(0,1,0)));
        ambient+=base*.08*pow(NoH,14.)*(1.-.55*strand);
    }
    float nightFill=(1.-solar)*saturate(dot(n,normalize(float3(.4,.55,.72))));
    ambient+=nightFill*base*float3(.23,.12,.05);
    // Back-facing cloth receives a physically plausible, broad sky/shore return.
    // The chase camera sees the unlit back, so this must not disappear into asphalt.
    float backFill=saturate(dot(n,normalize(float3(.12,.32,-.94))));
    ambient+=solar*backFill*base*float3(.29,.34,.36);
    ambient+=(1.-solar)*backFill*base*float3(.20,.29,.39);
    float edgeRim=pow(1.-NoV,2.4);
    float sunEdge=saturate(dot(n,l)+.24)*edgeRim;
    float materialRim=saturate(cloth+coat+hair+glass);
    ambient+=solar*sunEdge*(base*float3(.24,.18,.11)+materialRim*.026*float3(1.,.86,.68));
    ambient+=(1.-solar)*edgeRim*(.013+.029*materialRim)*float3(.44,.80,1.);
    // The reflective strip uses the same nighttime directional light, not screen bloom.
    float retro=metal*pow(saturate(dot(n,v)),9.)*saturate(dot(n,l)+.28);
    ambient+=retro*(1.-solar)*float3(.035,.071,.074);
    float3 lightSum=direct+ambient+lamp*base*.43;
    // Gentle highlight knee prevents clipping on shells without flattening fabric.
    lightSum=lightSum/(1.+max(0.,max(lightSum.r,max(lightSum.g,lightSum.b))-1.0)*.62);
    return saturate(pow(max(lightSum,float3(0.,0.,0.)),float3(1./2.2,1./2.2,1./2.2)));
}
// Source compatibility for external 0.4.1 reference tools; the actual Unity
// pass uses nxHeroSurfaceKey and the four-theme key, not this legacy wrapper.
float3 nxHeroSurface(float3 albedo,float finish,float3 worldPos,float3 normal,float3 cameraPos,
                     float3 localPos,float3 localNormal,float solar,float ultra) {
    return nxHeroSurfaceKey(albedo,finish,worldPos,normal,cameraPos,localPos,localNormal,solar,ultra,
                            normalize(lerp(float3(-.55,.83,-.31),float3(-.64,.52,.56),solar)));
}
#endif
