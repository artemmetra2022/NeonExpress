using System.Collections.Generic;
using UnityEngine;
namespace NeonExpress {
    // Per-vertex optional metadata for rigid forearm gestures. Static mesh vertices have zero
    // marker. TEXCOORD2 is a single float4; the material performs the same transform in color and shadow.
    public static class StreetMotion {
        public struct Mark {
            public int Start,Count;public Vector3 Pivot;public float Code;
            public Mark(int start,int count,Vector3 pivot,float axisYawDegrees,bool wave){Start=start;Count=count;Pivot=pivot;
                float turn=axisYawDegrees/360f;turn-=Mathf.Floor(turn);turn=Mathf.Min(.99999f,turn);
                Code=(wave?1f:-1f)*(2+turn);
            }
        }
        public static Vector4 Bake(Mark m,int section){
            var p=m.Pivot;if(section>=0)p.x+=RouteRibbon.Center(section*32f+p.z);
            return new Vector4(p.x,p.y,p.z,m.Code);
        }
        public static List<Vector4> MakeUV(int count,List<Mark> marks,int section){
            if(marks==null||marks.Count==0)return null;
            var result=new List<Vector4>(count);for(int i=0;i<count;i++)result.Add(Vector4.zero);
            foreach(var m in marks){if(m.Start<0||m.Count<0||m.Start+m.Count>count)throw new System.ArgumentException("Invalid street motion range");
                Vector4 tag=Bake(m,section);for(int i=m.Start;i<m.Start+m.Count;i++)result[i]=tag;}
            return result;
        }
        // Independent CPU mirror of the material transform for route/foot/contact QA.
        public static Vector3 Rotate(Vector3 v,Vector4 marker,float seconds,bool isNormal=false){
            float code=Mathf.Abs(marker.w);if(code<2f||code>=3f)return v;
            float yaw=(code-2f)*6.2831853f;Vector3 axis=new Vector3(Mathf.Sin(yaw),0,Mathf.Cos(yaw));
            float angle=(marker.w>0?.27f:.18f)*Mathf.Sin(seconds*2.35f+marker.z*.7f+marker.x*.21f);
            Vector3 pivot=isNormal?Vector3.zero:new Vector3(marker.x,marker.y,marker.z),d=v-pivot;
            float s=Mathf.Sin(angle),c=Mathf.Cos(angle);
            return pivot+d*c+Vector3.Cross(axis,d)*s+axis*(Vector3.Dot(axis,d)*(1-c));
        }
    }
}
