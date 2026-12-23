Shader "NeonExpress/Solar Hero" {
 Properties { _Color("Finish",Color)=(1,1,1,1) }
 SubShader {
 Tags { "Queue"="Geometry" "RenderType"="Opaque" }
 Cull Back
 ZWrite On
 Pass {
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 #include "SolarHeroCore.cginc"
 float _NXSolar,_NXUltra;
 struct app { float4 vertex:POSITION; float3 normal:NORMAL; fixed4 color:COLOR; };
 struct v2f { float4 pos:SV_POSITION; float3 wp:TEXCOORD0; half3 n:TEXCOORD1; float3 lp:TEXCOORD2; half3 ln:TEXCOORD3; fixed4 color:COLOR; };
 v2f vert(app v) { v2f o; o.pos=UnityObjectToClipPos(v.vertex); o.wp=mul(unity_ObjectToWorld,v.vertex).xyz; o.n=UnityObjectToWorldNormal(v.normal); o.lp=v.vertex.xyz; o.ln=v.normal; o.color=v.color; return o; }
 fixed4 frag(v2f i):SV_Target { return fixed4(nxHeroSurface(i.color.rgb,i.color.a,i.wp,i.n,_WorldSpaceCameraPos,i.lp,i.ln,_NXSolar,_NXUltra),1); }
 ENDCG
 }
 }
 Fallback Off
}
