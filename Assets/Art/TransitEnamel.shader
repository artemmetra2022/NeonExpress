Shader "NeonExpress/Transit Enamel" {
 Properties{ _Color("Finish",Color)=(1,1,1,1) _VertexMix("Use district palette",Range(0,1))=0 _Finish("Surface family",Float)=1 _CoastAlbedo("Coast surface albedo",2D)="gray"{} _CoastMicro("Coast normal and roughness",2D)="gray"{} _WayfindingAtlas("Transit graphic sheets",2D)="white"{} }
 SubShader{Tags{"RenderType"="Opaque" "Queue"="Geometry"}
 Pass{
 Name "FORWARD"
 Tags{"LightMode"="ForwardBase"}
 CGPROGRAM
 #pragma target 3.0
 #pragma target 3.5 INSTANCING_ON
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
 #include "UnityCG.cginc"
 #include "AutoLight.cginc"
 #include "UltraShadowCore.cginc"
 #include "NightglassCore.cginc"
 #include "RouteRibbonCore.cginc"
 #include "SolarCore.cginc"
 #include "UltraCore.cginc"
 #include "StudioSurfaceCore.cginc"
 #include "DistrictAtmosphere.cginc"
 #include "FrontiersCore.cginc"
 sampler2D _WayfindingAtlas; float4 _Color,_NXRunner;float _VertexMix,_Finish,_NXSolar,_NXUltra;
 struct app{float4 vertex:POSITION;float3 n:NORMAL;fixed4 c:COLOR;float2 texcoord1:TEXCOORD1;float4 motionPivot:TEXCOORD2;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct v2f{float4 pos:SV_POSITION;float3 wp:TEXCOORD0;half3 n:TEXCOORD1;fixed4 col:COLOR;float depth:TEXCOORD2;float3 worldPos:TEXCOORD3;UNITY_SHADOW_COORDS(4) UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };
 v2f vert(app v){ UNITY_SETUP_INSTANCE_ID(v); nxStreetMotion(v.vertex,v.n,v.motionPivot); v2f o; UNITY_INITIALIZE_OUTPUT(v2f,o); UNITY_TRANSFER_INSTANCE_ID(v,o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.pos=UnityObjectToClipPos(v.vertex);o.worldPos=mul(unity_ObjectToWorld,v.vertex).xyz;o.wp=nxTrackSpace(o.worldPos);o.n=UnityObjectToWorldNormal(v.n);
 o.col=lerp(_Color,v.c,_VertexMix);o.depth=-UnityObjectToViewPos(v.vertex).z;UNITY_TRANSFER_SHADOW(o,v.texcoord1);return o; }
 sampler2D _CoastAlbedo,_CoastMicro;
 float3 StudioResult(float3 base,v2f i){
   if(_VertexMix<.5) return base;
   float cls=nxStudioClass(i.wp,normalize(i.n),i.col);
   if(cls<-.5 || i.depth>139.)return base;
   float2 q=nxStudioCoordinates(i.wp,normalize(i.n),cls);
   float2 uv=nxStudioAtlasUV(q,cls),dx=ddx(q)*.4922,dy=ddy(q)*.4922;
   float3 rgb=tex2Dgrad(_CoastAlbedo,uv,dx,dy).rgb, nr=tex2Dgrad(_CoastMicro,uv,dx,dy).rgb;
   return nxStudioFinish(base,i.col,cls,i.wp,i.n,nxTrackSpace(_WorldSpaceCameraPos)-i.wp,rgb,nr,i.depth,_NXSolar);
 }
 float3 DistrictFinish(float3 base,v2f i){
   return nxDistrictSurface(base,i.col.rgb,i.col.a,_VertexMix,i.wp,i.n,nxTrackSpace(_WorldSpaceCameraPos),i.depth,_NXSolar,_NXUltra,_Time.y);
 }
 float3 TransitColour(v2f i) {
 if(_NXTheme>1.5){
    if(_VertexMix>.5)return nxFrontierSurface(i.col.rgb,i.col.a,_VertexMix,i.wp,i.n,nxTrackSpace(_WorldSpaceCameraPos),i.depth,_NXTheme,_NXUltra);
    return nxFrontierRigidHero(i.col.rgb,_Finish,i.worldPos,i.n,_WorldSpaceCameraPos,i.wp-nxTrackSpace(_NXRunner.xyz),i.depth,_NXTheme,_NXUltra,nxRouteKey(_NXTheme));
 }
 if(_NXSolar>.5) {
    if(_NXUltra>.5) return DistrictFinish(StudioResult(nxUltraSolarSurface(i.col.rgb,i.col.a,_VertexMix,_Finish,i.wp,i.n,nxTrackSpace(_WorldSpaceCameraPos),nxTrackSpace(_NXRunner.xyz),i.depth,_Time.y),i),i);
    return DistrictFinish(nxSolarSurface(i.col.rgb,i.col.a,_VertexMix,_Finish,i.wp,i.n,nxTrackSpace(_WorldSpaceCameraPos),nxTrackSpace(_NXRunner.xyz),i.depth),i);
 }
 float tag=floor(i.col.a*255.+.5);
 if(_VertexMix>.5 && tag>=121. && tag<=149.){
   float2 uv=nxPosterUV(i.wp,tag);float3 art=tex2D(_WayfindingAtlas,uv).rgb;
   return nxPosterFinish(art,i.depth);
 }
 if(_NXUltra>.5) return DistrictFinish(StudioResult(nxUltraNightSurface(i.col.rgb,i.col.a,_VertexMix,_Finish,i.wp,i.n,nxTrackSpace(_WorldSpaceCameraPos),nxTrackSpace(_NXRunner.xyz),i.depth,_Time.y),i),i);
 return DistrictFinish(nxSurface(i.col.rgb,i.col.a,_VertexMix,_Finish,i.wp,i.n,nxTrackSpace(_WorldSpaceCameraPos),nxTrackSpace(_NXRunner.xyz),i.depth),i);}
 fixed4 frag(v2f i):SV_Target {
   UNITY_SETUP_INSTANCE_ID(i);
   UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
   float3 colour=TransitColour(i);
   #if defined(DIRECTIONAL) && defined(SHADOWS_SCREEN)
   UNITY_BRANCH
   if(_NXRealShadows>.5 && _NXUltra>.5){
     // worldPos is the actual curved-world vertex, never nxTrackSpace(i.worldPos).
     // UNITY_LIGHT_ATTENUATION uses the screen shadow texture on desktop and
     // unity_WorldToShadow on the direct/mobile path inside AutoLight.cginc.
     #if defined(UNITY_NO_SCREENSPACE_SHADOWS)
     half mainVisibility=nxDirectShadowVisibility(i.worldPos);
     #else
     UNITY_LIGHT_ATTENUATION(mainVisibility,i,i.worldPos);
     #endif
     colour=nxApplyShadow(colour,mainVisibility,i.n,_NXTheme,nxTransitShadowProtection(i.col.a,_VertexMix,_Finish));
   }
   #endif
   return fixed4(colour,1);
 }
 ENDCG}
 Pass {
 Name "SHADOWCASTER"
 Tags{"LightMode"="ShadowCaster"}
 ZWrite On
 ZTest LEqual
 Cull Back
 CGPROGRAM
 #pragma target 3.0
 #pragma target 3.5 INSTANCING_ON
 #pragma vertex shadowVert
 #pragma fragment shadowFrag
 #pragma multi_compile_shadowcaster
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 #include "UltraShadowCore.cginc"
 struct nxCasterInput {float4 vertex:POSITION;float3 normal:NORMAL;float4 motionPivot:TEXCOORD2;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct nxCasterOutput {V2F_SHADOW_CASTER; UNITY_VERTEX_OUTPUT_STEREO};
 nxCasterOutput shadowVert(nxCasterInput v) {
    UNITY_SETUP_INSTANCE_ID(v);
    nxStreetMotion(v.vertex,v.normal,v.motionPivot);
    nxCasterOutput o; UNITY_INITIALIZE_OUTPUT(nxCasterOutput,o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
    return o;
 }
 float4 shadowFrag(nxCasterOutput i):SV_Target {
    SHADOW_CASTER_FRAGMENT(i)
 }
 ENDCG
 }
 }Fallback Off
}
