using UnityEngine;
using System.Collections.Generic;
namespace NeonExpress {
    // Small original emissive meshes, in metres; same city vertex-colour material in both art themes.
    public sealed class SignalGeometry {
        public readonly List<Vector3> pos=new List<Vector3>(),norm=new List<Vector3>();
        public readonly List<Color32> colors=new List<Color32>();
        public readonly List<int> indices=new List<int>();
        static readonly Color32 Cyan=new Color32(54,245,219,255),Gold=new Color32(255,182,65,255),
            White=new Color32(212,255,247,255),Steel=new Color32(67,89,108,32),Red=new Color32(255,82,100,255);
        void Tri(Vector3 a,Vector3 b,Vector3 c,Color32 col){
            int k=pos.Count;Vector3 n=Vector3.Cross(b-a,c-a).normalized;
            pos.Add(a);pos.Add(b);pos.Add(c);for(int i=0;i<3;i++){norm.Add(n);colors.Add(col);}indices.Add(k);indices.Add(k+1);indices.Add(k+2);
        }
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 col){Tri(a,b,c,col);Tri(a,c,d,col);}
        void Crystal(float radius,float halfHeight,Color32 light,Color32 dark){
            Vector3 top=Vector3.up*halfHeight,bottom=-top;
            for(int i=0;i<6;i++){
                float a=i*Mathf.PI/3,b=(i+1)*Mathf.PI/3;
                Vector3 p=new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius),q=new Vector3(Mathf.Cos(b)*radius,0,Mathf.Sin(b)*radius);
                Tri(top,q,p,i%2==0?light:dark);Tri(bottom,p,q,i%2==0?dark:light);
            }
        }
        void Ring(float inner,float outer,float y,float width,Color32 col){
            for(int i=0;i<12;i++){
                float a=i*Mathf.PI/6,b=(i+1)*Mathf.PI/6;Vector3 x=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a)),z=new Vector3(Mathf.Cos(b),0,Mathf.Sin(b));
                Vector3 low=Vector3.up*(y-width*.5f),high=Vector3.up*(y+width*.5f);
                Quad(x*outer+high,x*inner+high,z*inner+high,z*outer+high,col);
                Quad(z*outer+low,z*inner+low,x*inner+low,x*outer+low,col);
                Quad(x*outer+low,x*outer+high,z*outer+high,z*outer+low,Steel);
                Quad(z*inner+low,z*inner+high,x*inner+high,x*inner+low,col);
            }
        }
        public static SignalGeometry Charge(){var g=new SignalGeometry();g.Crystal(.23f,.31f,White,Cyan);g.Ring(.29f,.37f,0,.055f,Cyan);return g;}
        void Arrow(float z,float width,Color32 col){
            Vector3 a=new Vector3(-width*.5f,.031f,z-.72f),b=new Vector3(0,.031f,z+.50f),c=new Vector3(width*.5f,.031f,z-.72f),d=new Vector3(0,.031f,z-.29f);
            // Top-facing arrow, drawn as two triangular strips.
            Tri(a,b,d,col);Tri(d,b,c,col);
        }
        public static SignalGeometry Gate(bool risk){var g=new SignalGeometry();Color32 col=risk?Gold:Cyan;g.Arrow(.55f,1.56f,col);if(risk)g.Arrow(-.8f,1.25f,col);return g;}
        public static SignalGeometry Burst(){var g=new SignalGeometry();g.Crystal(.14f,.22f,Red,Gold);return g;}
        public static SignalGeometry Dash(){
            var g=new SignalGeometry();
            for(int side=-1;side<=1;side+=2){
                float x=side*.51f;
                Vector3 p=new Vector3(x,.26f,.03f),q=new Vector3(x+side*.17f,.18f,-1.23f),r=new Vector3(x+side*.09f,.43f,-2.35f);
                g.Tri(p,q,r,Cyan);g.Tri(r,q,p,Cyan);
                Vector3 a=new Vector3(x,.38f,.06f),b=new Vector3(x+side*.08f,.50f,-.58f),c=new Vector3(x+side*.15f,.34f,-1.48f);
                g.Tri(a,b,c,White);g.Tri(c,b,a,White);
            }
            return g;
        }
        public Mesh Mesh(string name){
            var m=new Mesh{name=name,hideFlags=HideFlags.DontSave};m.SetVertices(pos);m.SetNormals(norm);m.SetColors(colors);m.SetTriangles(indices,0);m.RecalculateBounds();m.UploadMeshData(true);return m;
        }
    }
}
