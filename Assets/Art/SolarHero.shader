Shader "NeonExpress/Solar Hero" {
 Properties { _Color("Finish",Color)=(1,1,1,1) }
 SubShader {
 Tags { "Queue"="Geometry" "RenderType"="Opaque" }
 Cull Back
 ZWrite On
 Pass {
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
 #include "SolarHeroCore.cginc"
 float _NXSolar,_NXUltra,_NXTheme;
 struct app { float4 vertex:POSITION; float3 normal:NORMAL; fixed4 color:COLOR; float2 texcoord1:TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
 struct v2f { float4 pos:SV_POSITION; float3 wp:TEXCOORD0; half3 n:TEXCOORD1; float3 lp:TEXCOORD2; half3 ln:TEXCOORD3; fixed4 color:COLOR; UNITY_SHADOW_COORDS(4) UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };
 v2f vert(app v) { UNITY_SETUP_INSTANCE_ID(v); v2f o; UNITY_INITIALIZE_OUTPUT(v2f,o); UNITY_TRANSFER_INSTANCE_ID(v,o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.pos=UnityObjectToClipPos(v.vertex); o.wp=mul(unity_ObjectToWorld,v.vertex).xyz; o.n=UnityObjectToWorldNormal(v.normal); o.lp=v.vertex.xyz; o.ln=v.normal; o.color=v.color; UNITY_TRANSFER_SHADOW(o,v.texcoord1); return o; }
 fixed4 frag(v2f i):SV_Target {
   UNITY_SETUP_INSTANCE_ID(i);
   UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
   float3 colour=nxHeroSurfaceKey(i.color.rgb,i.color.a,i.wp,i.n,_WorldSpaceCameraPos,i.lp,i.ln,_NXSolar,_NXUltra,nxRouteKey(_NXTheme));
   #if defined(DIRECTIONAL) && defined(SHADOWS_SCREEN)
   UNITY_BRANCH
   if(_NXRealShadows>.5 && _NXUltra>.5){
     #if defined(UNITY_NO_SCREENSPACE_SHADOWS)
     half mainVisibility=nxDirectShadowVisibility(i.wp);
     #else
     UNITY_LIGHT_ATTENUATION(mainVisibility,i,i.wp);
     #endif
     colour=nxApplyShadow(colour,mainVisibility,i.n,_NXTheme,nxHeroShadowProtection(i.color.a));
   }
   #endif
   return fixed4(colour,1);
 }
 ENDCG
 }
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
 struct nxCasterInput {float4 vertex:POSITION;float3 normal:NORMAL;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct nxCasterOutput {V2F_SHADOW_CASTER; UNITY_VERTEX_OUTPUT_STEREO};
 nxCasterOutput shadowVert(nxCasterInput v) {
    UNITY_SETUP_INSTANCE_ID(v);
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
 }
 Fallback Off
}
