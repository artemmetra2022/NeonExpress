Shader "NeonExpress/Courier Penumbra" {
SubShader {Tags{"Queue"="Transparent-20" "RenderType"="Transparent"} Blend SrcAlpha OneMinusSrcAlpha Cull Off ZWrite Off ZTest LEqual Offset -1,-1
Pass{CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
struct v{float4 vertex:POSITION;fixed4 color:COLOR;};struct o{float4 pos:SV_POSITION;fixed4 col:COLOR;};
o vert(v i){o a;a.pos=UnityObjectToClipPos(i.vertex);a.col=i.color;return a;}
fixed4 frag(o i):SV_Target{return i.col;}
ENDCG}
}Fallback Off
}
