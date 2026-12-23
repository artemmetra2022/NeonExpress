#ifndef NX_ULTRA_SHADOW_CORE
#define NX_ULTRA_SHADOW_CORE
// Built-in ForwardBase real-time directional map. This include is used ONLY after
// UnityCG.cginc and AutoLight.cginc, whose coordinate convention is authoritative.
// _NXRealShadows is a global engine capability/profile gate, not a local keyword.
float _NXRealShadows;
float4 _NXKeyDir;
float3 nxRouteKey(float route){
    float3 fallback=route<.5?float3(-.63,.69,-.35):
                    route<1.5?float3(-.64,.52,.56):
                    route<2.5?float3(-.47,.72,-.38):float3(.63,.66,-.41);
    // C# owns the normalized actual light direction. Preview/unbound globals
    // use exactly the same four authored keys, never a zero vector.
    return normalize(dot(_NXKeyDir.xyz,_NXKeyDir.xyz)>.5?_NXKeyDir.xyz:fallback);
}
float nxShadowAmbientFloor(float route) {
    // Artistic fill remains even in total occlusion. Outdoor sunlight is more
    // directional than the station's broad practical/sky lighting.
    return route<.5?.76:route<1.5?.59:route<2.5?.70:.56;
}
float3 nxApplyShadow(float3 surface,float attenuation,float3 worldNormal,float route,float preserve) {
    float exposure=saturate(dot(normalize(worldNormal),normalize(_WorldSpaceLightPos0.xyz)));
    float directWeight=(1.-nxShadowAmbientFloor(route))*(.50+.50*exposure)*(1.-saturate(preserve));
    return surface*(1.-directWeight*(1.-saturate(attenuation)));
}
// City tags are material family identifiers, not opacity. Protect lamp emissives,
// warning paint, wayfinding/poster artwork and water (its own reflection model).
float nxTransitShadowProtection(float alpha,float city,float finish) {
    float tag=floor(alpha*255.+.5);
    if(city<.5)return 1.-step(.45,abs(finish-4.));
    float glow=step(188.,tag);
    float poster=step(121.,tag)*(1.-step(150.,tag));
    float water=1.-step(.5,abs(tag-103.));
    return max(glow,max(poster,water));
}
float nxHeroShadowProtection(float alpha) {
    // SolarHeroCore uses 245 for reflective stripes / luminous accents.
    return step(232.,alpha*255.);
}
// Direct-map shadow helper for mobile/GL. Keep Unity's own sample function,
// comparison direction, depth bias and realtime-to-baked fade. Only the UV
// footprint changes; native and manual depth comparisons remain Unity's code.
#if defined(DIRECTIONAL) && defined(SHADOWS_SCREEN) && defined(UNITY_NO_SCREENSPACE_SHADOWS)
float _NXDirectShadowTexelSize;
half nxDirectShadowVisibility(float3 worldPos){
    float zDist=dot(_WorldSpaceCameraPos-worldPos,UNITY_MATRIX_V[2].xyz);
    float fadeDist=UnityComputeShadowFadeDistance(worldPos,zDist);
    half fade=UnityComputeShadowFade(fadeDist);
    half baked=UnitySampleBakedOcclusion(0,worldPos);
    // This game requests one direct cascade (Unity map 0) on mobile. No
    // perspective divide: this is the same directional-map transform used by
    // UnityComputeForwardShadows, with actual curved-world position.
    float4 center=mul(unity_WorldToShadow[0],float4(worldPos,1.));
    float texel=_NXDirectShadowTexelSize;
    // Near the map boundary or if the rig has not supplied a valid map size,
    // use exactly one stock sample. Never wrap taps into another region.
    float r=texel*.62;
    half visibility;
    UNITY_BRANCH
    if(!(texel>=.00012 && texel<=.004) || any(center.xy<r) || any(center.xy>1.-r)){
        visibility=unitySampleShadow(center);
    }else{
        // Four taps, equal weight, symmetric around the same receiver depth.
        // On native comparison samplers each tap may also be hardware filtered.
        // No extra center sample, no sampler state or reversed-Z reimplementation.
        visibility=.25*(unitySampleShadow(center+float4(-r,-r,0.,0.))+
                         unitySampleShadow(center+float4( r,-r,0.,0.))+
                         unitySampleShadow(center+float4(-r, r,0.,0.))+
                         unitySampleShadow(center+float4( r, r,0.,0.)));
    }
    return UnityMixRealtimeAndBakedShadows(visibility,baked,fade);
}
#endif
// A single optional UV2 channel marks only the rigid forearm vertices in
// street meshes. Missing UV2 (zero or default w=1) never deforms a vertex.
// Both beauty and ShadowCaster call the EXACT same transform before Unity's
// clip-space and shadow transfer macros. Angle is bounded in radians.
void nxStreetMotion(inout float4 vertex,inout float3 normal,float4 pivot) {
    float tag=abs(pivot.w);
    UNITY_BRANCH
    if(tag>=2. && tag<3.) {
        float yaw=(tag-2.)*6.28318530718;
        float3 axis=float3(sin(yaw),0.,cos(yaw));
        float angle=(pivot.w>0.?.27:.18)*sin(_Time.y*2.35+pivot.z*.70+pivot.x*.21);
        float cs=cos(angle),sn=sin(angle);
        float3 arm=vertex.xyz-pivot.xyz;
        vertex.xyz=pivot.xyz+arm*cs+cross(axis,arm)*sn+axis*dot(axis,arm)*(1.-cs);
        normal=normal*cs+cross(axis,normal)*sn+axis*dot(axis,normal)*(1.-cs);
    }
}
#endif
