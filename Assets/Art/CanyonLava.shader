Shader "NeonExpress/Canyon Lava" {
 SubShader {
 Tags { "Queue"="Geometry+2" "RenderType"="Opaque" }
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #pragma multi_compile_fog
 #include "UnityCG.cginc"
 struct appdata { float4 vertex:POSITION;float2 uv:TEXCOORD0; };
 struct v2f { float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float relief:TEXCOORD2;UNITY_FOG_COORDS(1) };
 // Only actual interior liquid vertices move. Bounded by ±.012m.
 // NX_LAVA_VERTEX_BEGIN
 float lavaDisplacement(float2 uv,float t){
   float edge=min(min(uv.x,1.-uv.x),min(uv.y,1.-uv.y));
   float inner=smoothstep(.035,.18,edge);
   return .012*inner*sin(19.*uv.x+13.*uv.y+t*1.35);
 }
 // NX_LAVA_VERTEX_END
 v2f vert(appdata v){
   v2f o;v.vertex.y+=lavaDisplacement(v.uv,_Time.y);
   o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.relief=v.vertex.y;UNITY_TRANSFER_FOG(o,o.pos);return o;
 }
 // NX_LAVA_HELPERS_BEGIN: shared with the external GLSL audit.
 float lavaHash(float2 x){
   float3 p=frac(float3(x.x,x.y,x.x)*.1031);
   p+=dot(p,p.yzx+33.33);
   return frac((p.x+p.y)*p.z);
 }
 float lavaNoise(float2 p){
   float2 i=floor(p),f=frac(p);f=f*f*(3.-2.*f);
   float a=lavaHash(i),b=lavaHash(i+float2(1.,0.)),c=lavaHash(i+float2(0.,1.)),d=lavaHash(i+float2(1.,1.));
   return lerp(lerp(a,b,f.x),lerp(c,d,f.x),f.y);
 }
 // NX_LAVA_HELPERS_END
 fixed4 frag(v2f i):SV_Target {
 float2 u=i.uv;float t=_Time.y;
 // Natural scale in metres: long current bands, irregular crust islands,
 // not a grid of equally spaced black tiles or crossing sine waves.
 float2 m=float2(u.x*4.30,u.y*1.30);
 float2 p=m*2.35+float2(.33,-.57);
 float2 warp=float2(lavaNoise(p*.65+float2(3.2,t*.06)),lavaNoise(p*.73+float2(t*.075,7.8)))-.5;
 float2 q=p+warp*1.05+float2(-t*.10,t*.035);
 float field=lavaNoise(q)*.69+lavaNoise(q*2.07+4.317)*.23+lavaNoise(q*4.21-2.65)*.08;
 // Cooling islands are coherent chunks of unequal shape and size.
 float crest=smoothstep(.052,.126,i.relief);
 float crust=smoothstep(.65,.79,field)*(1.-crest*.83);
 float incandescentRim=(1.-smoothstep(.034,.12,abs(field-.635)))*(1.-crust);
 float flow=lavaNoise(q*1.36+float2(t*.24,1.9))*.66+lavaNoise(q*3.07-float2(t*.26,2.1))*.34;
 float gloss=smoothstep(.58,.88,flow)*.72;
 float3 magma=lerp(float3(1.,.315,.017),float3(1.,.72,.09),smoothstep(.11,.68,flow));
 magma=lerp(magma,float3(1.,.92,.38),saturate(incandescentRim*.69+gloss*.34+crest*.48));
 float3 basalt=lerp(float3(.105,.026,.008),float3(.37,.105,.022),lavaNoise(q*4.7+6.3));
 float3 col=lerp(magma,basalt,crust*.88);
 // Near the genuine liquid boundary a thin natural incandescent seam
 // makes the footprint clear at a low viewing angle, without signs.
 float distanceToEdge=min(min(u.x,1.-u.x)*4.30,min(u.y,1.-u.y)*1.30);
 float hotEdge=(1.-smoothstep(.025,.10,distanceToEdge))*smoothstep(-.001,.018,distanceToEdge);
 col=lerp(col,lerp(float3(1.,.37,.018),float3(1.,.77,.16),flow),hotEdge*.77);
 // The original rectangular collision footprint is ALWAYS hot; the
 // visible extra geometry is a narrow, safe, jagged cooled-stone edge.
 float dist=min(min(u.x,1.-u.x)*4.30,min(u.y,1.-u.y)*1.30);
 float edgeNoise=lavaNoise(float2(p.x*2.7,p.y*3.9));
 float outer=1.-step(0.,dist);
 float3 rimCol=lerp(float3(.15,.052,.022),float3(.37,.135,.048),edgeNoise);
 float nearHot=smoothstep(-.04,-.002,dist)*.35;
 rimCol=lerp(rimCol,float3(.60,.17,.025),nearHot);
 col=lerp(col,rimCol,outer);
 fixed4 c=fixed4(col,1);UNITY_APPLY_FOG(i.fogCoord,c);return c;
 }
 ENDCG
 }
 }
 Fallback Off
}
