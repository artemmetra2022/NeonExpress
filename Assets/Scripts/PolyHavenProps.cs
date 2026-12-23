using System;
using UnityEngine;
namespace NeonExpress {
    // Verified CC0 geometry from Poly Haven, decimated and UV-colours baked offline.
    // The packed data is embedded so build and CPU audits use the same bytes,
    // with no resource importer or runtime GameObjects; one section mesh as before.
    public static class PolyHavenProps {
        public struct DraftVertex {
            public Vector3 Pos;
            public Color32 Color;
            internal DraftVertex(Vector3 p,Color32 c){Pos=p;Color=c;}
        }
        static readonly DraftVertex[][] cache=new DraftVertex[4][];
        static ushort Read(byte[] data,int i)=>(ushort)(data[i]|data[i+1]<<8);
        public static DraftVertex[] Model(bool lamp,bool ultra){
            int slot=(lamp?0:2)+(ultra?0:1);
            if(cache[slot]!=null)return cache[slot];
            var encoded=lamp?(ultra?PolyHavenPropsData.LampUltra:PolyHavenPropsData.LampBalanced):(ultra?PolyHavenPropsData.RockUltra:PolyHavenPropsData.RockBalanced);
            var extent=lamp?PolyHavenPropsData.LampSize:PolyHavenPropsData.RockSize;
            byte[] data=Convert.FromBase64String(String.Concat(encoded));
            if(data.Length%30!=0)throw new FormatException("Invalid CC0 triangle stream");
            var result=new DraftVertex[data.Length/10];
            for(int i=0;i<result.Length;i++){
                int o=i*10;
                var p=new Vector3((Read(data,o)/65535f-.5f)*extent[0],Read(data,o+2)/65535f*extent[1],(Read(data,o+4)/65535f-.5f)*extent[2]);
                result[i]=new DraftVertex(p,new Color32(data[o+6],data[o+7],data[o+8],data[o+9]));
            }
            cache[slot]=result;return result;
        }
    }
    public sealed partial class ExpandedWorld {
        Vector3 PropPoint(Vector3 p,Vector3 origin,float scale,float a,float b){
            return origin+new Vector3(p.x*a+p.z*b,p.y*scale,p.z*a-p.x*b);
        }
        void PolyProp(bool lamp,float x,float y,float z,float scale,float yaw){
            var v=PolyHavenProps.Model(lamp,detailed);
            float a=Mathf.Cos(yaw)*scale,b=Mathf.Sin(yaw)*scale;
            Vector3 origin=V(x,y,z);
            for(int j=0;j<v.Length;j+=3){
                int k=pos.Count;
                Vector3 p=PropPoint(v[j].Pos,origin,scale,a,b),q=PropPoint(v[j+1].Pos,origin,scale,a,b),r=PropPoint(v[j+2].Pos,origin,scale,a,b);
                Vector3 n=Vector3.Cross(q-p,r-p);
                if(n.sqrMagnitude<=1.1e-10f)continue;
                n=n.normalized;
                pos.Add(p);pos.Add(q);pos.Add(r);norm.Add(n);norm.Add(n);norm.Add(n);
                colors.Add(v[j].Color);colors.Add(v[j+1].Color);colors.Add(v[j+2].Color);
                indices.Add(k);indices.Add(k+1);indices.Add(k+2);
            }
        }
        // Lanterns placed on verge. Original light meshes remain for distant forest.
        void HeritageLamp(int s,float z){
            float x=s*5.30f;
            PolyProp(true,x,-.50f,z,1.17f,s*.53f);
            Drift(x,-.51f,z,.55f,.68f,.18f);
        }
        void SandstoneOutcrop(int s,float x,float z,float scale,float yaw){
            PolyProp(false,s*x,-1.34f,z,scale,yaw);
        }
    }
}
