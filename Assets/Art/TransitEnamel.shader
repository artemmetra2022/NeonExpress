Shader "NeonExpress/Transit Enamel" {
 Properties{ _Color("Finish",Color)=(1,1,1,1) _VertexMix("Use district palette",Range(0,1))=0 _Finish("Surface family",Float)=1 _CoastAlbedo("Coast surface albedo",2D)="gray"{} _CoastMicro("Coast normal and roughness",2D)="gray"{} _WayfindingAtlas("Transit graphic sheets",2D)="white"{} }
 SubShader{Tags{"RenderType"="Opaque" "Queue"="Geometry"}
 Pass{ CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 #include "NightglassCore.cginc"
 #include "RouteRibbonCore.cginc"
 #include "SolarCore.cginc"
 #include "UltraCore.cginc"
 #include "StudioSurfaceCore.cginc"
 #include "DistrictAtmosphere.cginc"
 sampler2D _WayfindingAtlas; float4 _Color,_NXRunner;float _VertexMix,_Finish,_NXSolar,_NXUltra;
 struct app{float4 p:POSITION;float3 n:NORMAL;fixed4 c:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct v2f{float4 pos:SV_POSITION;float3 wp:TEXCOORD0;half3 n:TEXCOORD1;fixed4 col:COLOR;float depth:TEXCOORD2;};
 v2f vert(app v){ UNITY_SETUP_INSTANCE_ID(v); v2f o;o.pos=UnityObjectToClipPos(v.p);o.wp=nxTrackSpace(mul(unity_ObjectToWorld,v.p).xyz);o.n=UnityObjectToWorldNormal(v.n);
 o.col=lerp(_Color,v.c,_VertexMix);o.depth=-UnityObjectToViewPos(v.p).z;return o; }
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
 fixed4 frag(v2f i):SV_Target {
 if(_NXSolar>.5) {
    if(_NXUltra>.5) return fixed4(DistrictFinish(StudioResult(nxUltraSolarSurface(i.col.rgb,i.col.a,_VertexMix,_Finish,i.wp,i.n,nxTrackSpace(_WorldSpaceCameraPos),nxTrackSpace(_NXRunner.xyz),i.depth,_Time.y),i),i),1);
    return fixed4(DistrictFinish(nxSolarSurface(i.col.rgb,i.col.a,_VertexMix,_Finish,i.wp,i.n,nxTrackSpace(_WorldSpaceCameraPos),nxTrackSpace(_NXRunner.xyz),i.depth),i),1);
 }
 float tag=floor(i.col.a*255.+.5);
 if(_VertexMix>.5 && tag>=121. && tag<=149.){
   float2 uv=nxPosterUV(i.wp,tag);float3 art=tex2D(_WayfindingAtlas,uv).rgb;
   return fixed4(nxPosterFinish(art,i.depth),1);
 }
 if(_NXUltra>.5) return fixed4(DistrictFinish(StudioResult(nxUltraNightSurface(i.col.rgb,i.col.a,_VertexMix,_Finish,i.wp,i.n,nxTrackSpace(_WorldSpaceCameraPos),nxTrackSpace(_NXRunner.xyz),i.depth,_Time.y),i),i),1);
 return fixed4(DistrictFinish(nxSurface(i.col.rgb,i.col.a,_VertexMix,_Finish,i.wp,i.n,nxTrackSpace(_WorldSpaceCameraPos),nxTrackSpace(_NXRunner.xyz),i.depth),i),1);}
 ENDCG}
 }Fallback Off
}
