Shader "NeonExpress/Dusk Observatory" {
 SubShader{Tags{"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"} Cull Off ZWrite Off
 Pass{CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 #include "NightglassCore.cginc"
 #include "SolarCore.cginc"
 #include "UltraCore.cginc"
 #include "DistrictAtmosphere.cginc"
 #include "FrontiersCore.cginc"
 float _NXTheme;
 float _NXSolar,_NXUltra;float4 _NXRunner;
 struct v2f{float4 pos:SV_POSITION;float3 dir:TEXCOORD0;};
 v2f vert(float4 vertex:POSITION){v2f o;o.pos=UnityObjectToClipPos(vertex);o.dir=vertex.xyz;return o;}
 fixed4 frag(v2f i):SV_Target{
   if(_NXTheme>1.5)return fixed4(nxFrontierSky(i.dir,_NXTheme,_NXUltra),1);
   if(_NXSolar>.5) return fixed4(nxDistrictSky(_NXUltra>.5?nxUltraSolarSky(i.dir):nxSolarSky(i.dir),i.dir,_NXRunner.z,1.),1);
   return fixed4(nxDistrictSky(_NXUltra>.5?nxUltraNightSky(i.dir):nxSky(i.dir),i.dir,_NXRunner.z,0.),1);
 }
 ENDCG}
 }Fallback Off
}
